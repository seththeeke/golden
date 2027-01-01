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
    /// <summary>The Great Room's starting hair (docs/specs/23-house-graybox.md rule 3.21): the layout of rule 3.21.2 and the drapes of rule 3.21.3 under the root <c>HairZones</c>, and the root <c>HairZoneRegistry</c>, wired as in the playground.</summary>
    /// <remarks>Runs after the furniture, the player and the <c>GameRoot</c> exist, and before <c>PlaygroundBuilder.WireConsumers</c>.</remarks>
    internal static class HouseHair
    {
        /// <summary>The Great Room's pile density at depth 1, hair per square meter of footprint: three times the playground's, by the owner's request of 2027-01-01 (rule 3.21.1).</summary>
        private const double PileHairPerSquareMeter = 72.0;

        /// <summary>A drape's hair per square meter of top (rule 3.21.3).</summary>
        private const double DrapeHairPerSquareMeter = 180.0;

        /// <summary>The prefix of every drape zone id; the piece's name follows in lower case.</summary>
        private const string DrapePrefix = "house-gr-drape-";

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

        /// <summary>Rule 3.21.3's pieces under the root <c>Furniture</c> that carry a drape.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly string[] DrapePieces = { "CouchSouth", "CouchWest", "CouchEast", "CoffeeTable", "LongTable", "DiningTable" };

        /// <summary>Replaces the roots <c>HairZones</c> and <c>HairZoneRegistry</c> in <paramref name="scene"/> and points <c>GameRoot.zoneRegistry</c> at the new registry.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == PlaygroundBuilder.HairZonesName || go.name == PlaygroundBuilder.ZoneRegistryName))
            {
                Object.DestroyImmediate(old);
            }

            var furniture = scene.GetRootGameObjects().FirstOrDefault(go => go.name == HouseFurniture.RootName);
            if (furniture == null)
            {
                throw new System.InvalidOperationException($"The house has no root {HouseFurniture.RootName}; run HouseFurniture.Build first.");
            }

            var root = new GameObject(PlaygroundBuilder.HairZonesName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var authored = new List<HairZoneAuthoring>();
            foreach (var pile in HairLayout.Piles(Plan))
            {
                var zone = new GameObject(pile.Id);
                zone.transform.SetParent(root.transform, false);
                zone.transform.position = new Vector3((float)pile.X, 0f, (float)pile.Z);
                var authoring = zone.AddComponent<HairZoneAuthoring>();
                authoring.Configure(pile.Id, HouseBuilder.GreatRoom, (float)pile.Radius, (float)pile.Hair, HairZoneShape.PILE);
                PlaygroundBuilder.AddPileVisual(zone);
                authored.Add(authoring);
            }

            foreach (var piece in DrapePieces)
            {
                var surface = Surface(furniture.transform, piece);
                var top = surface.Top;
                var id = DrapePrefix + piece.ToLowerInvariant();
                var zone = new GameObject(id);
                zone.transform.SetParent(root.transform, false);
                zone.transform.position = top.Center;
                var authoring = zone.AddComponent<HairZoneAuthoring>();
                var radius = top.Size.magnitude / 2f;
                authoring.Configure(id, HouseBuilder.GreatRoom, radius, Round(DrapeHairPerSquareMeter * top.Size.x * top.Size.y), HairZoneShape.DRAPE, surface);
                PlaygroundBuilder.AddDrapeVisual(zone, surface);
                authored.Add(authoring);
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
                throw new System.InvalidOperationException($"{HouseFurniture.RootName}/{name} with a FurnitureAuthoring is missing; run HouseLiving.Build and HouseDining.Build first.");
            }

            return authoring;
        }

        /// <summary>Rounds half away from zero, as the spec's <c>round</c>.</summary>
        private static float Round(double hair) => (float)System.Math.Round(hair, System.MidpointRounding.AwayFromZero);
    }
}
