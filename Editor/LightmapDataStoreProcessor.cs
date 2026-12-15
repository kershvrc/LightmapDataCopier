using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace KershTools.Editor
{
    /// <summary>
    /// Re-applies stored lightmap data when a scene is processed
    /// (entering play mode and building/uploading), after Unity's own lightmap setup.
    /// </summary>
    public class LightmapDataStoreProcessor : IProcessSceneWithReport
    {
        // Run early so VRChat's own processing sees the final renderer state.
        public int callbackOrder => -1000;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var store in root.GetComponentsInChildren<LightmapDataStore>(true))
                {
                    store.Apply();
                }
            }
        }
    }
}