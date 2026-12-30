using System.Linq;
using Golden.Runtime.Hair;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Fills the active scene's zone registry with every authored zone and the player.</summary>
    public static class ZoneRegistryMenu
    {
        /// <summary>Menu Golden/Refresh Zone Registry.</summary>
        [MenuItem("Golden/Refresh Zone Registry")]
        public static void Refresh()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var registry = roots.Select(r => r.GetComponentInChildren<HairZoneRegistry>(true)).FirstOrDefault(r => r != null);
            var player = roots.FirstOrDefault(r => r.name == "Player");
            if (registry == null || player == null)
            {
                Debug.LogWarning("[Zones] The active scene needs a HairZoneRegistry and a root Player.");
                return;
            }

            var zones = roots.SelectMany(r => r.GetComponentsInChildren<HairZoneAuthoring>(true)).ToArray();
            registry.SetZones(zones, player.transform);
            EditorUtility.SetDirty(registry);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
