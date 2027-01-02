using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Golden.Presentation.Skins;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The room kits: every graybox piece of a room written out for Blender, and drawn back as the model Blender builds from it (docs/specs/26-house-art.md section 4.12).</summary>
    /// <remarks>Menu Golden/Art/Export Room Kits writes <c>art-source/roomkits/kits/&lt;Kit&gt;.json</c>; <c>art-source/roomkits/build.py</c> turns each piece type into <c>Assets/Art/Models/Rooms/&lt;Kit&gt;/&lt;Type&gt;.fbx</c>; <see cref="HouseSkins"/> draws every piece with its type's model.</remarks>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HouseRoomKits
    {
        public const string ModelsFolder = "Assets/Art/Models/Rooms";
        public const string SkinGroup = "SkinRooms";

        /// <summary>Each kit and the scene paths whose direct children are its pieces.</summary>
        public static readonly (string Kit, string[] Sources)[] Kits =
        {
            ("Doors", new[] { "Doors/*" }),
            ("GreatRoom", new[] { "House/GreatRoom", "House/Entry" }),
            ("Kitchen", new[] { "House/Kitchen", "KitchenFurniture", "Lighting/Kitchen" }),
            ("MasterSuite", new[] { "House/MasterBedroom", "House/MasterBath", "House/MasterCloset", "MasterFurniture", "MasterBathFurniture", "MasterClosetFurniture", "Lighting/MasterBedroom", "Lighting/MasterBath", "Lighting/MasterCloset" }),
            ("KidsWing", new[] { "House/KidBoy", "House/KidGirl", "House/KidsBath", "KidBoyFurniture", "KidGirlFurniture", "KidsBathFurniture", "Lighting/KidBoy", "Lighting/KidGirl", "Lighting/KidsBath" }),
            ("Halls", new[] { "House/HallWest", "House/HallPool", "House/HallEast", "House/HallKids", "House/HallNorth", "HallFurniture", "Lighting/HallWest", "Lighting/HallPool", "Lighting/HallEast", "Lighting/HallKids", "Lighting/HallNorth" }),
            ("GameRoom", new[] { "House/GameRoom", "GameRoomFurniture", "Lighting/GameRoom" }),
            ("Gym", new[] { "House/Gym", "GymFurniture", "Lighting/Gym" }),
            ("Garage", new[] { "House/Garage", "GarageFurniture", "Lighting/Garage" }),
            ("Pool", new[] { "House/Pool", "PoolFurniture", "Lighting/Pool" }),
            ("Garden", new[] { "Garden" }),
        };

        /// <summary>The kits <see cref="HouseSkins"/> draws; a kit joins this list in the leg that models it.</summary>
        public static readonly string[] Drawn = { "Doors", "GreatRoom", "Kitchen", "MasterSuite", "KidsWing", "Halls", "GameRoom", "Gym", "Garage", "Pool", "Garden" };

        /// <summary>The garden's ground, drawn as gravel and lawn by <see cref="HouseSkins"/> rather than by its kit.</summary>
        public const string GardenGround = "Lawn";

        /// <summary>The pool's water stays the graybox's: its simulation drives that renderer.</summary>
        private const string PoolWater = "PoolWater";

        [Serializable]
        public sealed class Part
        {
            public int r;
            public string mesh = "";
            public string mat = "";
            public float[] m = Array.Empty<float>();
        }

        [Serializable]
        public sealed class Blocker
        {
            public float[] c = Array.Empty<float>();
            public float[] s = Array.Empty<float>();
        }

        [Serializable]
        public sealed class PieceType
        {
            public string name = "";
            public List<Part> parts = new List<Part>();
            public List<Blocker> blockers = new List<Blocker>();
        }

        [Serializable]
        public sealed class Piece
        {
            public string path = "";
            public string type = "";
        }

        [Serializable]
        public sealed class Kit
        {
            public string kit = "";
            public List<PieceType> types = new List<PieceType>();
            public List<Piece> pieces = new List<Piece>();
        }

        public static string KitsFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art-source", "roomkits", "kits"));

        public static string ModelPath(string kit, string type) => $"{ModelsFolder}/{kit}/{type}.fbx";

        /// <summary>Menu Golden/Art/Export Room Kits: writes every kit of the open house scene.</summary>
        [MenuItem("Golden/Art/Export Room Kits")]
        public static void ExportAll()
        {
            var scene = EditorSceneManager.OpenScene(HouseBuilder.ScenePath);
            Directory.CreateDirectory(KitsFolder);
            foreach (var (kit, _) in Kits)
            {
                File.WriteAllText(Path.Combine(KitsFolder, kit + ".json"), JsonUtility.ToJson(Collect(scene, kit), true));
            }
        }

        public static Kit Load(string kit)
        {
            var path = Path.Combine(KitsFolder, kit + ".json");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Export the room kit {kit} first (Golden/Art/Export Room Kits)", path);
            }

            return JsonUtility.FromJson<Kit>(File.ReadAllText(path));
        }

        /// <summary>The scene paths whose direct children are <paramref name="kit"/>'s pieces.</summary>
        public static string[] Sources(string kit) => Kits.First(k => k.Kit == kit).Sources;

        /// <summary>True for a room child the surface pass draws instead of a kit.</summary>
        public static bool IsSurface(string name) =>
            name == "Floor" || name == "Ceiling" || name.StartsWith("Wall", StringComparison.Ordinal) || name.StartsWith("FrontWall", StringComparison.Ordinal);

        /// <summary>The graybox renderers of <paramref name="piece"/> that its kit model draws in place of, in a fixed order.</summary>
        public static List<Renderer> PartsOf(GameObject piece, ISet<Renderer> skinned, bool garden) =>
            piece.GetComponentsInChildren<Renderer>(true)
                .Where(r => !skinned.Contains(r) && r is MeshRenderer && r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null)
                .Where(r => garden || r.sharedMaterial == null || r.sharedMaterial.name != PoolWater)
                .ToList();

        /// <summary>The renderers already drawn by a skin outside the room kits.</summary>
        public static HashSet<Renderer> SkinnedOutsideKits(Scene scene)
        {
            var skins = scene.GetRootGameObjects().Where(go => go.name == HouseSkins.RootName).SelectMany(go => go.GetComponentsInChildren<ModelSkin>(true));
            return new HashSet<Renderer>(skins.Where(s => !InKitGroup(s.transform)).SelectMany(s => s.Replaced).Where(r => r != null));
        }

        private static bool InKitGroup(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name == SkinGroup)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every piece of <paramref name="kit"/> with its parts in the piece's own position and rotation, pieces with the same parts sharing one type; Goldie's door sign swings and draws itself, so it is no piece.</summary>
        public static Kit Collect(Scene scene, string kit)
        {
            var skinned = SkinnedOutsideKits(scene);
            var result = new Kit { kit = kit };
            var bySignature = new Dictionary<string, PieceType>();
            var names = new HashSet<string>();
            foreach (var (piece, path) in Pieces(scene, kit))
            {
                // Goldie's sign is built after the skins and keeps its placeholder (docs/specs/27-final-boss.md leg BOSS-6).
                if (piece.GetComponentInChildren<Golden.Runtime.Boss.GoldieDoorSign>(true) != null && piece.GetComponent<Golden.Runtime.Doors.DoorStation>() == null)
                {
                    continue;
                }

                var parts = PartsOf(piece, skinned, kit == "Garden");
                if (parts.Count == 0 || piece.GetComponent<Golden.Runtime.Boss.GoldieDoorSign>() != null)
                {
                    continue;
                }

                var pose = Matrix4x4.TRS(piece.transform.position, piece.transform.rotation, Vector3.one).inverse;
                var described = parts.SelectMany((r, i) => Describe(r, i, pose * r.localToWorldMatrix)).ToList();
                var signature = string.Join("|", described.Select(p => p.mesh + ":" + p.mat + ":" + string.Join(",", p.m.Select(f => f.ToString("F3", CultureInfo.InvariantCulture)))));
                var garden = kit == "Garden";
                if (garden)
                {
                    // Each garden piece is its own type, so its foliage can stop at the walls, doors and benches around it.
                    signature = path + "|" + signature;
                }
                if (!bySignature.TryGetValue(signature, out var type))
                {
                    var name = TypeName(piece.name);
                    var unique = name;
                    for (var n = 2; names.Contains(unique); n++)
                    {
                        unique = name + (char)('A' + n - 1);
                    }

                    names.Add(unique);
                    type = new PieceType { name = unique, parts = described, blockers = garden ? Blockers(scene, piece, pose) : new List<Blocker>() };
                    bySignature[signature] = type;
                    result.types.Add(type);
                }

                result.pieces.Add(new Piece { path = path, type = type.name });
            }

            return result;
        }

        /// <summary>The scene roots whose objects a garden piece's foliage must not enter.</summary>
        private static readonly string[] BlockingRoots = { "House", "Exterior", "Garden", "Doors", "Trim" };

        /// <summary>The boxes, in <paramref name="piece"/>'s frame, of every wall, door, bench and other solid within 0.6 m of it: the graybox renderers of <see cref="BlockingRoots"/> other than its own, the hedges and the ground.</summary>
        private static List<Blocker> Blockers(Scene scene, GameObject piece, Matrix4x4 pose)
        {
            var own = piece.GetComponentsInChildren<Renderer>(true);
            var reach = own[0].bounds;
            foreach (var r in own)
            {
                reach.Encapsulate(r.bounds);
            }

            reach.Expand(1.2f);
            var blockers = new List<Blocker>();
            foreach (var root in scene.GetRootGameObjects().Where(go => BlockingRoots.Contains(go.name)))
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds;
                    var material = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                    if (own.Contains(r) || material == "Hedge" || !b.Intersects(reach) || (b.max.y <= 0.02f && b.size.y < 0.2f))
                    {
                        continue;
                    }

                    var lo = Vector3.positiveInfinity;
                    var hi = Vector3.negativeInfinity;
                    for (var k = 0; k < 8; k++)
                    {
                        var corner = pose.MultiplyPoint3x4(new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z));
                        lo = Vector3.Min(lo, corner);
                        hi = Vector3.Max(hi, corner);
                    }

                    var c = (lo + hi) / 2f;
                    var size = hi - lo;
                    blockers.Add(new Blocker { c = new[] { Round(c.x), Round(c.y), Round(c.z) }, s = new[] { Round(size.x), Round(size.y), Round(size.z) } });
                }
            }

            return blockers;
        }

        private static float Round(float f) => (float)Math.Round(f, 4);

        /// <summary>Every direct child of <paramref name="kit"/>'s sources, with its scene path; a room's floors, walls and ceilings belong to the surface pass.</summary>
        public static IEnumerable<(GameObject Piece, string Path)> Pieces(Scene scene, string kit)
        {
            foreach (var source in Sources(kit).SelectMany(s => Expand(scene, s)))
            {
                var parent = HouseSkins.Find(scene, source);
                if (parent == null)
                {
                    continue;
                }

                var room = source.StartsWith("House/", StringComparison.Ordinal);
                for (var i = 0; i < parent.transform.childCount; i++)
                {
                    var child = parent.transform.GetChild(i);
                    if ((room && IsSurface(child.name)) || (source == "Garden" && child.name == GardenGround))
                    {
                        continue;
                    }

                    yield return (child.gameObject, $"{source}/{child.name}#{i}");
                }
            }
        }

        /// <summary><paramref name="source"/> itself, or for <c>Root/*</c> the path of each of that root's children.</summary>
        private static IEnumerable<string> Expand(Scene scene, string source)
        {
            if (!source.EndsWith("/*", StringComparison.Ordinal))
            {
                return new[] { source };
            }

            var root = HouseSkins.Find(scene, source.Substring(0, source.Length - 2));
            return root == null ? Array.Empty<string>() : root.transform.Cast<Transform>().Select(t => source.Substring(0, source.Length - 1) + t.name).ToArray();
        }

        /// <summary>The scene object a kit piece path names; the index after <c>#</c> tells apart siblings that share a name.</summary>
        public static GameObject? FindPiece(Scene scene, string path)
        {
            var hash = path.LastIndexOf('#');
            var parentPath = path.Substring(0, path.LastIndexOf('/', hash));
            var index = int.Parse(path.Substring(hash + 1), CultureInfo.InvariantCulture);
            var parent = HouseSkins.Find(scene, parentPath);
            return parent == null || index >= parent.transform.childCount ? null : parent.transform.GetChild(index).gameObject;
        }

        private static string TypeName(string pieceName)
        {
            var trimmed = pieceName.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            var builder = new StringBuilder();
            foreach (var c in trimmed.Length == 0 ? pieceName : trimmed)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(c);
                }
            }

            return builder.Length == 0 ? "Piece" : builder.ToString();
        }

        /// <summary>A primitive part as its unit mesh and matrix; any other mesh as one cylinder per connected piece of it (the wine cellar's merged bottles), so Blender models each one.</summary>
        private static IEnumerable<Part> Describe(Renderer renderer, int index, Matrix4x4 local)
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var mat = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "Default";
            if (mesh.name == "Cube" || mesh.name == "Cylinder" || mesh.name == "Sphere")
            {
                yield return new Part { r = index, mesh = mesh.name, mat = mat, m = Flatten(local) };
                yield break;
            }

            foreach (var bounds in Islands(mesh))
            {
                var size = bounds.size;
                var axis = size.x >= size.y && size.x >= size.z ? Vector3.right : (size.z >= size.y ? Vector3.forward : Vector3.up);
                var length = Vector3.Dot(size, axis);
                var width = Mathf.Max(Vector3.Dot(size, Vector3.one - axis) / 2f, 0.001f);
                var turn = Quaternion.FromToRotation(Vector3.up, axis);
                var unit = Matrix4x4.TRS(bounds.center, turn, new Vector3(width, length / 2f, width));
                yield return new Part { r = index, mesh = "Cylinder", mat = mat, m = Flatten(local * unit) };
            }
        }

        private static float[] Flatten(Matrix4x4 m) => Enumerable.Range(0, 16).Select(i => (float)Math.Round(m[i % 4, i / 4], 5)).ToArray();

        /// <summary>The bounds of each connected piece of <paramref name="mesh"/>, joining vertices that share a position.</summary>
        private static List<Bounds> Islands(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var key = new Dictionary<Vector3Int, int>();
            var id = new int[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var k = Vector3Int.RoundToInt(vertices[i] * 10000f);
                if (!key.TryGetValue(k, out id[i]))
                {
                    id[i] = key[k] = key.Count;
                }
            }

            var parent = Enumerable.Range(0, key.Count).ToArray();
            int Root(int a)
            {
                while (parent[a] != a)
                {
                    a = parent[a] = parent[parent[a]];
                }

                return a;
            }

            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = Root(id[triangles[t]]);
                parent[Root(id[triangles[t + 1]])] = a;
                parent[Root(id[triangles[t + 2]])] = a;
            }

            var islands = new Dictionary<int, Bounds>();
            for (var i = 0; i < vertices.Length; i++)
            {
                var root = Root(id[i]);
                if (islands.TryGetValue(root, out var b))
                {
                    b.Encapsulate(vertices[i]);
                    islands[root] = b;
                }
                else
                {
                    islands[root] = new Bounds(vertices[i], Vector3.zero);
                }
            }

            return islands.Values.OrderBy(b => b.center.x).ThenBy(b => b.center.y).ThenBy(b => b.center.z).ToList();
        }
    }
}
