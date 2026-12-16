using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KershTools.Editor
{
    public class LightmapDataCopierWindow : EditorWindow
    {
        [SerializeField] private GameObject source;
        [SerializeField] private List<GameObject> targets = new List<GameObject>();
        [SerializeField] private bool includeRootRenderer = true;
        [SerializeField] private bool clearContributeGI = true;

        private SerializedObject so;
        private Vector2 scroll;

        [MenuItem("Tools/KershVRC/Lightmap Data Copier")]
        public static void ShowWindow()
        {
            var w = GetWindow<LightmapDataCopierWindow>("Lightmap Copier");
            w.minSize = new Vector2(380f, 320f);
        }

        private void OnEnable()
        {
            so = new SerializedObject(this);
        }

        private void OnGUI()
        {
            if (so == null) so = new SerializedObject(this);
            so.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("Copy baked lightmap data to duplicate scenes", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "1) Bake the source copy.  2) Assign it and the other copies here.  3) Copy.  " +
                "Re-run after every rebake. Copies must have an identical hierarchy (same children, same order).",
                MessageType.Info);

            EditorGUILayout.PropertyField(so.FindProperty("source"), new GUIContent("Source Root (Baked)"));
            EditorGUILayout.PropertyField(so.FindProperty("targets"), new GUIContent("Target Roots"), true);
            EditorGUILayout.PropertyField(so.FindProperty("includeRootRenderer"), new GUIContent("Include Root Renderer"));
            EditorGUILayout.PropertyField(so.FindProperty("clearContributeGI"),
                new GUIContent("Clear Contribute GI on Targets", "Stops targets from being baked themselves."));

            so.ApplyModifiedProperties();

            EditorGUILayout.Space(8f);

            bool ready = source != null && targets.Exists(t => t != null);
            using (new EditorGUI.DisabledScope(!ready))
            {
                if (GUILayout.Button("Copy Lightmap Data", GUILayout.Height(32f)))
                    CopyAll();

                if (GUILayout.Button("Apply Stored Data Now (preview in Scene view)"))
                    ApplyNow();
            }

            EditorGUILayout.EndScrollView();
        }

        // ---------- Core ----------

        private void CopyAll()
        {
            var srcLookup = BuildSourceLookup();
            if (srcLookup.Count == 0)
            {
                EditorUtility.DisplayDialog("Lightmap Copier",
                    "No baked renderers found under the source (all lightmap indices are -1). Bake the source first.", "OK");
                return;
            }

            var report = new StringBuilder();
            foreach (var target in targets)
            {
                if (target == null) continue;
                if (target == source || target.transform.IsChildOf(source.transform) || source.transform.IsChildOf(target.transform))
                {
                    report.AppendLine($"{target.name}: skipped (same as or nested with source).");
                    continue;
                }

                var entries = new List<LightmapDataStore.Entry>();
                int unmatched = 0, nameMismatch = 0;

                foreach (var tr in target.GetComponentsInChildren<Renderer>(true))
                {
                    if (!includeRootRenderer && tr.transform == target.transform) continue;

                    string key = IndexPath(target.transform, tr.transform);
                    if (!srcLookup.TryGetValue(key, out var sr)) { unmatched++; continue; }

                    if (sr.gameObject.name != tr.gameObject.name) nameMismatch++;

                    entries.Add(new LightmapDataStore.Entry
                    {
                        renderer = tr,
                        lightmapIndex = sr.lightmapIndex,
                        scaleOffset = sr.lightmapScaleOffset
                    });

                    if (clearContributeGI)
                        ClearContribute(tr.gameObject);
                }

                var store = target.GetComponent<LightmapDataStore>();
                if (store == null) store = Undo.AddComponent<LightmapDataStore>(target);

                Undo.RecordObject(store, "Copy lightmap data");
                store.entries = entries.ToArray();
                EditorUtility.SetDirty(store);
                store.Apply();
                MarkRenderersDirty(entries);

                report.AppendLine(
                    $"{target.name}: {entries.Count} renderer(s) copied, {unmatched} without a match" +
                    (nameMismatch > 0 ? $", {nameMismatch} matched with different names (check hierarchy)" : "") + ".");
            }

            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log("[LightmapCopier]\n" + report);
        }

        private void ApplyNow()
        {
            foreach (var target in targets)
            {
                if (target == null) continue;
                var store = target.GetComponent<LightmapDataStore>();
                if (store == null) continue;
                store.Apply();
                MarkRenderersDirty(new List<LightmapDataStore.Entry>(store.entries));
            }
            SceneView.RepaintAll();
        }

        // ---------- Helpers ----------

        private Dictionary<string, Renderer> BuildSourceLookup()
        {
            var map = new Dictionary<string, Renderer>();
            foreach (var r in source.GetComponentsInChildren<Renderer>(true))
            {
                if (!includeRootRenderer && r.transform == source.transform) continue;
                // Valid baked lightmap index only (-1 = none, 65534/65535 = special/unlit).
                if (r.lightmapIndex < 0 || r.lightmapIndex >= 65534) continue;
                map[IndexPath(source.transform, r.transform)] = r;
            }
            return map;
        }

        // Sibling-index path relative to the root, e.g. "0/3/1". Robust to duplicate or renamed objects.
        private static string IndexPath(Transform root, Transform t)
        {
            if (t == root) return "root";
            var sb = new StringBuilder();
            var stack = new Stack<int>();
            while (t != null && t != root)
            {
                stack.Push(t.GetSiblingIndex());
                t = t.parent;
            }
            bool first = true;
            while (stack.Count > 0)
            {
                if (!first) sb.Append('/');
                sb.Append(stack.Pop());
                first = false;
            }
            return sb.ToString();
        }

        private static void ClearContribute(GameObject go)
        {
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            if ((flags & StaticEditorFlags.ContributeGI) == 0) return;
            Undo.RecordObject(go, "Clear Contribute GI");
            GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.ContributeGI);
        }

        private static void MarkRenderersDirty(List<LightmapDataStore.Entry> entries)
        {
            foreach (var e in entries)
                if (e.renderer != null) EditorUtility.SetDirty(e.renderer);
        }
    }
}