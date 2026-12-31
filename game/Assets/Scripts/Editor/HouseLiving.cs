using System.Linq;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>Writes the living room's furniture prefabs and places the living room under the root <c>Furniture</c> (docs/specs/23-house-graybox.md rule 3.13).</summary>
    /// <remarks>Runs after <see cref="HouseFurniture.Build"/>, which creates the root.</remarks>
    internal static class HouseLiving
    {
        // Rule 3.13.1's sizes.
        private const float EndTableSide = 0.6f;
        private const float EndTableHeight = 0.55f;
        private const float LampSide = 0.3f;
        private const float LampHeight = 0.65f;
        private const float LampBaseSide = 0.2f;
        private const float LampBaseHeight = 0.03f;
        private const float LampStemSide = 0.025f;
        private const float LampShadeHeight = 0.25f;
        private const float CoffeeTableSide = 1.0668f;
        private const float CoffeeTableHeight = 0.425f;
        private const float LongTableLength = 2.2f;
        private const float LongTableHeight = 0.9144f;
        private const float LongTableDepth = 0.4f;
        private const float StoolSide = 0.35f;
        private const float StoolHeight = 0.6604f;

        // Board and leg sizes of the tables and the stool.
        private const float TableTop = 0.05f;
        private const float TableLeg = 0.05f;
        private const float LongTableTop = 0.04f;
        private const float StoolSeat = 0.04f;
        private const float StoolLeg = 0.04f;

        /// <summary>Every prefab's front faces local -z (docs/specs/14-furniture.md), so yaw 180 faces it north.</summary>
        private const float FacingNorth = 180f;

        /// <summary>Yaw that faces a prefab's local -z front east.</summary>
        private const float FacingEast = -90f;

        /// <summary>Yaw that faces a prefab's local -z front west.</summary>
        private const float FacingWest = 90f;

        /// <summary><c>LampShade.mat</c>'s color (rule 3.13.1).</summary>
        private const int LampShadeColor = 0xE8DCC0;

        /// <summary>Adds rule 3.13's pieces to the scene's root <c>Furniture</c>, rewriting their prefabs first; the playground's couch prefab is loaded as it is.</summary>
        internal static void Build(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == HouseFurniture.RootName);
            if (root == null)
            {
                throw new System.InvalidOperationException($"The house has no root {HouseFurniture.RootName}; run HouseFurniture.Build first.");
            }

            var wood = Placeholder("Wood");
            var darkWood = Placeholder("DarkWood");
            var frame = Placeholder("Frame");
            var shade = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/LampShade.mat");
            if (shade == null)
            {
                shade = PlaygroundBuilder.LitMaterial("LampShade", PlaygroundBuilder.Hex(LampShadeColor));
            }

            var couchPath = $"{PlaygroundBuilder.FurniturePrefabFolder}/Couch.prefab";
            var couch = AssetDatabase.LoadAssetAtPath<GameObject>(couchPath);
            if (couch == null)
            {
                throw new System.InvalidOperationException($"{couchPath} is missing; rebuild the playground first.");
            }

            var endTable = EndTablePrefab(wood);
            var lamp = LampPrefab(frame, shade);
            var coffeeTable = SquareCoffeeTablePrefab(wood);
            var longTable = LongTablePrefab(darkWood);
            var stool = StoolPrefab(darkWood);

            var parent = root.transform;

            // Rule 3.13.2: a U open to the fireplace.
            Place(couch, "CouchSouth", parent, scene, new Vector3(0f, 0f, -0.6f), FacingNorth);
            Place(couch, "CouchWest", parent, scene, new Vector3(-1.55f, 0f, 0.95f), FacingEast);
            Place(couch, "CouchEast", parent, scene, new Vector3(1.55f, 0f, 0.95f), FacingWest);

            // Rule 3.13.3: an end table in each corner, a lamp centered on its top.
            Place(endTable, "EndTableWest", parent, scene, new Vector3(-1.55f, 0f, -0.6f), 0f);
            Place(endTable, "EndTableEast", parent, scene, new Vector3(1.55f, 0f, -0.6f), 0f);
            Place(lamp, "LampWest", parent, scene, new Vector3(-1.55f, EndTableHeight, -0.6f), 0f);
            Place(lamp, "LampEast", parent, scene, new Vector3(1.55f, EndTableHeight, -0.6f), 0f);

            // Rule 3.13.4.
            Place(coffeeTable, "CoffeeTable", parent, scene, new Vector3(0f, 0f, 0.95f), 0f);

            // Rule 3.13.5: the long table behind CouchSouth, the stools on its south side.
            Place(longTable, "LongTable", parent, scene, new Vector3(0f, 0f, -1.3f), 0f);
            var stoolX = new[] { -0.7f, 0f, 0.7f };
            for (var i = 0; i < stoolX.Length; i++)
            {
                Place(stool, $"Stool{i + 1}", parent, scene, new Vector3(stoolX[i], 0f, -1.75f), 0f);
            }
        }

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>, with its label overridden to the same text (docs/specs/14-furniture.md rule 3.1.3).</summary>
        private static void Place(GameObject prefab, string name, Transform root, Scene scene, Vector3 position, float yaw)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            piece.name = name;
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var authoring = new SerializedObject(piece.GetComponent<FurnitureAuthoring>());
            authoring.FindProperty("label").stringValue = name;
            authoring.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>End table: a square top on four legs; the hair lies on the top.</summary>
        private static GameObject EndTablePrefab(Material wood) =>
            PlaygroundBuilder.FurniturePrefab("EndTable", FurnitureKind.END_TABLE, new Vector3(EndTableSide, EndTableHeight, EndTableSide), new Vector3(0f, EndTableHeight, 0f), new Vector2(EndTableSide, EndTableSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, EndTableHeight - (TableTop / 2f), 0f), new Vector3(EndTableSide, TableTop, EndTableSide), wood);
                var leg = (EndTableSide / 2f) - (TableLeg / 2f);
                PlaygroundBuilder.Legs(root, leg, leg, new Vector3(TableLeg, EndTableHeight - TableTop, TableLeg), wood);
            });

        /// <summary>Lamp: a round base, a thin stem and a round shade on top; the hair lies on the shade. A cylinder primitive is 2 units tall at scale 1.</summary>
        private static GameObject LampPrefab(Material frame, Material shade)
        {
            var stemHeight = LampHeight - LampBaseHeight - LampShadeHeight;
            return PlaygroundBuilder.FurniturePrefab("Lamp", FurnitureKind.LAMP, new Vector3(LampSide, LampHeight, LampSide), new Vector3(0f, LampHeight, 0f), new Vector2(LampSide, LampSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, LampBaseHeight / 2f, 0f), new Vector3(LampBaseSide, LampBaseHeight / 2f, LampBaseSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Stem", root, new Vector3(0f, LampBaseHeight + (stemHeight / 2f), 0f), new Vector3(LampStemSide, stemHeight / 2f, LampStemSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Shade", root, new Vector3(0f, LampHeight - (LampShadeHeight / 2f), 0f), new Vector3(LampSide, LampShadeHeight / 2f, LampSide), shade);
            });
        }

        /// <summary>Square coffee table: a 3.5 ft square top on four legs; the hair lies on the top.</summary>
        private static GameObject SquareCoffeeTablePrefab(Material wood) =>
            PlaygroundBuilder.FurniturePrefab("SquareCoffeeTable", FurnitureKind.COFFEE_TABLE, new Vector3(CoffeeTableSide, CoffeeTableHeight, CoffeeTableSide), new Vector3(0f, CoffeeTableHeight, 0f), new Vector2(CoffeeTableSide, CoffeeTableSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, CoffeeTableHeight - (TableTop / 2f), 0f), new Vector3(CoffeeTableSide, TableTop, CoffeeTableSide), wood);
                var leg = (CoffeeTableSide / 2f) - (TableLeg / 2f);
                PlaygroundBuilder.Legs(root, leg, leg, new Vector3(TableLeg, CoffeeTableHeight - TableTop, TableLeg), wood);
            });

        /// <summary>Long table: a counter-height top on four legs; local x runs along its length. The hair lies on the top.</summary>
        private static GameObject LongTablePrefab(Material darkWood) =>
            PlaygroundBuilder.FurniturePrefab("LongTable", FurnitureKind.LONG_TABLE, new Vector3(LongTableLength, LongTableHeight, LongTableDepth), new Vector3(0f, LongTableHeight, 0f), new Vector2(LongTableLength, LongTableDepth), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, LongTableHeight - (LongTableTop / 2f), 0f), new Vector3(LongTableLength, LongTableTop, LongTableDepth), darkWood);
                PlaygroundBuilder.Legs(root, (LongTableLength / 2f) - (TableLeg / 2f), (LongTableDepth / 2f) - (TableLeg / 2f), new Vector3(TableLeg, LongTableHeight - LongTableTop, TableLeg), darkWood);
            });

        /// <summary>Stool: a square seat on four legs; the hair lies on the seat.</summary>
        private static GameObject StoolPrefab(Material darkWood) =>
            PlaygroundBuilder.FurniturePrefab("Stool", FurnitureKind.STOOL, new Vector3(StoolSide, StoolHeight, StoolSide), new Vector3(0f, StoolHeight, 0f), new Vector2(StoolSide, StoolSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, StoolHeight - (StoolSeat / 2f), 0f), new Vector3(StoolSide, StoolSeat, StoolSide), darkWood);
                var leg = (StoolSide / 2f) - (StoolLeg / 2f);
                PlaygroundBuilder.Legs(root, leg, leg, new Vector3(StoolLeg, StoolHeight - StoolSeat, StoolLeg), darkWood);
            });

        /// <summary>A playground material from <c>Assets/Art/Placeholder</c>, loaded as it is; the house never rewrites it.</summary>
        private static Material Placeholder(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            return material;
        }
    }
}
