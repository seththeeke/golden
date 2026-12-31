using System.Collections.Generic;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the entry's arch-topped mirror, <c>EntryMirror</c>, under the root <c>Decor</c> (docs/specs/23-house-graybox.md rule 3.14.4).
    /// The face is one generated mesh saved to <c>Assets/Art/Generated/House/MirrorArch.asset</c>, 0.04 m from the entry's east wall and
    /// facing west, inside a <c>Frame.mat</c> border that follows the sides, the bottom and the arch. No part holds a collider.
    /// </summary>
    internal static class HouseMirror
    {
        private const string PieceName = "EntryMirror";
        private const string MeshName = "MirrorArch";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";
        private const string MirrorPath = PlaygroundBuilder.ArtFolder + "/Mirror.mat";

        // Rule 3.2: the entry's east wall face.
        private const float EntryHalfX = 1.9812f;

        // Rule 3.14.4: 8 ft wide, its bottom 0.15 m up, straight sides to 12 ft and a half-round top reaching 16 ft.
        private const float MirrorZ = -10.8204f;
        private const float Bottom = 0.15f;
        private const float SpringLine = 3.6576f;
        private const float Radius = 1.2192f;
        private const float FaceOffset = 0.04f;
        private const float Border = 0.08f;

        /// <summary>The border stands this far proud of the face, so it covers the face's edge.</summary>
        private const float FrameProud = 0.01f;

        /// <summary>Straight segments around the half-round top; even, so a segment boundary lies at the arch's crown.</summary>
        private const int ArchSegments = 24;

        /// <summary>
        /// Builds <c>EntryMirror</c> under <paramref name="decor"/>. The piece's origin lies on the wall face at floor level under the
        /// mirror's center, its local +z points west into the entry and its local y is the height above the floor.
        /// </summary>
        internal static void Build(Transform decor)
        {
            var frame = Load(FramePath);
            var mirror = Load(MirrorPath);

            var piece = new GameObject(PieceName) { layer = decor.gameObject.layer };
            piece.transform.SetParent(decor, false);
            piece.transform.SetLocalPositionAndRotation(new Vector3(EntryHalfX, 0f, MirrorZ), Quaternion.LookRotation(Vector3.left, Vector3.up));
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)DecorKind.MIRROR;
            authoring.FindProperty("roomId").stringValue = HouseBuilder.EntryRoom;
            authoring.ApplyModifiedPropertiesWithoutUndo();

            var face = new GameObject("Face") { layer = piece.layer };
            face.transform.SetParent(piece.transform, false);
            face.AddComponent<MeshFilter>().sharedMesh = SaveMesh(ArchMesh());
            var renderer = face.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mirror;
            renderer.shadowCastingMode = ShadowCastingMode.On;

            BuildFrame(piece.transform, frame);
        }

        /// <summary>
        /// The face: a rectangle from <see cref="Bottom"/> to <see cref="SpringLine"/> under a half-disc of <see cref="Radius"/>, flat at
        /// local z <see cref="FaceOffset"/>, every triangle's front and normal facing local +z (west once the piece is placed).
        /// </summary>
        private static Mesh ArchMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int Vertex(float x, float y)
            {
                vertices.Add(new Vector3(x, y, FaceOffset));
                return vertices.Count - 1;
            }

            void Triangle(int a, int b, int c)
            {
                var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                triangles.AddRange(cross.z >= 0f ? new[] { a, b, c } : new[] { a, c, b });
            }

            var bottomLeft = Vertex(-Radius, Bottom);
            var bottomRight = Vertex(Radius, Bottom);
            var center = Vertex(0f, SpringLine);
            var arch = new int[ArchSegments + 1];
            for (var i = 0; i <= ArchSegments; i++)
            {
                var angle = Mathf.PI * i / ArchSegments;
                arch[i] = Vertex(Radius * Mathf.Cos(angle), SpringLine + (Radius * Mathf.Sin(angle)));
            }

            var topRight = arch[0];
            var topLeft = arch[ArchSegments];
            Triangle(bottomLeft, bottomRight, topRight);
            Triangle(bottomLeft, topRight, topLeft);
            for (var i = 0; i < ArchSegments; i++)
            {
                Triangle(center, arch[i], arch[i + 1]);
            }

            var height = SpringLine + Radius - Bottom;
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            foreach (var vertex in vertices)
            {
                normals.Add(Vector3.forward);
                uvs.Add(new Vector2((vertex.x / (2f * Radius)) + 0.5f, (vertex.y - Bottom) / height));
            }

            var mesh = new Mesh { name = MeshName };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>
        /// The border: a bottom bar, two side bars up to the spring line and one bar per arch segment whose outer corners lie on the arch,
        /// all from the wall to <see cref="FrameProud"/> in front of the face.
        /// </summary>
        private static void BuildFrame(Transform piece, Material frame)
        {
            var depth = FaceOffset + FrameProud;
            var sideBottom = Bottom + Border;
            var sideHeight = SpringLine - sideBottom;
            Part(piece, "FrameBottom", new Vector3(0f, Bottom + (Border / 2f), depth / 2f), Quaternion.identity, new Vector3(2f * Radius, Border, depth), frame);
            var sideX = Radius - (Border / 2f);
            var sideY = sideBottom + (sideHeight / 2f);
            var side = new Vector3(Border, sideHeight, depth);
            Part(piece, "FrameLeft", new Vector3(-sideX, sideY, depth / 2f), Quaternion.identity, side, frame);
            Part(piece, "FrameRight", new Vector3(sideX, sideY, depth / 2f), Quaternion.identity, side, frame);

            var half = Mathf.PI / (2f * ArchSegments);
            var length = 2f * Radius * Mathf.Sin(half);
            var distance = (Radius * Mathf.Cos(half)) - (Border / 2f);
            for (var i = 0; i < ArchSegments; i++)
            {
                var angle = (Mathf.PI * (i + 0.5f)) / ArchSegments;
                var position = new Vector3(distance * Mathf.Cos(angle), SpringLine + (distance * Mathf.Sin(angle)), depth / 2f);
                var rotation = Quaternion.Euler(0f, 0f, (angle * Mathf.Rad2Deg) - 90f);
                Part(piece, $"FrameArch{i + 1}", position, rotation, new Vector3(length, Border, depth), frame);
            }
        }

        /// <summary>A collider-less cube part that casts shadows.</summary>
        private static void Part(Transform piece, string name, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var renderer = PlaygroundBuilder.Part(PrimitiveType.Cube, name, piece, position, scale, material);
            renderer.transform.localRotation = rotation;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>Writes the face to <c>MirrorArch.asset</c>, replacing an existing asset's contents in place so references keep its GUID.</summary>
        private static Mesh SaveMesh(Mesh mesh)
        {
            EnsureFolder(HouseBuilder.GeneratedFolder);
            var path = $"{HouseBuilder.GeneratedFolder}/{MeshName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            existing.name = MeshName;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>Creates <paramref name="folder"/> and its parents in the asset database.</summary>
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            var parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        /// <summary>The existing material at <paramref name="path"/>.</summary>
        private static Material Load(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the house's dressing first.");
            }

            return material;
        }
    }
}
