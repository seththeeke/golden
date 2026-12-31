using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Config;
using Golden.Runtime.Root;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds <c>House.unity</c>, the production house, room by room as primitive geometry (docs/specs/23-house-graybox.md).
    /// The origin is the center of the Great Room's floor, +z is north, and every size is feet converted at 0.3048 m.
    /// </summary>
    public static class HouseBuilder
    {
        public const string ScenePath = "Assets/Scenes/House/House.unity";
        public const string LevelPath = "Assets/Config/House/HouseLevel.asset";
        public const string BalancePath = "Assets/Config/House/HouseBalance.asset";
        public const string GeneratedFolder = "Assets/Art/Generated/House";
        public const string EntryRoom = "house-entry";
        public const string GreatRoom = "house-great-room";

        private const string PlaygroundLevelPath = "Assets/Config/Playground/PlaygroundLevel.asset";
        private const string PlaygroundBalancePath = "Assets/Config/Playground/PlaygroundBalance.asset";
        private const string HouseName = "House";

        /// <summary>The roots whose consumers GameRoot binds, in binding order (rule 3.6.4).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly string[] ConsumerRoots = { "Player", "Hud", "PauseMenu", "Audio" };

        private const float Wall = 0.2f;

        // Rule 3.2: the Great Room, 44 by 30 ft with a 20 ft ceiling, centered on the origin.
        private const float GreatHalfX = 6.7056f;
        private const float GreatHalfZ = 4.572f;
        private const float GreatHeight = 6.096f;

        // Rule 3.2: the entry, 13 by 11 ft with a 10 ft ceiling, south of the Great Room's south wall.
        private const float EntryHalfX = 1.9812f;
        private const float EntryNorthZ = -4.772f;
        private const float EntrySouthZ = -8.1248f;
        private const float EntryHeight = 3.048f;

        // Rule 3.3: the 8 by 9 ft doorway and the 6 by 8 ft front doorway.
        private const float DoorwayHalfWidth = 1.2192f;
        private const float DoorwayHeight = 2.7432f;
        private const float FrontHalfWidth = 0.9144f;
        private const float FrontHeight = 2.4384f;
        private const float DoorThickness = 0.06f;

        // Rule 3.4: the arched window, 12 ft wide, sill 10 ft, spring line 13 ft, crown 19 ft.
        private const float ArchRadius = 1.8288f;
        private const float ArchSill = 3.048f;
        private const float ArchSpring = 3.9624f;
        private const float ArchCrown = 5.7912f;
        private const int SpandrelSegments = 16;
        private const int GlassSegments = 32;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        /// <summary>The player's spawn in the entry (rule 3.5.2).</summary>
        public static readonly Vector3 Spawn = new Vector3(0f, 0f, -7.4f);

        [MenuItem("Golden/Rebuild House")]
        public static void Rebuild()
        {
            if (Application.isPlaying)
            {
                throw new System.InvalidOperationException("Stop Play Mode before rebuilding the house.");
            }

            var scene = OpenOrCreateScene();
            var level = HouseLevel();
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == HouseName))
            {
                Object.DestroyImmediate(old);
            }

            var house = new GameObject(HouseName);
            SceneManager.MoveGameObjectToScene(house, scene);
            var grid = Placeholder("Grid");
            var wall = Placeholder("Wall");
            BuildGreatRoom(house.transform, grid, wall);
            BuildEntry(house.transform, grid, wall);

            var lighting = PlaygroundBuilder.BuildSun(scene);
            BuildLights(lighting.transform);
            EnsureGameRoot(scene, level);
            EnsurePlayer(scene);
            PlaygroundBuilder.BuildHud(scene);
            PlaygroundBuilder.BuildPauseMenu(scene);
            PlaygroundBuilder.BuildAudio(scene);
            PlaygroundBuilder.WirePlayerInstance(scene);
            PlaygroundBuilder.WireConsumers(scene, ConsumerRoots);
            EnsureInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The Great Room's floor, ceiling, four walls, the doorway in its south wall and the arched window in its north wall.</summary>
        private static void BuildGreatRoom(Transform house, Material grid, Material wall)
        {
            var room = new GameObject("GreatRoom").transform;
            room.SetParent(house, false);
            var outerX = GreatHalfX + Wall;
            var outerZ = GreatHalfZ + Wall;
            Slab(room, "Floor", -outerX, outerX, -Wall, 0f, -outerZ, outerZ, grid, false);
            Slab(room, "Ceiling", -outerX, outerX, GreatHeight, GreatHeight + Wall, -outerZ, outerZ, wall, true);
            Slab(room, "WallWest", -outerX, -GreatHalfX, 0f, GreatHeight, -outerZ, outerZ, wall, true);
            Slab(room, "WallEast", GreatHalfX, outerX, 0f, GreatHeight, -outerZ, outerZ, wall, true);

            // Rule 3.3.1: the south wall around the 8 by 9 ft doorway to the entry.
            Slab(room, "WallSouthWest", -outerX, -DoorwayHalfWidth, 0f, GreatHeight, -outerZ, -GreatHalfZ, wall, true);
            Slab(room, "WallSouthEast", DoorwayHalfWidth, outerX, 0f, GreatHeight, -outerZ, -GreatHalfZ, wall, true);
            Slab(room, "DoorwayLintel", -DoorwayHalfWidth, DoorwayHalfWidth, DoorwayHeight, GreatHeight, -outerZ, -GreatHalfZ, wall, true);

            // Rule 3.4.2: the north wall around the arched window.
            Slab(room, "WallNorthLower", -outerX, outerX, 0f, ArchSill, GreatHalfZ, outerZ, wall, true);
            Slab(room, "WallNorthWest", -outerX, -ArchRadius, ArchSill, GreatHeight, GreatHalfZ, outerZ, wall, true);
            Slab(room, "WallNorthEast", ArchRadius, outerX, ArchSill, GreatHeight, GreatHalfZ, outerZ, wall, true);
            Slab(room, "WallNorthTop", -ArchRadius, ArchRadius, ArchCrown, GreatHeight, GreatHalfZ, outerZ, wall, true);
            BuildArchWindow(room, wall);
        }

        /// <summary>The entry's floor, ceiling, side walls and front wall with the closed double doors (rules 3.2 and 3.3).</summary>
        private static void BuildEntry(Transform house, Material grid, Material wall)
        {
            var entry = new GameObject("Entry").transform;
            entry.SetParent(house, false);
            var outerX = EntryHalfX + Wall;
            var outerSouth = EntrySouthZ - Wall;
            Slab(entry, "Floor", -outerX, outerX, -Wall, 0f, outerSouth, EntryNorthZ, grid, false);
            Slab(entry, "Ceiling", -outerX, outerX, EntryHeight, EntryHeight + Wall, outerSouth, EntryNorthZ, wall, true);
            Slab(entry, "WallWest", -outerX, -EntryHalfX, 0f, EntryHeight, outerSouth, EntryNorthZ, wall, true);
            Slab(entry, "WallEast", EntryHalfX, outerX, 0f, EntryHeight, outerSouth, EntryNorthZ, wall, true);
            Slab(entry, "FrontWallWest", -outerX, -FrontHalfWidth, 0f, EntryHeight, outerSouth, EntrySouthZ, wall, true);
            Slab(entry, "FrontWallEast", FrontHalfWidth, outerX, 0f, EntryHeight, outerSouth, EntrySouthZ, wall, true);
            Slab(entry, "FrontLintel", -FrontHalfWidth, FrontHalfWidth, FrontHeight, EntryHeight, outerSouth, EntrySouthZ, wall, true);

            // Rule 3.3.3: two fixed leaves centered in the wall, each with a handle on the inside face 0.1 m from the meeting edge.
            var door = Placeholder("Door");
            var frame = Placeholder("Frame");
            var doorZ = EntrySouthZ - (Wall / 2f);
            var handleZ = doorZ + (DoorThickness / 2f) + 0.015f;
            foreach (var (name, side) in new[] { ("FrontDoorWest", -1f), ("FrontDoorEast", 1f) })
            {
                var leaf = PlaygroundBuilder.Box(entry, name, new Vector3(side * FrontHalfWidth / 2f, FrontHeight / 2f, doorZ), new Vector3(FrontHalfWidth, FrontHeight, DoorThickness), door);
                PlaygroundBuilder.Shell(leaf);
                PlaygroundBuilder.Part(PrimitiveType.Cube, name + "Handle", entry, new Vector3(side * 0.1f, 1.0f, handleZ), new Vector3(0.12f, 0.03f, 0.03f), frame);
            }
        }

        /// <summary>
        /// <c>ArchWindow</c> on the north wall's center plane (rule 3.4): the two spandrels, the glass and the frame.
        /// Its local x and y are world x and y; its local z is the wall's depth.
        /// </summary>
        private static void BuildArchWindow(Transform room, Material wall)
        {
            var window = new GameObject("ArchWindow");
            window.layer = PlaygroundBuilder.EnvironmentLayer;
            window.transform.SetParent(room, false);
            window.transform.localPosition = new Vector3(0f, 0f, GreatHalfZ + (Wall / 2f));

            var spandrel = SaveMesh(SpandrelMesh(), "Spandrel");
            foreach (var (name, side) in new[] { ("SpandrelWest", 1f), ("SpandrelEast", -1f) })
            {
                var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
                piece.transform.SetParent(window.transform, false);
                piece.transform.localScale = new Vector3(side, 1f, 1f);
                piece.AddComponent<MeshFilter>().sharedMesh = spandrel;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = wall;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                piece.AddComponent<MeshCollider>().sharedMesh = spandrel;
            }

            var glass = Placeholder("Glass");
            var lower = PlaygroundBuilder.Part(PrimitiveType.Cube, "GlassLower", window.transform, new Vector3(0f, (ArchSill + ArchSpring) / 2f, 0f), new Vector3(2f * ArchRadius, ArchSpring - ArchSill, GlassThickness), glass);
            lower.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var arch = new GameObject("GlassArch") { layer = PlaygroundBuilder.EnvironmentLayer };
            arch.transform.SetParent(window.transform, false);
            arch.AddComponent<MeshFilter>().sharedMesh = SaveMesh(ArchGlassMesh(), "ArchGlass");
            var archRenderer = arch.AddComponent<MeshRenderer>();
            archRenderer.sharedMaterial = glass;
            archRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Rule 3.4.4: sill, jambs, transom, center mullion and 16 straight bars along the half-circle.
            var frame = Placeholder("Frame");
            var half = FrameBar / 2f;
            Bar(window.transform, "Sill", new Vector3(0f, ArchSill + half, 0f), new Vector3(2f * ArchRadius, FrameBar, FrameDepth), 0f, frame);
            Bar(window.transform, "JambWest", new Vector3(-ArchRadius + half, (ArchSill + ArchSpring) / 2f, 0f), new Vector3(FrameBar, ArchSpring - ArchSill, FrameDepth), 0f, frame);
            Bar(window.transform, "JambEast", new Vector3(ArchRadius - half, (ArchSill + ArchSpring) / 2f, 0f), new Vector3(FrameBar, ArchSpring - ArchSill, FrameDepth), 0f, frame);
            Bar(window.transform, "Transom", new Vector3(0f, ArchSpring, 0f), new Vector3(2f * ArchRadius, FrameBar, FrameDepth), 0f, frame);
            Bar(window.transform, "Mullion", new Vector3(0f, (ArchSill + ArchCrown) / 2f, 0f), new Vector3(FrameBar, ArchCrown - ArchSill, FrameDepth), 0f, frame);
            var radius = ArchRadius - half;
            for (var i = 0; i < SpandrelSegments; i++)
            {
                var a = Mathf.PI * i / SpandrelSegments;
                var b = Mathf.PI * (i + 1) / SpandrelSegments;
                var start = new Vector2(Mathf.Cos(a) * radius, ArchSpring + (Mathf.Sin(a) * radius));
                var end = new Vector2(Mathf.Cos(b) * radius, ArchSpring + (Mathf.Sin(b) * radius));
                var middle = (start + end) / 2f;
                var angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;
                Bar(window.transform, $"Arch{i + 1:00}", new Vector3(middle.x, middle.y, 0f), new Vector3(Vector2.Distance(start, end) + FrameBar, FrameBar, FrameDepth), angle, frame);
            }
        }

        /// <summary>
        /// A playground material from <c>Assets/Art/Placeholder</c>, loaded as it is (rule 3.1.5). The house reads these and never
        /// rewrites them; <c>PlaygroundBuilder.Rebuild</c> owns their values.
        /// </summary>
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

        /// <summary>
        /// The recessed downlights of rule 3.7: twelve in the Great Room in rows of four, south row first and west first, and one in the
        /// entry. Each is the playground's downlight: a glowing 0.2 m trim disc and a spot light pointing straight down.
        /// </summary>
        private static void BuildLights(Transform lighting)
        {
            var index = 1;
            foreach (var z in new[] { -3.048f, 0f, 3.048f })
            {
                foreach (var x in new[] { -5.0292f, -1.6764f, 1.6764f, 5.0292f })
                {
                    Downlight(lighting, $"GreatRoomDownlight{index++:00}", new Vector3(x, GreatHeight - 0.02f, z), 9f, 10f);
                }
            }

            Downlight(lighting, "EntryDownlight", new Vector3(0f, EntryHeight - 0.02f, -6.4484f), 5f, 4f);
        }

        private static void Downlight(Transform lighting, string name, Vector3 position, float range, float intensity)
        {
            var fixture = PlaygroundBuilder.Fixture(lighting, name, position);
            PlaygroundBuilder.Glow(PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Trim", fixture, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.01f, 0.2f), Placeholder("Emissive")));
            var spot = PlaygroundBuilder.AddLight(fixture, Vector3.zero, LightType.Spot, range, intensity, LightShadows.None);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.spotAngle = 100f;
            spot.innerSpotAngle = 60f;
        }

        private static void Bar(Transform parent, string name, Vector3 center, Vector3 size, float angle, Material material)
        {
            var bar = PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>
        /// The west spandrel (rule 3.4.2): the region of the rectangle x -R to 0, y spring to crown that lies outside the half-circle,
        /// extruded through the wall. Its faces are a fan from the outer top corner (-R, crown) to 17 points on the quarter arc, the same
        /// fan on the other face, and the curved reveal facing into the window.
        /// </summary>
        private static Mesh SpandrelMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var depth = Wall / 2f;
            var corner = new Vector2(-ArchRadius, ArchCrown);
            var arc = new Vector2[SpandrelSegments + 1];
            for (var i = 0; i <= SpandrelSegments; i++)
            {
                var angle = (Mathf.PI / 2f) + (Mathf.PI / 2f * i / SpandrelSegments);
                arc[i] = new Vector2(Mathf.Cos(angle) * ArchRadius, ArchSpring + (Mathf.Sin(angle) * ArchRadius));
            }

            foreach (var z in new[] { -depth, depth })
            {
                var normal = new Vector3(0f, 0f, Mathf.Sign(z));
                for (var i = 0; i < SpandrelSegments; i++)
                {
                    Triangle(vertices, normals, triangles, new Vector3(corner.x, corner.y, z), new Vector3(arc[i].x, arc[i].y, z), new Vector3(arc[i + 1].x, arc[i + 1].y, z), normal);
                }
            }

            var center = new Vector2(0f, ArchSpring);
            for (var i = 0; i < SpandrelSegments; i++)
            {
                var middle = (arc[i] + arc[i + 1]) / 2f;
                var inward = (center - middle).normalized;
                var normal = new Vector3(inward.x, inward.y, 0f);
                var a = new Vector3(arc[i].x, arc[i].y, -depth);
                var b = new Vector3(arc[i + 1].x, arc[i + 1].y, -depth);
                var c = new Vector3(arc[i + 1].x, arc[i + 1].y, depth);
                var d = new Vector3(arc[i].x, arc[i].y, depth);
                Triangle(vertices, normals, triangles, a, b, c, normal);
                Triangle(vertices, normals, triangles, a, c, d, normal);
            }

            return Finish("Spandrel", vertices, normals, triangles);
        }

        /// <summary>The half-disc of glass above the spring line (rule 3.4.3): a 32-segment fan, both faces, 0.02 m thick.</summary>
        private static Mesh ArchGlassMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var depth = GlassThickness / 2f;
            foreach (var z in new[] { -depth, depth })
            {
                var normal = new Vector3(0f, 0f, Mathf.Sign(z));
                var center = new Vector3(0f, ArchSpring, z);
                for (var i = 0; i < GlassSegments; i++)
                {
                    var a = Mathf.PI * i / GlassSegments;
                    var b = Mathf.PI * (i + 1) / GlassSegments;
                    var p = new Vector3(Mathf.Cos(a) * ArchRadius, ArchSpring + (Mathf.Sin(a) * ArchRadius), z);
                    var q = new Vector3(Mathf.Cos(b) * ArchRadius, ArchSpring + (Mathf.Sin(b) * ArchRadius), z);
                    Triangle(vertices, normals, triangles, center, p, q, normal);
                }
            }

            return Finish("ArchGlass", vertices, normals, triangles);
        }

        /// <summary>Adds one triangle facing <paramref name="normal"/>: Unity draws a triangle's front where Cross(b - a, c - a) points.</summary>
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

        private static Mesh Finish(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Writes <paramref name="mesh"/> to <c>Assets/Art/Generated/House/&lt;name&gt;.asset</c>, replacing its contents in place so references keep their GUID.</summary>
        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            Directory.CreateDirectory(GeneratedFolder);
            var path = $"{GeneratedFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>A box spanning the given world bounds; walls and ceilings cast shadows.</summary>
        private static void Slab(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material, bool shell)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            var box = PlaygroundBuilder.Box(parent, name, center, size, material);
            if (shell)
            {
                PlaygroundBuilder.Shell(box);
            }
        }

        /// <summary><c>HouseBalance.asset</c>, a copy of <c>PlaygroundBalance</c> (rule 3.6.2), and <c>HouseLevel.asset</c> (rule 3.6.1).</summary>
        private static LevelConfig HouseLevel()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LevelPath)!);
            var balance = CopyOf<BalanceProfile>(PlaygroundBalancePath, BalancePath);
            var level = CopyOf<LevelConfig>(PlaygroundLevelPath, LevelPath);
            var so = new SerializedObject(level);
            so.FindProperty("levelId").stringValue = "house";
            so.FindProperty("displayName").stringValue = "House";
            so.FindProperty("saveSlot").stringValue = "house";
            so.FindProperty("balanceProfile").objectReferenceValue = balance;
            so.FindProperty("startingCoins").floatValue = 0f;
            var rooms = so.FindProperty("rooms");
            var entries = new[] { (EntryRoom, "Entry"), (GreatRoom, "Great Room") };
            rooms.arraySize = entries.Length;
            for (var i = 0; i < entries.Length; i++)
            {
                rooms.GetArrayElementAtIndex(i).FindPropertyRelative("roomId").stringValue = entries[i].Item1;
                rooms.GetArrayElementAtIndex(i).FindPropertyRelative("displayName").stringValue = entries[i].Item2;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
            return level;
        }

        /// <summary>The asset at <paramref name="path"/>, created when missing, with every serialized field copied from <paramref name="sourcePath"/>.</summary>
        private static T CopyOf<T>(string sourcePath, string path)
            where T : ScriptableObject
        {
            var source = AssetDatabase.LoadAssetAtPath<T>(sourcePath);
            if (source == null)
            {
                throw new System.InvalidOperationException($"{sourcePath} is missing; rebuild the playground first.");
            }

            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var name = Path.GetFileNameWithoutExtension(path);
            EditorUtility.CopySerialized(source, asset);
            asset.name = name;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>A root <c>GameRoot</c> with <c>ConfigErrorScreen</c>, pointed at <paramref name="level"/> and no registries (rule 3.6.3).</summary>
        private static void EnsureGameRoot(Scene scene, LevelConfig level)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.GetComponent<GameRoot>() != null);
            if (root == null)
            {
                root = new GameObject("GameRoot");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.AddComponent<ConfigErrorScreen>();
                root.AddComponent<GameRoot>();
            }

            var screen = root.GetComponent<ConfigErrorScreen>();
            PlaygroundBuilder.SetFields(screen, ("panelSettings", AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset")));
            PlaygroundBuilder.SetFields(root.GetComponent<GameRoot>(), ("level", level), ("errorScreen", screen), ("zoneRegistry", null), ("doorRegistry", null));
        }

        /// <summary>A <c>Player.prefab</c> instance at the spawn, facing north (rule 3.5.2).</summary>
        private static void EnsurePlayer(Scene scene)
        {
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            if (player == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlaygroundBuilder.PlayerPrefabPath);
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                player.name = "Player";
            }

            player.transform.SetPositionAndRotation(Spawn, Quaternion.identity);
        }

        private static Scene OpenOrCreateScene()
        {
            var active = SceneManager.GetActiveScene();
            if (active.path == ScenePath)
            {
                return active;
            }

            if (File.Exists(ScenePath))
            {
                return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return scene;
        }

        /// <summary>Adds <c>House.unity</c> to the Editor's scene list after the playground, so PlayMode tests load it by name.</summary>
        private static void EnsureInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Any(s => s.path == ScenePath))
            {
                return;
            }

            EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
    }
}
