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
        private const float Height = 6.096f;

        // Rule 3.2: the Great Room, 88 by 60 ft, centered on the origin; the entry, 13 by 11 ft, south of it; both 20 ft high.
        private const float GreatHalfX = 13.4112f;
        private const float GreatHalfZ = 9.144f;
        private const float EntryHalfX = 1.9812f;
        private const float EntrySouthZ = -12.4968f;

        // Rule 3.3: the 8 by 10 ft front doorway and the window above it, from 11 to 18 ft.
        private const float FrontHalfWidth = 1.2192f;
        private const float FrontHeight = 3.048f;
        private const float DoorThickness = 0.08f;
        private const float FrontWindowSill = 3.3528f;
        private const float FrontWindowHead = 5.4864f;

        // Rule 3.4: three 28 ft windows from 10 to 19 ft, 1 ft piers between them and 1 ft returns at the side walls.
        private const float NorthSill = 3.048f;
        private const float NorthHead = 5.7912f;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float X0, float X1)[] NorthWindows =
        {
            ("NorthWindowWest", -13.1064f, -4.572f),
            ("NorthWindowCenter", -4.2672f, 4.2672f),
            ("NorthWindowEast", 4.572f, 13.1064f),
        };

        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        public static readonly Vector3 Spawn = new Vector3(0f, 0f, -11.7f);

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
            HouseFurniture.Build(scene);
            HouseTrim.Build(scene);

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

        /// <summary>The Great Room's floor, ceiling and walls: the south wall open to the entry and the north wall around three windows.</summary>
        private static void BuildGreatRoom(Transform house, Material grid, Material wall)
        {
            var room = new GameObject("GreatRoom").transform;
            room.SetParent(house, false);
            var outerX = GreatHalfX + Wall;
            var outerZ = GreatHalfZ + Wall;
            Slab(room, "Floor", -outerX, outerX, -Wall, 0f, -outerZ, outerZ, grid, false);
            Slab(room, "Ceiling", -outerX, outerX, Height, Height + Wall, -outerZ, outerZ, wall, true);
            Slab(room, "WallWest", -outerX, -GreatHalfX, 0f, Height, -outerZ, outerZ, wall, true);
            Slab(room, "WallEast", GreatHalfX, outerX, 0f, Height, -outerZ, outerZ, wall, true);

            // Rule 3.2.2: the south wall is open over the entry's width from floor to ceiling.
            Slab(room, "WallSouthWest", -outerX, -EntryHalfX, 0f, Height, -outerZ, -GreatHalfZ, wall, true);
            Slab(room, "WallSouthEast", EntryHalfX, outerX, 0f, Height, -outerZ, -GreatHalfZ, wall, true);

            // Rule 3.4.2: below the sills, above the heads, and the returns and piers between the windows.
            Slab(room, "WallNorthLower", -outerX, outerX, 0f, NorthSill, GreatHalfZ, outerZ, wall, true);
            Slab(room, "WallNorthUpper", -outerX, outerX, NorthHead, Height, GreatHalfZ, outerZ, wall, true);
            var edges = new[] { -outerX }.Concat(NorthWindows.SelectMany(w => new[] { w.X0, w.X1 })).Append(outerX).ToArray();
            for (var i = 0; i < edges.Length; i += 2)
            {
                Slab(room, $"WallNorthPier{(i / 2) + 1}", edges[i], edges[i + 1], NorthSill, NorthHead, GreatHalfZ, outerZ, wall, true);
            }

            foreach (var (name, x0, x1) in NorthWindows)
            {
                Window(room, name, x0, x1, NorthSill, NorthHead, GreatHalfZ + (Wall / 2f), 3);
            }
        }

        /// <summary>The entry's floor, ceiling, side walls, and front wall with the closed double doors and the window above them (rules 3.2 and 3.3).</summary>
        private static void BuildEntry(Transform house, Material grid, Material wall)
        {
            var entry = new GameObject("Entry").transform;
            entry.SetParent(house, false);
            var outerX = EntryHalfX + Wall;
            var outerSouth = EntrySouthZ - Wall;
            var north = -GreatHalfZ - Wall;
            Slab(entry, "Floor", -outerX, outerX, -Wall, 0f, outerSouth, north, grid, false);
            Slab(entry, "Ceiling", -outerX, outerX, Height, Height + Wall, outerSouth, north, wall, true);
            Slab(entry, "WallWest", -outerX, -EntryHalfX, 0f, Height, outerSouth, north, wall, true);
            Slab(entry, "WallEast", EntryHalfX, outerX, 0f, Height, outerSouth, north, wall, true);

            // Rule 3.3.5: beside the door and window, between the door head and the window sill, and above the window.
            Slab(entry, "FrontWallWest", -outerX, -FrontHalfWidth, 0f, Height, outerSouth, EntrySouthZ, wall, true);
            Slab(entry, "FrontWallEast", FrontHalfWidth, outerX, 0f, Height, outerSouth, EntrySouthZ, wall, true);
            Slab(entry, "FrontWallMiddle", -FrontHalfWidth, FrontHalfWidth, FrontHeight, FrontWindowSill, outerSouth, EntrySouthZ, wall, true);
            Slab(entry, "FrontWallTop", -FrontHalfWidth, FrontHalfWidth, FrontWindowHead, Height, outerSouth, EntrySouthZ, wall, true);
            var wallCenter = EntrySouthZ - (Wall / 2f);
            Window(entry, "FrontWindow", -FrontHalfWidth, FrontHalfWidth, FrontWindowSill, FrontWindowHead, wallCenter, 1);

            // Rule 3.3.2: two fixed leaves centered in the wall, each with a vertical pull on the inside face 0.12 m from the meeting edge.
            var door = Placeholder("Door");
            var frame = Placeholder("Frame");
            var pullZ = wallCenter + (DoorThickness / 2f) + 0.015f;
            foreach (var (name, side) in new[] { ("FrontDoorWest", -1f), ("FrontDoorEast", 1f) })
            {
                var leaf = PlaygroundBuilder.Box(entry, name, new Vector3(side * FrontHalfWidth / 2f, FrontHeight / 2f, wallCenter), new Vector3(FrontHalfWidth, FrontHeight, DoorThickness), door);
                PlaygroundBuilder.Shell(leaf);
                PlaygroundBuilder.Part(PrimitiveType.Cube, name + "Pull", entry, new Vector3(side * 0.12f, 1.1f, pullZ), new Vector3(0.03f, 0.45f, 0.03f), frame);
            }
        }

        /// <summary>
        /// A window from <paramref name="x0"/> to <paramref name="x1"/> and <paramref name="sill"/> to <paramref name="head"/> on the wall
        /// plane at <paramref name="z"/>: a glass pane with no collider or shadow, and a frame of sill, head, two jambs and
        /// <paramref name="mullions"/> evenly spaced mullions that casts shadows and has no collider (rules 3.3.4 and 3.4.3).
        /// </summary>
        private static void Window(Transform parent, string name, float x0, float x1, float sill, float head, float z, int mullions)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(parent, false);
            window.transform.localPosition = new Vector3((x0 + x1) / 2f, (sill + head) / 2f, z);
            var width = x1 - x0;
            var height = head - sill;
            var glass = PlaygroundBuilder.Part(PrimitiveType.Cube, "Glass", window.transform, Vector3.zero, new Vector3(width, height, GlassThickness), Placeholder("Glass"));
            glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var frame = Placeholder("Frame");
            var half = FrameBar / 2f;
            Bar(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "JambWest", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Bar(window.transform, "JambEast", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            for (var i = 1; i <= mullions; i++)
            {
                Bar(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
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
        /// The recessed downlights of rule 3.7: 48 in the Great Room in six rows of eight, south row first and west first, and one in
        /// the entry. Each is the playground's downlight: a glowing 0.2 m trim disc and a spot light pointing straight down.
        /// </summary>
        private static void BuildLights(Transform lighting)
        {
            var index = 1;
            foreach (var z in new[] { -7.62f, -4.572f, -1.524f, 1.524f, 4.572f, 7.62f })
            {
                foreach (var x in new[] { -11.7348f, -8.382f, -5.0292f, -1.6764f, 1.6764f, 5.0292f, 8.382f, 11.7348f })
                {
                    Downlight(lighting, $"GreatRoomDownlight{index++:00}", new Vector3(x, Height - 0.02f, z), 9f, 10f);
                }
            }

            Downlight(lighting, "EntryDownlight", new Vector3(0f, Height - 0.02f, -10.8204f), 9f, 10f);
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

        private static void Bar(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);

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
