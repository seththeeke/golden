using System.Linq;
using Golden.Presentation.Doors;
using Golden.Runtime.Doors;
using Golden.Runtime.Hair;
using Golden.Runtime.Interaction;
using Golden.Runtime.Root;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// The house's working doors (docs/specs/23-house-graybox.md rule 3.20): a root <c>Doors</c> holding <c>DoorRegistry</c> and one
    /// <c>DoorStation</c> per row of <see cref="DoorTable"/>, built like the playground's doors (docs/specs/13-doors.md rule 3.4).
    /// Every door stands in a wall that runs along z, so each door object is turned 90 degrees about y: its local x runs along the wall
    /// (local +x is world -z) and its local z through it. Its panel slides along local x into the wall beside the opening.
    /// </summary>
    internal static class HouseDoors
    {
        private const string DoorsName = "Doors";
        private const string DoorPath = PlaygroundBuilder.ArtFolder + "/Door.mat";

        // Rule 3.20.1: a 3 by 8 ft panel, 0.05 m thick, in a 0.2 m wall.
        private const float Width = 0.9144f;
        private const float Height = 2.4384f;
        private const float PanelThickness = 0.05f;
        private const float WallThickness = 0.2f;

        /// <summary>Local +x is world -z: +1 slides a panel south, -1 north.</summary>
        private const float SlideSouth = 1f;
        private const float SlideNorth = -1f;

        private const float AlongZYaw = 90f;

        /// <summary>
        /// Rule 3.20.1. Each panel slides into the solid wall beside its opening: the kitchen door north into the Great Room's west wall,
        /// the master bedroom door south into its east wall, the bath door south and the closet door north into the wall between them.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Id, string Name, string From, string To, Vector3 Center, string? BlockedBy, float Slide)[] DoorTable =
        {
            ("house-door-kitchen", "Kitchen Door", "house-great-room", "house-kitchen", new Vector3(-10.768f, 0f, -5.5f), "house-gr-kitchen-door", SlideNorth),
            ("house-door-master", "Master Bedroom Door", "house-great-room", "house-master-bedroom", new Vector3(10.768f, 0f, -3.91f), null, SlideSouth),
            ("house-door-master-bath", "Bathroom Door", "house-master-bedroom", "house-master-bath", new Vector3(23.1f, 0f, -2.6f), null, SlideSouth),
            ("house-door-master-closet", "Closet Door", "house-master-bedroom", "house-master-closet", new Vector3(23.1f, 0f, -7.0f), null, SlideNorth),
        };

        /// <summary>
        /// Replaces the root <c>Doors</c> in <paramref name="scene"/> and points <c>GameRoot.doorRegistry</c> at its registry. Call after
        /// <c>HouseHair</c>, so the kitchen door finds its zone; without the root <c>HairZones</c> or the zone, the door has no blocker.
        /// </summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == DoorsName))
            {
                Object.DestroyImmediate(old);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(DoorPath);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{DoorPath} is missing; rebuild the playground first.");
            }

            var zones = scene.GetRootGameObjects().FirstOrDefault(go => go.name == PlaygroundBuilder.HairZonesName);
            var root = new GameObject(DoorsName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var registry = root.AddComponent<DoorRegistry>();
            var authored = new DoorAuthoring[DoorTable.Length];
            for (var i = 0; i < DoorTable.Length; i++)
            {
                var row = DoorTable[i];
                var door = new GameObject(row.Id) { layer = InteractionScanner.StationLayer };
                door.transform.SetParent(root.transform, false);
                door.transform.SetPositionAndRotation(row.Center, Quaternion.Euler(0f, AlongZYaw, 0f));

                var authoring = door.AddComponent<DoorAuthoring>();
                authoring.Configure(row.Id, row.Name, row.From, row.To, Blocker(zones, row.BlockedBy));
                authored[i] = authoring;

                var box = door.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, Height / 2f, 0f);
                box.size = new Vector3(Width, Height, WallThickness);
                door.AddComponent<DoorStation>().Configure(authoring, box);

                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "Panel";
                panel.layer = door.layer;
                Object.DestroyImmediate(panel.GetComponent<Collider>());
                panel.transform.SetParent(door.transform, false);
                panel.transform.localPosition = new Vector3(0f, Height / 2f, 0f);
                panel.transform.localScale = new Vector3(Width, Height, PanelThickness);
                var renderer = panel.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                panel.AddComponent<DoorView>().Configure(row.Id, panel.transform, row.Slide);

                door.AddComponent<InteractableHighlight>().Configure(new Renderer[] { renderer });
            }

            registry.SetDoors(authored);

            var gameRoot = scene.GetRootGameObjects().Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            if (gameRoot != null)
            {
                PlaygroundBuilder.SetFields(gameRoot, ("doorRegistry", registry));
            }
        }

        /// <summary>The zone named <paramref name="zoneId"/> under <paramref name="zones"/>, or null when either is missing.</summary>
        private static HairZoneAuthoring? Blocker(GameObject? zones, string? zoneId)
        {
            if (zones == null || zoneId == null)
            {
                return null;
            }

            var zone = zones.transform.Find(zoneId);
            return zone != null ? zone.GetComponent<HairZoneAuthoring>() : null;
        }
    }
}
