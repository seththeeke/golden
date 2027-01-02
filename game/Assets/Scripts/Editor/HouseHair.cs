using System.Collections.Generic;
using System.Linq;
using Golden.Core.Hair;
using Golden.Runtime.Furniture;
using Golden.Runtime.Hair;
using Golden.Runtime.Root;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// The house's starting hair: the Great Room's (docs/specs/23-house-graybox.md rule 3.21) and every room the room table of
    /// docs/specs/30-room-hair.md has laid out, each a layout and its drapes under the root <c>HairZones</c>, and the root
    /// <c>HairZoneRegistry</c>, wired as in the playground.
    /// </summary>
    /// <remarks>Runs after the furniture, the player and the <c>GameRoot</c> exist, and before <c>PlaygroundBuilder.WireConsumers</c>.</remarks>
    internal static class HouseHair
    {
        /// <summary>The Great Room's pile density at depth 1, hair per square meter of footprint: three times the playground's, by the owner's request of 2027-01-01 (rule 3.21.1).</summary>
        private const double PileHairPerSquareMeter = 72.0;

        /// <summary>How far from the pool's water a heap's edge may lie and still be wet, in meters (docs/specs/30-room-hair.md rule 3.12.1).</summary>
        private const double WetReach = 1.5;

        /// <summary>A drape's hair per square meter of top (rule 3.21.3).</summary>
        private const double DrapeHairPerSquareMeter = 180.0;

        /// <summary>The kitchen table's drape, twice a Great Room drape's hair (docs/specs/30-room-hair.md rule 3.2.3).</summary>
        private const double KitchenTableHairPerSquareMeter = 2.0 * DrapeHairPerSquareMeter;

        /// <summary>
        /// Rule 3.21.2's plan: half the floor in heaps, an ocean east of the living room that holds the master bedroom and east hall doors,
        /// thinning toward the kitchen door, with the way from the entry to the pantry, the bin and the kitchen door kept clear,
        /// and extra-large heaps at the west hall door. The blueprint for every room's hair.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan Plan = new HairLayoutPlan(
            "house-gr-heap-",
            -10.668,
            10.668,
            -9.144,
            5.4864,
            2.0,
            2027,
            PileHairPerSquareMeter,
            0.42,
            new HairShore(1.0, 0.0, -0.5, 4.2, 0.7, 6.0),
            new HairDeepening(1.0, 0.0, -4.0, -2.0, 2.0),
            new[] { new HairTaper(-10.668, -5.5, 2.0, 12.0, 0.3) },
            new[]
            {
                new HairLane(0.0, -10.0, 0.0, -4.9, 1.5),
                new HairLane(1.2, -7.9, -9.6, -7.9, 1.15),
                new HairLane(-8.0, -8.0, -8.6, -5.5, 0.9),
            },
            new[]
            {
                new HairGate("house-gr-kitchen-door", -9.9, -5.5, 0.8, 1.0),
                new HairGate("house-gr-pile-west-hall", -8.9, 2.6, 3.0, 1.7),
                new HairGate("house-gr-pile-west-hall-north", -6.6, 4.2, 2.3, 1.5),
                new HairGate("house-gr-pile-west-hall-south", -9.2, -0.1, 2.0, 1.4),
                new HairGate("house-gr-ocean-master", 9.2, -3.9, 2.4, 1.6),
                new HairGate("house-gr-ocean-east-hall", 9.2, 3.05, 2.4, 1.6),
            });

        /// <summary>
        /// docs/specs/30-room-hair.md rule 3.2: the kitchen. Both lanes beside the island are held by a heap across each, the floor fills
        /// toward the appliances on the north wall, heaps gather round the table, the way in from the Great Room reaches the table,
        /// and the wine cellar stands clear.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan KitchenPlan = new HairLayoutPlan(
            "house-kt-heap-",
            -30.48,
            -10.87,
            -9.144,
            -1.4,
            2.0,
            2028,
            PileHairPerSquareMeter,
            0.5,
            new HairShore(0.0, 1.0, -6.0, -2.6, 0.6, 5.0),
            new HairDeepening(0.0, 1.0, -5.5, -3.0, 1.6),
            new[] { new HairTaper(-13.2, -7.5, 1.4, 3.2, 1.7) },
            new[]
            {
                new HairLane(-10.4, -5.5, -16.5, -5.5, 0.9),
                new HairLane(-23.6, -5.0, -19.4, -5.0, 0.8),
                new HairLane(-15.0, -2.5, -11.8, -2.5, 2.0),
            },
            new[]
            {
                new HairGate("house-kt-pile-island-north", -21.5, -2.8, 1.55, 1.6),
                new HairGate("house-kt-pile-island-south", -21.5, -7.7, 1.6, 1.5),
                new HairGate("house-kt-pile-table", -13.2, -7.6, 1.3, 1.3),
            });

        /// <summary>Every room with hair: its level room, its plan, the root its drapes' pieces stand under, its drape id prefix, and each drape's piece and hair per square meter of top.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Room, HairLayoutPlan Plan, string FurnitureRoot, string DrapePrefix, (string Piece, double HairPerSquareMeter)[] Drapes)[] Rooms =
        {
            (HouseBuilder.GreatRoom, Plan, HouseFurniture.RootName, "house-gr-drape-", new[]
            {
                ("CouchSouth", DrapeHairPerSquareMeter),
                ("CouchWest", DrapeHairPerSquareMeter),
                ("CouchEast", DrapeHairPerSquareMeter),
                ("CoffeeTable", DrapeHairPerSquareMeter),
                ("LongTable", DrapeHairPerSquareMeter),
                ("DiningTable", DrapeHairPerSquareMeter),
            }),
            (HouseKitchen.Room, KitchenPlan, HouseKitchen.FurnitureRootName, "house-kt-drape-", new[] { ("KitchenTable", KitchenTableHairPerSquareMeter) }),
        };

        /// <summary>Replaces the roots <c>HairZones</c> and <c>HairZoneRegistry</c> in <paramref name="scene"/> and points <c>GameRoot.zoneRegistry</c> at the new registry.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == PlaygroundBuilder.HairZonesName || go.name == PlaygroundBuilder.ZoneRegistryName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(PlaygroundBuilder.HairZonesName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var authored = new List<HairZoneAuthoring>();
            foreach (var (room, plan, furnitureRoot, drapePrefix, drapes) in Rooms.Concat(HouseRoomPlans.Rooms))
            {
                var furniture = scene.GetRootGameObjects().FirstOrDefault(go => go.name == furnitureRoot);
                if (furniture == null)
                {
                    throw new System.InvalidOperationException($"The house has no root {furnitureRoot}; build its furniture first.");
                }

                foreach (var pile in HairLayout.Piles(plan))
                {
                    var zone = new GameObject(pile.Id);
                    zone.transform.SetParent(root.transform, false);
                    zone.transform.position = new Vector3((float)pile.X, 0f, (float)pile.Z);
                    var authoring = zone.AddComponent<HairZoneAuthoring>();
                    authoring.Configure(pile.Id, room, (float)pile.Radius, (float)pile.Hair, HairZoneShape.PILE);
                    PlaygroundBuilder.AddPileVisual(zone);
                    if (room == HousePool.Room)
                    {
                        // docs/specs/30-room-hair.md rule 3.12.1: heaps beside the water are wet.
                        zone.GetComponent<Golden.Presentation.Hair.HairPileVisual>().SetWetness((float)HairWetness.Of(
                            pile.X, pile.Z, pile.Radius, HousePool.PoolWest, HousePool.PoolEast, HousePool.PoolSouth, HousePool.PoolNorth, WetReach));
                    }

                    authored.Add(authoring);
                }

                foreach (var (piece, density) in drapes)
                {
                    var surface = Surface(furniture.transform, piece);
                    var top = surface.Top;
                    var id = drapePrefix + piece.ToLowerInvariant();
                    var zone = new GameObject(id);
                    zone.transform.SetParent(root.transform, false);
                    zone.transform.position = top.Center;
                    var authoring = zone.AddComponent<HairZoneAuthoring>();
                    var radius = top.Size.magnitude / 2f;
                    authoring.Configure(id, room, radius, Round(density * top.Size.x * top.Size.y), HairZoneShape.DRAPE, surface);
                    PlaygroundBuilder.AddDrapeVisual(zone, surface);
                    authored.Add(authoring);
                }
            }

            var registryObject = new GameObject(PlaygroundBuilder.ZoneRegistryName);
            SceneManager.MoveGameObjectToScene(registryObject, scene);
            var registry = registryObject.AddComponent<HairZoneRegistry>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            if (player == null)
            {
                throw new System.InvalidOperationException("The house has no root Player; place the player first.");
            }

            registry.SetZones(authored.ToArray(), player.transform);

            var gameRoot = scene.GetRootGameObjects().Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            if (gameRoot == null)
            {
                throw new System.InvalidOperationException("The house has no GameRoot; place it first.");
            }

            var so = new SerializedObject(gameRoot);
            so.FindProperty("zoneRegistry").objectReferenceValue = registry;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The <c>FurnitureAuthoring</c> of the piece named <paramref name="name"/> under <paramref name="furniture"/>.</summary>
        private static FurnitureAuthoring Surface(Transform furniture, string name)
        {
            var piece = furniture.Find(name);
            var authoring = piece == null ? null : piece.GetComponent<FurnitureAuthoring>();
            if (authoring == null)
            {
                throw new System.InvalidOperationException($"{furniture.name}/{name} with a FurnitureAuthoring is missing; build its room's furniture first.");
            }

            return authoring;
        }

        /// <summary>Rounds half away from zero, as the spec's <c>round</c>.</summary>
        private static float Round(double hair) => (float)System.Math.Round(hair, System.MidpointRounding.AwayFromZero);
    }
}
