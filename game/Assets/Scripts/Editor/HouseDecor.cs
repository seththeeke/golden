using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the house's dressing under the root <c>Decor</c> (docs/specs/23-house-graybox.md rule 3.14): the carpet and the dining
    /// rug, the painting over the mantel and the Great Room's pictures, then the entry mirror of <see cref="HouseMirror"/> and the
    /// hanging and floor-standing pieces of <see cref="HouseHanging"/>. Every piece here is built of collider-less primitives that
    /// cast shadows.
    /// </summary>
    internal static class HouseDecor
    {
        private const string RootName = "Decor";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";

        // Rule 3.2: the Great Room's interior bounds.
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;

        // Rule 3.14.2: the rugs' common thickness.
        private const float RugThickness = 0.015f;

        // Rule 3.14.3: the painting on the chimney's face (rule 3.4.6.3), 6 by 4.5 ft.
        private const float ChimneyFace = 5.08f;
        private const float PaintingHeightCenter = 4.2672f;
        private const float PaintingWidth = 1.8288f;
        private const float PaintingHeight = 1.3716f;
        private const float PaintingDepth = 0.05f;
        private const float PaintingBorder = 0.06f;

        // Rule 3.14.9: every picture.
        internal const float PictureHeightCenter = 1.9f;
        internal const float PictureDepth = 0.04f;
        internal const float PictureBorder = 0.08f;

        /// <summary>The face sits this far behind the border's front, so the frame stands proud of the canvas.</summary>
        private const float FaceRecess = 0.01f;

        /// <summary>
        /// Rule 3.14.2: each rug's name, center on the floor, size along x and size along z: the 24 ft square carpet under the
        /// living room and the 12 by 17 ft rug under the dining set. Each rug's material shares its name and is created in its
        /// color only when the asset is missing.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, int Rgb, Vector3 Center, float Width, float Length)[] Rugs =
        {
            ("Carpet", 0x7A5C4A, new Vector3(0f, 0f, -1.2f), 7.3152f, 7.3152f),
            ("DiningRug", 0x4E5B6E, new Vector3(-7.0f, 0f, -0.6f), 3.6576f, 5.1816f),
        };

        /// <summary>
        /// Rule 3.14.9: each picture's wall, its center along that wall (z on the west and east walls, x on the south wall), its width
        /// and its height. Each clears the door casings of rule 3.11 (doors at z -5.5 and 2.57 west, -3.91 and 3.05 east), the wall
        /// ends, the entry opening and the south wall's windows (rule 3.16) by at least 0.3 m. The west wall's two hang between its
        /// doors with equal gaps; the south wall's one hangs on the west half, below the high window and east of the pantry and the bin.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, string Wall, float Along, float Width, float Height)[] Pictures =
        {
            ("PictureWest1", "West", -2.93f, 3.0f, 1.8f),
            ("PictureWest2", "West", 0.3f, 2.4f, 1.5f),
            ("PictureEast1", "East", -6.8f, 3.0f, 1.8f),
            ("PictureEast2", "East", -1.6f, 2.0f, 1.4f),
            ("PictureEast3", "East", 1.0f, 2.0f, 1.4f),
            ("PictureSouth1", "South", -4.8f, 3.0f, 1.5f),
        };

        /// <summary>Replaces the scene's root <c>Decor</c> with every piece of rule 3.14.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var decor = root.transform;

            var frame = AssetDatabase.LoadAssetAtPath<Material>(FramePath);
            if (frame == null)
            {
                throw new System.InvalidOperationException($"{FramePath} is missing; rebuild the playground first.");
            }

            var canvas = EnsureMaterial("Canvas", 0x6E8B74);
            foreach (var rug in Rugs)
            {
                BuildRug(decor, rug.Name, rug.Center, rug.Width, rug.Length, EnsureMaterial(rug.Name, rug.Rgb));
            }

            Framed(
                decor, "FireplacePainting", DecorKind.PAINTING, HouseBuilder.GreatRoom,
                new Vector3(0f, PaintingHeightCenter, ChimneyFace), Vector3.back,
                PaintingWidth, PaintingHeight, PaintingDepth, PaintingBorder, canvas, frame);
            foreach (var picture in Pictures)
            {
                var (wallPoint, inward) = WallPoint(picture.Wall, picture.Along);
                Framed(
                    decor, picture.Name, DecorKind.PICTURE, HouseBuilder.GreatRoom, wallPoint, inward,
                    picture.Width, picture.Height, PictureDepth, PictureBorder, canvas, frame);
            }

            HouseMirror.Build(decor);
            HouseHanging.Build(decor);
        }

        /// <summary>The point on a Great Room wall's face at picture height, and the wall's normal into the room.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(string wall, float along) => wall switch
        {
            "West" => (new Vector3(-GreatHalfX, PictureHeightCenter, along), Vector3.right),
            "East" => (new Vector3(GreatHalfX, PictureHeightCenter, along), Vector3.left),
            "South" => (new Vector3(along, PictureHeightCenter, GreatSouthZ), Vector3.forward),
            _ => throw new System.ArgumentException($"No picture wall named {wall}.", nameof(wall)),
        };

        /// <summary>Rule 3.14.2: a rug, one thin slab whose bottom lies on the floor.</summary>
        private static void BuildRug(Transform decor, string name, Vector3 center, float width, float length, Material material)
        {
            var piece = Piece(decor, name, DecorKind.CARPET, HouseBuilder.GreatRoom, center, Quaternion.identity);
            Shadowed(PlaygroundBuilder.Part(
                PrimitiveType.Cube, "Rug", piece, new Vector3(0f, RugThickness / 2f, 0f),
                new Vector3(width, RugThickness, length), material));
        }

        /// <summary>
        /// A framed rectangle hung flat on a wall: the piece's origin is the center of its back on the wall face and its local +z
        /// points into the room. Four border bars of the full depth surround a face recessed <see cref="FaceRecess"/> behind them.
        /// </summary>
        internal static void Framed(
            Transform decor, string name, DecorKind kind, string roomId, Vector3 wallPoint, Vector3 inward,
            float width, float height, float depth, float border, Material face, Material frame)
        {
            var piece = Piece(decor, name, kind, roomId, wallPoint, Quaternion.LookRotation(inward, Vector3.up));
            var faceDepth = depth - FaceRecess;
            Shadowed(PlaygroundBuilder.Part(
                PrimitiveType.Cube, "Face", piece, new Vector3(0f, 0f, faceDepth / 2f),
                new Vector3(width - (2f * border), height - (2f * border), faceDepth), face));

            var horizontal = new Vector3(width, border, depth);
            var vertical = new Vector3(border, height - (2f * border), depth);
            var midX = (width - border) / 2f;
            var midY = (height - border) / 2f;
            Shadowed(PlaygroundBuilder.Part(PrimitiveType.Cube, "FrameTop", piece, new Vector3(0f, midY, depth / 2f), horizontal, frame));
            Shadowed(PlaygroundBuilder.Part(PrimitiveType.Cube, "FrameBottom", piece, new Vector3(0f, -midY, depth / 2f), horizontal, frame));
            Shadowed(PlaygroundBuilder.Part(PrimitiveType.Cube, "FrameLeft", piece, new Vector3(-midX, 0f, depth / 2f), vertical, frame));
            Shadowed(PlaygroundBuilder.Part(PrimitiveType.Cube, "FrameRight", piece, new Vector3(midX, 0f, depth / 2f), vertical, frame));
        }

        /// <summary>A collider-less piece root under <c>Decor</c> holding <see cref="DecorAuthoring"/> of its kind and room.</summary>
        private static Transform Piece(Transform decor, string name, DecorKind kind, string roomId, Vector3 position, Quaternion rotation)
        {
            var piece = new GameObject(name) { layer = decor.gameObject.layer };
            piece.transform.SetParent(decor, false);
            piece.transform.SetLocalPositionAndRotation(position, rotation);
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)kind;
            authoring.FindProperty("roomId").stringValue = roomId;
            authoring.ApplyModifiedPropertiesWithoutUndo();
            return piece.transform;
        }

        /// <summary>Rule 3.14.1: every part casts shadows.</summary>
        private static void Shadowed(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.On;

        /// <summary>
        /// The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>. An existing asset is loaded as it is; a missing one is
        /// created in <paramref name="rgb"/>.
        /// </summary>
        private static Material EnsureMaterial(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }
    }
}
