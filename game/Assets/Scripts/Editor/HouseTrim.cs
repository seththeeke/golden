using System.Collections.Generic;
using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the house's baseboards and crown molding under the root <c>Trim</c> (docs/specs/23-house-graybox.md rules 3.9 and 3.11.3).
    /// Every run is straight, lies on the room side of its wall, casts shadows and has no collider.
    /// </summary>
    internal static class HouseTrim
    {
        private const string RootName = "Trim";
        private const string CrownName = "Crown";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";

        // Rule 3.9.2: the baseboard, 5.25 in high and 0.75 in deep.
        private const float BaseboardHeight = 0.1334f;
        private const float BaseboardDepth = 0.019f;

        // Rule 3.9.3: the crown's legs down the wall and along the ceiling.
        private const float CrownLeg = 0.1f;

        // Rule 3.2: the rooms' interior bounds and their shared ceiling height.
        private const float Ceiling = 6.096f;
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;
        private const float GreatNorthZ = 5.4864f;
        private const float EntryHalfX = 1.9812f;
        private const float EntryNorthZ = -9.144f;
        private const float EntrySouthZ = -12.4968f;

        // Rule 3.3.1: the front doorway's half width.
        private const float FrontHalfWidth = 1.2192f;

        /// <summary>One straight stretch of wall face that carries trim, from <c>From</c> to <c>To</c> at floor level.</summary>
        private readonly struct Span
        {
            public Span(string room, string roomId, string wall, float x0, float z0, float x1, float z1, Vector3 inward, params TrimKind[] kinds)
            {
                Room = room;
                RoomId = roomId;
                Wall = wall;
                From = new Vector3(x0, 0f, z0);
                To = new Vector3(x1, 0f, z1);
                Inward = inward;
                Kinds = kinds;
            }

            public string Room { get; }
            public string RoomId { get; }
            public string Wall { get; }
            public Vector3 From { get; }
            public Vector3 To { get; }

            /// <summary>The wall's normal into the room.</summary>
            public Vector3 Inward { get; }

            public TrimKind[] Kinds { get; }
        }

        // Rule 3.4.5: the fireplace base's and the chimney's half widths on the north wall.
        private const float FireplaceBaseHalfWidth = 2.3774f;
        private const float ChimneyHalfWidth = 1.1887f;

        /// <summary>
        /// Rules 3.9.4 and 3.11.3: the runs of every wall; a later room adds rows here. Baseboards stop at each door's casing, at the
        /// fireplace base and at the openings; crowns run over the doors and stop at the chimney and the opening between the rooms.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Span[] Spans = new[]
        {
            new Span("GreatRoom", HouseBuilder.GreatRoom, "West", -GreatHalfX, GreatSouthZ, -GreatHalfX, GreatNorthZ, Vector3.right, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "East", GreatHalfX, GreatSouthZ, GreatHalfX, GreatNorthZ, Vector3.left, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North1", -GreatHalfX, GreatNorthZ, -FireplaceBaseHalfWidth, GreatNorthZ, Vector3.back, TrimKind.BASEBOARD),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North2", FireplaceBaseHalfWidth, GreatNorthZ, GreatHalfX, GreatNorthZ, Vector3.back, TrimKind.BASEBOARD),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North1", -GreatHalfX, GreatNorthZ, -ChimneyHalfWidth, GreatNorthZ, Vector3.back, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North2", ChimneyHalfWidth, GreatNorthZ, GreatHalfX, GreatNorthZ, Vector3.back, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "South1", -GreatHalfX, GreatSouthZ, -EntryHalfX, GreatSouthZ, Vector3.forward, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "South2", EntryHalfX, GreatSouthZ, GreatHalfX, GreatSouthZ, Vector3.forward, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "West", -EntryHalfX, EntrySouthZ, -EntryHalfX, EntryNorthZ, Vector3.right, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "East", EntryHalfX, EntrySouthZ, EntryHalfX, EntryNorthZ, Vector3.left, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "Front1", -EntryHalfX, EntrySouthZ, -FrontHalfWidth, EntrySouthZ, Vector3.forward, TrimKind.BASEBOARD),
            new Span("Entry", HouseBuilder.EntryRoom, "Front2", FrontHalfWidth, EntrySouthZ, EntryHalfX, EntrySouthZ, Vector3.forward, TrimKind.BASEBOARD),
            new Span("Entry", HouseBuilder.EntryRoom, "Front", -EntryHalfX, EntrySouthZ, EntryHalfX, EntrySouthZ, Vector3.forward, TrimKind.CROWN),
        }
            .Concat(SideBaseboards("West", -1f, Vector3.right))
            .Concat(SideBaseboards("East", 1f, Vector3.left))
            .ToArray();

        /// <summary>
        /// The Great Room's baseboards along one side wall (-1 west, +1 east), numbered south to north, broken at each door's casing
        /// edges (rule 3.11.3).
        /// </summary>
        private static IEnumerable<Span> SideBaseboards(string wall, float side, Vector3 inward)
        {
            var x = side * GreatHalfX;
            var from = GreatSouthZ;
            var index = 1;
            foreach (var z in HouseSideWalls.Doors.Where(d => d.Side * side > 0f).Select(d => d.Z).OrderBy(doorZ => doorZ))
            {
                yield return new Span("GreatRoom", HouseBuilder.GreatRoom, $"{wall}{index++}", x, from, x, z - HouseSideWalls.CasingHalfWidth, inward, TrimKind.BASEBOARD);
                from = z + HouseSideWalls.CasingHalfWidth;
            }

            yield return new Span("GreatRoom", HouseBuilder.GreatRoom, $"{wall}{index}", x, from, x, GreatNorthZ, inward, TrimKind.BASEBOARD);
        }

        /// <summary>Replaces the scene's root <c>Trim</c> with every run of <see cref="Spans"/>.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var frame = AssetDatabase.LoadAssetAtPath<Material>(FramePath);
            if (frame == null)
            {
                throw new System.InvalidOperationException($"{FramePath} is missing; rebuild the playground first.");
            }

            var crown = SaveCrown(CrownMesh());
            foreach (var span in Spans)
            {
                foreach (var kind in span.Kinds)
                {
                    var name = $"{span.Room}{(kind == TrimKind.BASEBOARD ? "Baseboard" : CrownName)}{span.Wall}";
                    var run = kind == TrimKind.BASEBOARD
                        ? Baseboard(root.transform, name, span, frame)
                        : Crown(root.transform, name, span, crown, frame);
                    run.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                    var authoring = new SerializedObject(run.AddComponent<TrimAuthoring>());
                    authoring.FindProperty("kind").enumValueIndex = (int)kind;
                    authoring.FindProperty("roomId").stringValue = span.RoomId;
                    authoring.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>A collider-less box against the wall, its bottom on the floor.</summary>
        private static GameObject Baseboard(Transform root, string name, Span span, Material frame)
        {
            var length = Vector3.Distance(span.From, span.To);
            var center = ((span.From + span.To) / 2f) + (span.Inward * (BaseboardDepth / 2f)) + (Vector3.up * (BaseboardHeight / 2f));
            var renderer = PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, new Vector3(length, BaseboardHeight, BaseboardDepth), frame);
            renderer.transform.localRotation = Quaternion.LookRotation(span.Inward, Vector3.up);
            return renderer.gameObject;
        }

        /// <summary>The crown mesh against the wall and the ceiling, scaled along local x to the run's length.</summary>
        private static GameObject Crown(Transform root, string name, Span span, Mesh mesh, Material frame)
        {
            var run = new GameObject(name) { layer = root.gameObject.layer };
            run.transform.SetParent(root, false);
            run.transform.localPosition = ((span.From + span.To) / 2f) + (Vector3.up * Ceiling);
            run.transform.localRotation = Quaternion.LookRotation(span.Inward, Vector3.up);
            run.transform.localScale = new Vector3(Vector3.Distance(span.From, span.To), 1f, 1f);
            run.AddComponent<MeshFilter>().sharedMesh = mesh;
            run.AddComponent<MeshRenderer>().sharedMaterial = frame;
            return run;
        }

        /// <summary>
        /// The crown wedge, 1 m long along local x and centered on its origin. Local z = 0 is the wall face and local y = 0 the ceiling;
        /// the cross-section's legs run 0.1 m down the wall (-y) and 0.1 m along the ceiling (+z), and the hypotenuse faces the room.
        /// </summary>
        private static Mesh CrownMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var corner = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f) };
            var wallEdge = new[] { new Vector3(-0.5f, -CrownLeg, 0f), new Vector3(0.5f, -CrownLeg, 0f) };
            var ceilingEdge = new[] { new Vector3(-0.5f, 0f, CrownLeg), new Vector3(0.5f, 0f, CrownLeg) };

            Quad(vertices, normals, triangles, corner[0], wallEdge[0], wallEdge[1], corner[1], Vector3.back);
            Quad(vertices, normals, triangles, corner[0], corner[1], ceilingEdge[1], ceilingEdge[0], Vector3.up);
            Quad(vertices, normals, triangles, wallEdge[0], ceilingEdge[0], ceilingEdge[1], wallEdge[1], new Vector3(0f, -1f, 1f).normalized);
            Triangle(vertices, normals, triangles, corner[0], wallEdge[0], ceilingEdge[0], Vector3.left);
            Triangle(vertices, normals, triangles, corner[1], wallEdge[1], ceilingEdge[1], Vector3.right);

            var mesh = new Mesh { name = CrownName };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds the quad a-b-c-d, its corners in order around it, facing <paramref name="normal"/>.</summary>
        private static void Quad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            Triangle(vertices, normals, triangles, a, b, c, normal);
            Triangle(vertices, normals, triangles, a, c, d, normal);
        }

        /// <summary>Adds a flat-shaded triangle wound so its front faces <paramref name="normal"/>.</summary>
        private static void Triangle(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
            {
                (b, c) = (c, b);
            }

            foreach (var vertex in new[] { a, b, c })
            {
                triangles.Add(vertices.Count);
                vertices.Add(vertex);
                normals.Add(normal);
            }
        }

        /// <summary>Writes the crown to <c>Assets/Art/Generated/House/Crown.asset</c>, replacing its contents in place so references keep their GUID.</summary>
        private static Mesh SaveCrown(Mesh mesh)
        {
            EnsureFolder(HouseBuilder.GeneratedFolder);
            var path = $"{HouseBuilder.GeneratedFolder}/{CrownName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            existing.name = CrownName;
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
    }
}
