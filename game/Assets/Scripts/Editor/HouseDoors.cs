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
    /// The house's working doors (docs/specs/23-house-graybox.md rules 3.20 and 3.23.5): a root <c>Doors</c> holding <c>DoorRegistry</c>
    /// and one <c>DoorStation</c> per row of <see cref="DoorTable"/>, built like the playground's doors (docs/specs/13-doors.md rule 3.4).
    /// A door in a wall that runs along z is turned 90 degrees about y, so its local x runs along the wall (local +x is world -z); a door
    /// in a wall that runs along x is not turned (local +x is world +x). Its local z runs through the wall, and its panel slides along
    /// local x into the wall beside the opening.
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

        /// <summary>A door in a wall along z: local +x is world -z.</summary>
        private const float AlongZYaw = 90f;

        /// <summary>A door in a wall along x: local +x is world +x.</summary>
        private const float AlongXYaw = 0f;

        /// <summary>In a wall along z, +1 slides a panel south and -1 north.</summary>
        private const float SlideSouth = 1f;
        private const float SlideNorth = -1f;

        /// <summary>In a wall along x, +1 slides a panel east and -1 west.</summary>
        private const float SlideEast = 1f;

        /// <summary>
        /// Rules 3.20.1 and 3.23.5. Each panel slides into the solid wall beside its opening, never toward another opening or a window:
        /// the kitchen door north and the master bedroom door south in the Great Room's side walls, the bath door south and the closet
        /// door north into the wall between them; the hall doors south in the Great Room's side walls; the garage door north in the
        /// kitchen's west wall; the pool's garden door north, toward the short end of the pool's west wall; the game room door south in
        /// the pool hall's east wall; the boy's bath door south and the girl's north in the bath's west wall; and every door in a wall
        /// along x east: the garden door in the garage's north wall, the pool door into the pool's wall east of the pool hall (the part
        /// shared with the game room, which holds no window), the weight room's two doors, and the boy's and girl's doors.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Id, string Name, string From, string To, Vector3 Center, string? BlockedBy, float Yaw, float Slide)[] DoorTable =
        {
            ("house-door-kitchen", "Kitchen Door", "house-great-room", "house-kitchen", new Vector3(-10.768f, 0f, -5.5f), "house-gr-kitchen-door", AlongZYaw, SlideNorth),
            ("house-door-master", "Master Bedroom Door", "house-great-room", "house-master-bedroom", new Vector3(10.768f, 0f, -3.91f), "house-gr-ocean-master", AlongZYaw, SlideSouth),
            ("house-door-master-bath", "Bathroom Door", "house-master-bedroom", "house-master-bath", new Vector3(23.1f, 0f, -2.6f), null, AlongZYaw, SlideSouth),
            ("house-door-master-closet", "Closet Door", "house-master-bedroom", "house-master-closet", new Vector3(23.1f, 0f, -7.0f), null, AlongZYaw, SlideNorth),
            ("house-door-west-hall", "West Hall Door", "house-great-room", "house-hall-west", new Vector3(-10.768f, 0f, 2.57f), "house-gr-pile-west-hall", AlongZYaw, SlideSouth),
            ("house-door-east-hall", "East Hall Door", "house-great-room", "house-hall-east", new Vector3(10.768f, 0f, 3.05f), "house-gr-ocean-east-hall", AlongZYaw, SlideSouth),
            ("house-door-garage", "Garage Door", "house-kitchen", "house-garage", new Vector3(-30.58f, 0f, -6.0f), null, AlongZYaw, SlideNorth),
            ("house-door-garden", "Garden Door", "house-garage", "house-garden", new Vector3(-39.0f, 0f, 2.6f), null, AlongXYaw, SlideEast),
            ("house-door-pool", "Pool Door", "house-hall-pool", "house-pool", new Vector3(-22.2f, 0f, 13.7f), null, AlongXYaw, SlideEast),
            ("house-door-pool-garden", "Pool Garden Door", "house-pool", "house-garden", new Vector3(-35.1f, 0f, 24.0f), null, AlongZYaw, SlideNorth),
            ("house-door-game-room", "Game Room Door", "house-hall-pool", "house-game-room", new Vector3(-20.9f, 0f, 11.6f), null, AlongZYaw, SlideSouth),
            ("house-door-gym", "Weight Room Door", "house-hall-north", "house-gym", new Vector3(9.75f, 0f, 13.5f), null, AlongXYaw, SlideEast),
            ("house-door-game-gym", "Weight Room Side Door", "house-game-room", "house-gym", new Vector3(0.4f, 0f, 13.5f), null, AlongXYaw, SlideEast),
            ("house-door-kid-boy", "Boy's Bedroom Door", "house-hall-east", "house-kid-boy", new Vector3(26.0f, 0f, 4.3f), null, AlongXYaw, SlideEast),
            ("house-door-kid-girl", "Girl's Bedroom Door", "house-hall-north", "house-kid-girl", new Vector3(17.5f, 0f, 13.5f), null, AlongXYaw, SlideEast),
            ("house-door-bath-boy", "Boy's Bath Door", "house-kid-boy", "house-kids-bath", new Vector3(33.4f, 0f, 11.5f), null, AlongZYaw, SlideSouth),
            ("house-door-bath-girl", "Girl's Bath Door", "house-kid-girl", "house-kids-bath", new Vector3(33.4f, 0f, 15.3f), null, AlongZYaw, SlideNorth),
            ("house-door-goldie", "Goldie's Door", "house-hall-east", "goldies-room", new Vector3(35.2f, 0f, 2.9f), null, AlongZYaw, SlideSouth),
        };

        /// <summary>
        /// Replaces the root <c>Doors</c> in <paramref name="scene"/> and points <c>GameRoot.doorRegistry</c> at its registry. Call after
        /// <c>HouseHair</c>, so the kitchen and hall doors find their zones; without the root <c>HairZones</c> or a zone, its door has no blocker.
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
            // The hair of a room shows once a door into it opens (docs/specs/28-hair-at-scale.md rule 3.1.4).
            root.AddComponent<Golden.Presentation.Hair.HairRevealer>();
            var authored = new DoorAuthoring[DoorTable.Length];
            for (var i = 0; i < DoorTable.Length; i++)
            {
                var row = DoorTable[i];
                var door = new GameObject(row.Id) { layer = InteractionScanner.StationLayer };
                door.transform.SetParent(root.transform, false);
                door.transform.SetPositionAndRotation(row.Center, Quaternion.Euler(0f, row.Yaw, 0f));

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
