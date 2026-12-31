using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the house's dressing under the root <c>Decor</c> (docs/specs/23-house-graybox.md rule 3.14): the carpet, the painting
    /// over the mantel, the entry mirror and the Great Room's pictures, then the hanging and floor-standing pieces of
    /// <see cref="HouseHanging"/>. Every piece here is built of collider-less primitives that cast shadows.
    /// </summary>
    internal static class HouseDecor
    {
        private const string RootName = "Decor";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";

        // Rule 3.2: the rooms' interior bounds.
        private const float GreatHalfX = 13.4112f;
        private const float GreatHalfZ = 9.144f;
        private const float EntryHalfX = 1.9812f;

        // Rule 3.14.2: the carpet, 20 by 16 ft.
        private const float CarpetCenterZ = 0.5f;
        private const float CarpetWidth = 6.096f;
        private const float CarpetLength = 4.8768f;
        private const float CarpetThickness = 0.015f;

        // Rule 3.14.3: the painting on the chimney's face (rule 3.4.5.3), 4.5 by 3.5 ft.
        private const float ChimneyFace = 8.7376f;
        private const float PaintingHeightCenter = 4.2672f;
        private const float PaintingWidth = 1.3716f;
        private const float PaintingHeight = 1.0668f;
        private const float PaintingDepth = 0.05f;
        private const float PaintingBorder = 0.06f;

        // Rule 3.14.4: the entry mirror, 2 by 5.5 ft, opposite the bench.
        private const float MirrorZ = -10.8204f;
        private const float MirrorBottom = 0.15f;
        private const float MirrorWidth = 0.6096f;
        private const float MirrorHeight = 1.6764f;
        private const float MirrorDepth = 0.04f;
        private const float MirrorBorder = 0.05f;

        // Rule 3.14.9: every picture.
        private const float PictureHeightCenter = 1.6f;
        private const float PictureDepth = 0.03f;
        private const float PictureBorder = 0.05f;

        /// <summary>The face sits this far behind the border's front, so the frame stands proud of the canvas or glass.</summary>
        private const float FaceRecess = 0.01f;

        /// <summary>
        /// Rule 3.14.9: each picture's wall, its center along that wall (z on the west and east walls, x on the south wall), its width
        /// and its height. Each clears the door casings of rule 3.11 (doors at z -0.8 and 5.5 west, -2.6 and 6.1 east), the wall ends
        /// and the entry opening by at least 0.3 m, and the south-west pictures stay east of the pantry and the bin.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, string Wall, float Along, float Width, float Height)[] Pictures =
        {
            ("PictureWest1", "West", -5.0f, 1.5f, 1.0f),
            ("PictureWest2", "West", 2.35f, 1.2f, 0.9f),
            ("PictureWest3", "West", 7.6f, 0.8f, 1.0f),
            ("PictureEast1", "East", -6.1f, 1.5f, 1.0f),
            ("PictureEast2", "East", 1.75f, 1.2f, 0.9f),
            ("PictureEast3", "East", 7.9f, 0.6f, 0.8f),
            ("PictureSouth1", "South", -6.0f, 1.5f, 1.0f),
            ("PictureSouth2", "South", -3.3f, 0.8f, 1.0f),
            ("PictureSouth3", "South", 3.3f, 0.8f, 1.0f),
            ("PictureSouth4", "South", 6.0f, 1.5f, 1.0f),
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

            var carpet = EnsureMaterial("Carpet", 0x7A5C4A, null);
            var canvas = EnsureMaterial("Canvas", 0x6E8B74, null);
            var mirror = EnsureMaterial("Mirror", 0xC9D3D8, MakeReflective);

            BuildCarpet(decor, carpet);
            Framed(
                decor, "FireplacePainting", DecorKind.PAINTING, HouseBuilder.GreatRoom,
                new Vector3(0f, PaintingHeightCenter, ChimneyFace), Vector3.back,
                PaintingWidth, PaintingHeight, PaintingDepth, PaintingBorder, canvas, frame);
            Framed(
                decor, "EntryMirror", DecorKind.MIRROR, HouseBuilder.EntryRoom,
                new Vector3(EntryHalfX, MirrorBottom + (MirrorHeight / 2f), MirrorZ), Vector3.left,
                MirrorWidth, MirrorHeight, MirrorDepth, MirrorBorder, mirror, frame);
            foreach (var picture in Pictures)
            {
                var (wallPoint, inward) = WallPoint(picture.Wall, picture.Along);
                Framed(
                    decor, picture.Name, DecorKind.PICTURE, HouseBuilder.GreatRoom, wallPoint, inward,
                    picture.Width, picture.Height, PictureDepth, PictureBorder, canvas, frame);
            }

            HouseHanging.Build(decor);
        }

        /// <summary>The point on a Great Room wall's face at picture height, and the wall's normal into the room.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(string wall, float along) => wall switch
        {
            "West" => (new Vector3(-GreatHalfX, PictureHeightCenter, along), Vector3.right),
            "East" => (new Vector3(GreatHalfX, PictureHeightCenter, along), Vector3.left),
            "South" => (new Vector3(along, PictureHeightCenter, -GreatHalfZ), Vector3.forward),
            _ => throw new System.ArgumentException($"No picture wall named {wall}.", nameof(wall)),
        };

        /// <summary>Rule 3.14.2: the carpet, one thin slab whose bottom lies on the floor.</summary>
        private static void BuildCarpet(Transform decor, Material material)
        {
            var piece = Piece(decor, "Carpet", DecorKind.CARPET, HouseBuilder.GreatRoom, new Vector3(0f, 0f, CarpetCenterZ), Quaternion.identity);
            Shadowed(PlaygroundBuilder.Part(
                PrimitiveType.Cube, "Rug", piece, new Vector3(0f, CarpetThickness / 2f, 0f),
                new Vector3(CarpetWidth, CarpetThickness, CarpetLength), material));
        }

        /// <summary>
        /// A framed rectangle hung flat on a wall: the piece's origin is the center of its back on the wall face and its local +z
        /// points into the room. Four border bars of the full depth surround a face recessed <see cref="FaceRecess"/> behind them.
        /// </summary>
        private static void Framed(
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
        /// created in <paramref name="rgb"/> and then given <paramref name="onCreate"/>'s settings.
        /// </summary>
        private static Material EnsureMaterial(string name, int rgb, System.Action<Material>? onCreate)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            if (onCreate != null)
            {
                onCreate(material);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// <summary>Rule 3.14.4: the mirror's face is smooth and fully metallic.</summary>
        private static void MakeReflective(Material material)
        {
            material.SetFloat("_Smoothness", 0.95f);
            material.SetFloat("_Metallic", 1f);
        }
    }
}
