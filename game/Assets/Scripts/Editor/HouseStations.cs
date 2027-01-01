using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// The house's pantry and deposit bin (docs/specs/23-house-graybox.md rule 3.12): the playground's <c>GarbageBin.prefab</c> and
    /// <c>Pantry.prefab</c>, loaded as they are, under the root <c>Stations</c>, and the root <c>PantryPanel</c>, wired as in the playground.
    /// </summary>
    internal static class HouseStations
    {
        private const string StationsName = "Stations";
        private const string PantryPanelName = "PantryPanel";

        /// <summary>
        /// Rule 3.12.1: the pantry in the south-west corner. Its body is 1.2 m wide and 0.6 m deep about its origin, so its west side sits
        /// 0.05 m from the west wall's face (x -10.668) and its back 0.05 m from the south wall's face (z -9.144).
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 PantryPosition = new Vector3(-10.018f, 0f, -8.794f);

        /// <summary>
        /// Rule 3.12.1: the bin against the south wall. Its widest part, the lid's lip, reaches 0.334 m from its origin, so its footprint sits
        /// 0.05 m from the south wall's face and 0.3 m east of the pantry's east side (x -9.418).
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 BinPosition = new Vector3(-8.784f, 0f, -8.76f);

        /// <summary>
        /// Replaces <c>Stations</c> and <c>PantryPanel</c> in <paramref name="scene"/>. Both prefabs face their local +z (the pantry's door
        /// line sits on +z), so the identity rotation faces them north into the room. Call after the player exists, so the panel reads its input.
        /// </summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == StationsName || go.name == PantryPanelName))
            {
                Object.DestroyImmediate(old);
            }

            var stations = new GameObject(StationsName);
            SceneManager.MoveGameObjectToScene(stations, scene);
            Place(stations.transform, scene, PlaygroundBuilder.GarbageBinPrefabPath, BinPosition);
            var pantry = Place(stations.transform, scene, PlaygroundBuilder.PantryPrefabPath, PantryPosition);

            var panelRoot = new GameObject(PantryPanelName);
            SceneManager.MoveGameObjectToScene(panelRoot, scene);
            var document = panelRoot.AddComponent<UnityEngine.UIElements.UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/PantryPanel.uxml");
            document.sortingOrder = 10;
            var panel = panelRoot.AddComponent<Golden.Runtime.Pantry.PantryPanel>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            PlaygroundBuilder.SetFields(panel, ("document", document), ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null), ("art", PantryArtBaker.Catalog()));
            PlaygroundBuilder.SetFields(pantry.GetComponent<Golden.Runtime.Stations.PantryStation>(), ("panel", panel));
        }

        /// <summary>An instance of the prefab at <paramref name="path"/> under <paramref name="stations"/>, facing north.</summary>
        private static GameObject Place(Transform stations, Scene scene, string path, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(stations, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            return instance;
        }
    }
}
