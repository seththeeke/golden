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
    /// <summary>The Great Room's starting hair (docs/specs/23-house-graybox.md rule 3.21): the piles of rule 3.21.2 and the drapes of rule 3.21.3 under the root <c>HairZones</c>, and the root <c>HairZoneRegistry</c>, wired as in the playground.</summary>
    /// <remarks>Runs after the furniture, the player and the <c>GameRoot</c> exist, and before <c>PlaygroundBuilder.WireConsumers</c>.</remarks>
    internal static class HouseHair
    {
        /// <summary>The Great Room's pile density, hair per square meter of footprint: three times the playground's, by the owner's request of 2027-01-01 (rule 3.21.1).</summary>
        private const double PileHairPerSquareMeter = 72.0;

        /// <summary>A drape's hair per square meter of top (rule 3.21.3).</summary>
        private const double DrapeHairPerSquareMeter = 180.0;

        /// <summary>The prefix of every drape zone id; the piece's name follows in lower case.</summary>
        private const string DrapePrefix = "house-gr-drape-";

        /// <summary>Rule 3.21.2's piles: id, center (x, z) and radius.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Id, float X, float Z, float Radius)[] Piles =
        {
            ("house-gr-drift-northeast", 5.7f, 0.55f, 4.9f),
            ("house-gr-pile-master", 8.3f, -4.6f, 2.3f),
            ("house-gr-pile-southeast", 7.6f, -7.4f, 1.7f),
            ("house-gr-pile-west-hall", -8.7f, 2.6f, 2.25f),
            ("house-gr-pile-dining-north", -6.5f, 2.9f, 3.55f),
            ("house-gr-pile-hearth", -2.0f, 3.6f, 2.4f),
            ("house-gr-pile-dining-west", -9.4f, -1.2f, 1.3f),
            ("house-gr-pile-seating", -4.6f, -1.4f, 1.4f),
            ("house-gr-kitchen-door", -9.9f, -5.5f, 0.7f),
            ("house-gr-pile-long-table-east", 4.4f, -6.2f, 1.5f),
            ("house-gr-pile-entry-east", 3.2f, -8.3f, 1.0f),
            ("house-gr-pile-seating-south", -4.0f, -4.9f, 1.4f),
            ("house-gr-pile-dining-south", -7.8f, -3.6f, 1.0f),
            ("house-gr-pile-hearth-east", 1.8f, 4.4f, 1.3f),
            ("house-gr-pile-couch-nook", 0.0f, 2.6f, 0.9f),
        };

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
            foreach (var pile in Piles)
            {
                var zone = new GameObject(pile.Id);
                zone.transform.SetParent(root.transform, false);
                zone.transform.position = new Vector3(pile.X, 0f, pile.Z);
                var authoring = zone.AddComponent<HairZoneAuthoring>();
                authoring.Configure(pile.Id, HouseBuilder.GreatRoom, pile.Radius, Round(PileHairPerSquareMeter * System.Math.PI * pile.Radius * pile.Radius), HairZoneShape.PILE);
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
