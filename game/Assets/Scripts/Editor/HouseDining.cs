using System.Linq;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>Writes the dining set's prefabs and places the table and its eight chairs under the root <c>Furniture</c> (docs/specs/23-house-graybox.md rule 3.15).</summary>
    /// <remarks>Runs after <see cref="HouseLiving.Build"/>; <see cref="HouseFurniture.Build"/> creates the root.</remarks>
    internal static class HouseDining
    {
        // Rule 3.15.1's sizes.
        private const float TableWidth = 1.1f;
        private const float TableHeight = 0.76f;
        private const float TableLength = 2.7f;
        private const float ChairSide = 0.45f;
        private const float ChairHeight = 0.95f;
        private const float SeatHeight = 0.46f;

        // Board and leg sizes.
        private const float TableTop = 0.05f;
        private const float TableLeg = 0.06f;
        private const float ChairSeat = 0.04f;
        private const float ChairLeg = 0.04f;
        private const float ChairBack = 0.04f;

        /// <summary>The chair's front faces local -z and its back stands at local +z (docs/specs/14-furniture.md), so yaw 180 faces it north.</summary>
        private const float FacingNorth = 180f;

        /// <summary>Yaw that faces a prefab's local -z front south.</summary>
        private const float FacingSouth = 0f;

        /// <summary>Yaw that faces a prefab's local -z front east.</summary>
        private const float FacingEast = -90f;

        /// <summary>Yaw that faces a prefab's local -z front west.</summary>
        private const float FacingWest = 90f;

        /// <summary>Adds rule 3.15's pieces to the scene's root <c>Furniture</c>, rewriting their prefabs first.</summary>
        internal static void Build(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == HouseFurniture.RootName);
            if (root == null)
            {
                throw new System.InvalidOperationException($"The house has no root {HouseFurniture.RootName}; run HouseFurniture.Build first.");
            }

            var table = TablePrefab(Placeholder("Wood"));
            var chair = ChairPrefab(Placeholder("DarkWood"));
            var parent = root.transform;

            // Rule 3.15.2: the table's length runs north to south, along its local z.
            Place(table, "DiningTable", parent, scene, new Vector3(-7.0f, 0f, -0.6f), 0f);

            // Rule 3.15.3: three chairs on each long side, south first, and one at each head, every one facing the table.
            var sideZ = new[] { -1.5f, -0.6f, 0.3f };
            for (var i = 0; i < sideZ.Length; i++)
            {
                Place(chair, $"DiningChairWest{i + 1}", parent, scene, new Vector3(-7.9f, 0f, sideZ[i]), FacingEast);
                Place(chair, $"DiningChairEast{i + 1}", parent, scene, new Vector3(-6.1f, 0f, sideZ[i]), FacingWest);
            }

            Place(chair, "DiningChairNorth", parent, scene, new Vector3(-7.0f, 0f, 1.1f), FacingSouth);
            Place(chair, "DiningChairSouth", parent, scene, new Vector3(-7.0f, 0f, -2.3f), FacingNorth);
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

        /// <summary>Dining table: a top on four legs; local z runs along its length. The hair lies on the top.</summary>
        private static GameObject TablePrefab(Material wood) =>
            PlaygroundBuilder.FurniturePrefab("DiningTable", FurnitureKind.DINING_TABLE, new Vector3(TableWidth, TableHeight, TableLength), new Vector3(0f, TableHeight, 0f), new Vector2(TableWidth, TableLength), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, TableHeight - (TableTop / 2f), 0f), new Vector3(TableWidth, TableTop, TableLength), wood);
                PlaygroundBuilder.Legs(root, (TableWidth / 2f) - (TableLeg / 2f), (TableLength / 2f) - (TableLeg / 2f), new Vector3(TableLeg, TableHeight - TableTop, TableLeg), wood);
            });

        /// <summary>Dining chair: a seat on four legs with a back at local +z, so its front faces local -z; the hair lies on the seat in front of the back.</summary>
        private static GameObject ChairPrefab(Material darkWood)
        {
            var backHeight = ChairHeight - SeatHeight;
            var backZ = (ChairSide / 2f) - (ChairBack / 2f);
            return PlaygroundBuilder.FurniturePrefab("DiningChair", FurnitureKind.DINING_CHAIR, new Vector3(ChairSide, ChairHeight, ChairSide), new Vector3(0f, SeatHeight, -ChairBack / 2f), new Vector2(ChairSide, ChairSide - ChairBack), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, SeatHeight - (ChairSeat / 2f), 0f), new Vector3(ChairSide, ChairSeat, ChairSide), darkWood);
                var leg = (ChairSide / 2f) - (ChairLeg / 2f);
                PlaygroundBuilder.Legs(root, leg, leg, new Vector3(ChairLeg, SeatHeight - ChairSeat, ChairLeg), darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Back", root, new Vector3(0f, SeatHeight + (backHeight / 2f), backZ), new Vector3(ChairSide, backHeight, ChairBack), darkWood);
            });
        }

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
