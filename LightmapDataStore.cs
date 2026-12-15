using UnityEngine;

namespace KershTools
{
    /// <summary>
    /// Holds lightmap index + scale/offset for renderers that were NOT part of the bake.
    /// Plain MonoBehaviour (no Udon). VRChat strips it from the uploaded world after
    /// LightmapDataStoreProcessor has applied the data.
    /// Must live outside any Editor folder.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public class LightmapDataStore : MonoBehaviour
    {
        [System.Serializable]
        public struct Entry
        {
            public Renderer renderer;
            public int lightmapIndex;
            public Vector4 scaleOffset;
        }

        public Entry[] entries = new Entry[0];

        public void Apply()
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (e.renderer == null) continue;
                e.renderer.lightmapIndex = e.lightmapIndex;
                e.renderer.lightmapScaleOffset = e.scaleOffset;
            }
        }

#if UNITY_EDITOR
        // Editor play mode / ClientSim fallback in case the scene callback didn't run.
        private void Awake()
        {
            Apply();
        }
#endif
    }
}