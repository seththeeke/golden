using System.Linq;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>Writes the entry's furniture prefabs and places them under the root <c>Furniture</c> (docs/specs/23-house-graybox.md rule 3.8).</summary>
    internal static class HouseFurniture
    {
        /// <summary>The root that holds every placed piece.</summary>
        internal const string RootName = "Furniture";

        /// <summary>The entry's west wall, the interior face (rule 3.2).</summary>
        private const float WestWall = -1.9812f;

        /// <summary>The z of the bench's and the coat rack's centers (rules 3.8.3 and 3.8.5).</summary>
        private const float EntryCenterZ = -10.8204f;

        // Rule 3.8.1's sizes.
        private const float BenchLength = 1.2192f;
        private const float BenchHeight = 0.4572f;
        private const float BenchDepth = 0.4064f;
        private const float BenchBoard = 0.05f;
        private const float ShoeLength = 0.28f;
        private const float ShoeHeight = 0.1f;
        private const float ShoeWidth = 0.1f;
        private const float SoleHeight = 0.03f;
        private const float UpperLength = 0.18f;
        private const float UpperHeight = 0.07f;
        private const float UpperWidth = 0.09f;
        private const float RackLength = 0.9144f;
        private const float RackHeight = 0.14f;
        private const float RackDepth = 0.12f;
        private const float RackBoard = 0.025f;
        private const float HookSide = 0.03f;
        private const float HookLength = 0.1f;
        private const float HookAngle = 20f;
        private const int HookCount = 4;

        /// <summary>Local +z of each prefab maps to world +x (east, away from the west wall) at this yaw (rule 3.8.2).</summary>
        private const float FacingEast = 90f;

        /// <summary>Replaces the scene's root <c>Furniture</c> with rule 3.8's pieces, rewriting their prefabs first.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var wood = Placeholder("Wood");
            var darkWood = Placeholder("DarkWood");
            var fabric = Placeholder("Fabric");
            var bench = BenchPrefab(wood);
            var shoe = ShoePrefab(fabric);
            var coatRack = CoatRackPrefab(darkWood);

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            Place(bench, "EntryBench", root.transform, scene, new Vector3(WestWall + (BenchDepth / 2f), 0f, EntryCenterZ), FacingEast);

            // The shoe's toes point along its local +x (rule 3.8.1 gives its length as x), so yaw 0 points them east (rule 3.8.4).
            var shoeZ = new[] { -11.22f, -11.08f, -10.56f, -10.42f };
            for (var i = 0; i < shoeZ.Length; i++)
            {
                Place(shoe, $"EntryShoe{i + 1}", root.transform, scene, new Vector3(-1.75f, 0f, shoeZ[i]), 0f);
            }

            Place(coatRack, "EntryCoatRack", root.transform, scene, new Vector3(WestWall, 1.6764f, EntryCenterZ), FacingEast);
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

        /// <summary>Bench: a seat on two solid end panels; the hair lies on the seat. Local x runs along its length, +z away from the wall.</summary>
        private static GameObject BenchPrefab(Material wood) =>
            PlaygroundBuilder.FurniturePrefab("Bench", FurnitureKind.BENCH, new Vector3(BenchLength, BenchHeight, BenchDepth), new Vector3(0f, BenchHeight, 0f), new Vector2(BenchLength, BenchDepth), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, BenchHeight - (BenchBoard / 2f), 0f), new Vector3(BenchLength, BenchBoard, BenchDepth), wood);
                var panelHeight = BenchHeight - BenchBoard;
                var panelX = (BenchLength / 2f) - (BenchBoard / 2f);
                foreach (var (name, x) in new[] { ("EndLeft", -panelX), ("EndRight", panelX) })
                {
                    PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, new Vector3(x, panelHeight / 2f, 0f), new Vector3(BenchBoard, panelHeight, BenchDepth), wood);
                }
            });

        /// <summary>Shoe: a sole and an upper at the heel end (local -x); the toes point along local +x. The hair lies on the upper.</summary>
        private static GameObject ShoePrefab(Material fabric)
        {
            var upperX = (-ShoeLength / 2f) + (UpperLength / 2f);
            return PlaygroundBuilder.FurniturePrefab("Shoe", FurnitureKind.SHOE, new Vector3(ShoeLength, ShoeHeight, ShoeWidth), new Vector3(upperX, ShoeHeight, 0f), new Vector2(UpperLength, UpperWidth), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Sole", root, new Vector3(0f, SoleHeight / 2f, 0f), new Vector3(ShoeLength, SoleHeight, ShoeWidth), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Upper", root, new Vector3(upperX, SoleHeight + (UpperHeight / 2f), 0f), new Vector3(UpperLength, UpperHeight, UpperWidth), fabric);
            });
        }

        /// <summary>Coat rack: a board against the wall and four hooks angled up; its origin is the board's back center (rule 3.8.2).</summary>
        private static GameObject CoatRackPrefab(Material darkWood) =>
            PlaygroundBuilder.FurniturePrefab("CoatRack", FurnitureKind.COAT_RACK, new Vector3(RackLength, RackHeight, RackDepth), new Vector3(0f, RackHeight / 2f, RackDepth / 2f), new Vector2(RackLength, RackDepth), root =>
            {
                // FurniturePrefab centers the collider at (0, height / 2, 0), which suits an origin on the floor. The rack's origin is the
                // board's back center, so the collider is moved to (0, 0, depth / 2): it spans the board's height around the origin and
                // the full depth from the wall out to the hooks' tips, and so covers every part.
                root.GetComponent<BoxCollider>().center = new Vector3(0f, 0f, RackDepth / 2f);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Board", root, new Vector3(0f, 0f, RackBoard / 2f), new Vector3(RackLength, RackHeight, RackBoard), darkWood);

                // A hook leans HookAngle up from local +z. Its center is set so its farthest corner reaches exactly RackDepth; its base
                // then sits just inside the board's front face.
                var tilt = Quaternion.Euler(-HookAngle, 0f, 0f);
                var along = tilt * Vector3.forward;
                var reach = ((HookLength / 2f) * along.z) + ((HookSide / 2f) * along.y);
                var spacing = RackLength / HookCount;
                for (var i = 0; i < HookCount; i++)
                {
                    var x = (-RackLength / 2f) + (spacing * (i + 0.5f));
                    var center = new Vector3(x, (HookLength / 2f) * along.y, RackDepth - reach);
                    var hook = PlaygroundBuilder.Part(PrimitiveType.Cube, $"Hook{i + 1}", root, center, new Vector3(HookSide, HookSide, HookLength), darkWood);
                    hook.transform.localRotation = tilt;
                }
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
