using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KershTools.Editor
{
    public class LightmapDataCopier : EditorWindow
    {
        private GameObject sourceRoot;
        private GameObject targetRoot;
        private bool copyRootRenderer = true;
        private bool matchCaseSensitive = true;
        private bool disableSourceLightsOnTarget = false;
        private Vector2 scrollPos;

        [MenuItem("Tools/Lightmap Data Copier")]
        public static void ShowWindow()
        {
            var window = GetWindow<LightmapDataCopier>("Lightmap Data Copier");
            window.minSize = new Vector2(360f, 240f);
        }

        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            EditorGUILayout.LabelField("Copy Baked Lightmap Data by Matching Name", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);

            sourceRoot = (GameObject)EditorGUILayout.ObjectField(
                "Source Root (Baked)",
                sourceRoot,
                typeof(GameObject),
                true
            );

            targetRoot = (GameObject)EditorGUILayout.ObjectField(
                "Target Root (Destination)",
                targetRoot,
                typeof(GameObject),
                true
            );

            EditorGUILayout.Space(6f);
            copyRootRenderer = EditorGUILayout.Toggle("Also Copy Root Renderer", copyRootRenderer);
            matchCaseSensitive = EditorGUILayout.Toggle("Case-Sensitive Name Match", matchCaseSensitive);
            disableSourceLightsOnTarget = EditorGUILayout.Toggle(
                "Disable Lights Under Target",
                disableSourceLightsOnTarget
            );

            EditorGUILayout.Space(10f);

            if (sourceRoot == null || targetRoot == null)
            {
                EditorGUILayout.HelpBox(
                    "Assign both a Source Root and a Target Root to copy lightmap index and scale/offset.",
                    MessageType.Info
                );
            }
            else if (sourceRoot == targetRoot)
            {
                EditorGUILayout.HelpBox(
                    "Source Root and Target Root must be different objects.",
                    MessageType.Warning
                );
            }
            else
            {
                var pairs = FindMatchingRenderers(sourceRoot, targetRoot, copyRootRenderer, matchCaseSensitive);
                EditorGUILayout.HelpBox(
                    $"Matched {pairs.Count} Renderer(s) by name.",
                    MessageType.None
                );

                GUI.enabled = pairs.Count > 0 || disableSourceLightsOnTarget;
                if (GUILayout.Button("Copy Lightmap Data", GUILayout.Height(30f)))
                {
                    ApplyLightmapData(pairs, targetRoot, disableSourceLightsOnTarget);
                }
                GUI.enabled = true;
            }

            EditorGUILayout.EndScrollView();
        }

        private static List<(Renderer source, Renderer target)> FindMatchingRenderers(
            GameObject source,
            GameObject target,
            bool includeRoot,
            bool caseSensitive
        )
        {
            var matches = new List<(Renderer, Renderer)>();

            var sourceLookup = new Dictionary<string, Queue<Renderer>>();
            var sourceRenderers = source.GetComponentsInChildren<Renderer>(true);

            foreach (var r in sourceRenderers)
            {
                if (r == null) continue;
                if (!includeRoot && r.gameObject == source) continue;

                string key = NormalizeName(r.gameObject.name, caseSensitive);
                if (!sourceLookup.TryGetValue(key, out var queue))
                {
                    queue = new Queue<Renderer>();
                    sourceLookup[key] = queue;
                }
                queue.Enqueue(r);
            }

            var targetRenderers = target.GetComponentsInChildren<Renderer>(true);
            foreach (var tr in targetRenderers)
            {
                if (tr == null) continue;
                if (!includeRoot && tr.gameObject == target) continue;

                string key = NormalizeName(tr.gameObject.name, caseSensitive);
                if (sourceLookup.TryGetValue(key, out var queue) && queue.Count > 0)
                {
                    Renderer sr = queue.Peek();
                    if (queue.Count > 1)
                    {
                        queue.Dequeue();
                    }
                    matches.Add((sr, tr));
                }
            }

            return matches;
        }

        private static void ApplyLightmapData(
            List<(Renderer source, Renderer target)> pairs,
            GameObject targetRoot,
            bool disableLights
        )
        {
            int copiedCount = 0;

            foreach (var (src, dst) in pairs)
            {
                if (src == null || dst == null) continue;

                Undo.RecordObject(dst, "Copy Lightmap Data");
                dst.lightmapIndex = src.lightmapIndex;
                dst.lightmapScaleOffset = src.lightmapScaleOffset;
                EditorUtility.SetDirty(dst);
                copiedCount++;
            }

            int disabledLightsCount = 0;
            if (disableLights && targetRoot != null)
            {
                var lights = targetRoot.GetComponentsInChildren<Light>(true);
                foreach (var light in lights)
                {
                    if (light == null || !light.enabled) continue;
                    Undo.RecordObject(light, "Disable Duplicate Target Light");
                    light.enabled = false;
                    EditorUtility.SetDirty(light);
                    disabledLightsCount++;
                }
            }

            Debug.Log(
                $"[LightmapDataCopier] Copied lightmap data to {copiedCount} renderer(s)" +
                (disableLights ? $" and disabled {disabledLightsCount} light(s) under '{targetRoot.name}'." : ".")
            );
        }

        private static string NormalizeName(string name, bool caseSensitive)
        {
            return caseSensitive ? name : name.ToLowerInvariant();
        }
    }
}