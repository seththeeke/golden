using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Core.Hair;
using Golden.Core.Session;
using Golden.Presentation.Hair;
using Golden.Runtime.Furniture;
using Golden.Runtime.Hair;
using Golden.Runtime.Root;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Builds the playground room (docs/specs/00-foundation.md section 3.5).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlaygroundBuilder
    {
        public const string ScenePath = "Assets/Scenes/Playground/Playground.unity";
        public const string ArtFolder = "Assets/Art/Placeholder";
        public const string RoomName = "Room";
        public const string TestFeaturesName = "TestFeatures";
        public const string HairZonesName = "HairZones";
        public const string ZoneRegistryName = "HairZoneRegistry";
        public const string PlaygroundRoom = "playground";
        public const int EnvironmentLayer = 6;

        /// <summary>The root object holding the doors (docs/specs/13-doors.md section 7).</summary>
        public const string DoorsName = "Doors";

        /// <summary>The north room's id.</summary>
        public const string NorthRoom = "north-room";

        /// <summary>The root object holding the sun and the indoor lights (docs/specs/15-lighting.md section 7).</summary>
        public const string LightingName = "Lighting";

        /// <summary>The playground post-processing profile of rule 3.4.3.</summary>
        public const string VolumeProfilePath = "Assets/Settings/PlaygroundVolume.asset";

        private const float WallThickness = 0.5f;

        /// <summary>The house's wall thickness, the depth of its window stops (docs/specs/23-house-graybox.md rule 3.3).</summary>
        private const float HouseWallThickness = 0.2f;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float PaneDepth = 0.01f;

        /// <summary>A window in a wall that runs along z (west walls) turns 90 degrees so its local x runs along the wall.</summary>
        private const float AlongZ = 90f;

        /// <summary>A window in a wall that runs along x (north walls).</summary>
        private const float AlongX = 0f;

        /// <summary>The root object holding the north room's furniture (docs/specs/14-furniture.md section 5).</summary>
        public const string FurnitureName = "Furniture";

        /// <summary>The folder of the furniture prefabs.</summary>
        public const string FurniturePrefabFolder = "Assets/Prefabs/Furniture";

        private const float LetterHeight = 1.5f;
        private const float LetterWidth = 1.0f;
        private const float Stroke = 0.15f;
        private const float LetterDepth = 0.04f;
        private const float LetterOffset = 0.05f;
        private const float LetterCenterHeight = 2f;
        private const int GridSize = 256;
        private const int GridSpacing = 64;
        private const int GridLine = 2;

        /// <summary>One bar of a wall letter: center and size in letter space (x right, y up), and a z rotation.</summary>
        private readonly struct Bar
        {
            public Bar(float x, float y, float width, float height, float angle = 0f)
            {
                Center = new Vector2(x, y);
                Size = new Vector2(width, height);
                Angle = angle;
            }

            public Vector2 Center { get; }
            public Vector2 Size { get; }
            public float Angle { get; }
        }

        [MenuItem("Golden/Rebuild Playground Room")]
        public static void Rebuild()
        {
            if (Application.isPlaying)
            {
                // A rebuild in Play Mode saves the prefabs and not the scene, leaving GameRoot.consumers pointing at missing components.
                throw new System.InvalidOperationException("Stop Play Mode before rebuilding the playground.");
            }

            var scene = OpenOrCreateScene();
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RoomName || go.name == TestFeaturesName))
            {
                Object.DestroyImmediate(old);
            }

            var grid = GridMaterial();
            var wall = LitMaterial("Wall", Hex(0xB5B5B5));
            var letter = LitMaterial("Letter", Hex(0x303030));

            var room = new GameObject(RoomName);
            SceneManager.MoveGameObjectToScene(room, scene);
            Box(room.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(31f, 0.5f, 21f), grid);
            Shell(Box(room.transform, "Ceiling", new Vector3(0f, 4.25f, 0f), new Vector3(31f, 0.5f, 21f), wall));
            // The north wall has two doorways 1.4 m wide and 2.4 m high, centered at x = -6 and x = 6 (docs/specs/13-doors.md rule 7.1).
            Shell(Box(room.transform, "WallNorthWest", new Vector3(-11.1f, 2f, 10.25f), new Vector3(8.8f, 4f, 0.5f), wall));
            Shell(Box(room.transform, "WallNorthMiddle", new Vector3(0f, 2f, 10.25f), new Vector3(10.6f, 4f, 0.5f), wall));
            Shell(Box(room.transform, "WallNorthEast", new Vector3(11.1f, 2f, 10.25f), new Vector3(8.8f, 4f, 0.5f), wall));
            Shell(Box(room.transform, "LintelWest", new Vector3(-6f, 3.2f, 10.25f), new Vector3(1.4f, 1.6f, 0.5f), wall));
            Shell(Box(room.transform, "LintelEast", new Vector3(6f, 3.2f, 10.25f), new Vector3(1.4f, 1.6f, 0.5f), wall));
            Shell(Box(room.transform, "WallSouth", new Vector3(0f, 2f, -10.25f), new Vector3(31f, 4f, 0.5f), wall));
            Shell(Box(room.transform, "WallEast", new Vector3(15.25f, 2f, 0f), new Vector3(0.5f, 4f, 21f), wall));
            // The north room: 20 by 14 m inside, x -10 to 10, z 10.5 to 24.5, 4 m high.
            Box(room.transform, "NorthFloor", new Vector3(0f, -0.25f, 17.5f), new Vector3(21f, 0.5f, 14.5f), GridNorthMaterial(grid));
            Shell(Box(room.transform, "NorthCeiling", new Vector3(0f, 4.25f, 17.5f), new Vector3(21f, 0.5f, 14.5f), wall));
            Shell(Box(room.transform, "NorthWallEast", new Vector3(10.25f, 2f, 17.5f), new Vector3(0.5f, 4f, 14.5f), wall));
            BuildWindows(room.transform, wall);
            RoomVolume(room.transform, PlaygroundRoom, new Vector3(-15f, 0f, -10f), new Vector3(15f, 4f, 10f));
            RoomVolume(room.transform, NorthRoom, new Vector3(-10f, 0f, 10.5f), new Vector3(10f, 4f, 24.5f));

            Letter(room.transform, "N", new Vector3(0f, 0f, 10f), 0f, letter);
            Letter(room.transform, "E", new Vector3(15f, 0f, 0f), 90f, letter);
            Letter(room.transform, "S", new Vector3(0f, 0f, -10f), 180f, letter);
            Letter(room.transform, "W", new Vector3(-15f, 0f, 0f), 270f, letter);

            var lighting = BuildSun(scene);
            BuildLights(lighting.transform);

            var features = new GameObject(TestFeaturesName) { layer = EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(features, scene);
            for (var n = 1; n <= 5; n++)
            {
                Box(features.transform, $"Step{n}", new Vector3(13f, 0.1f * n, -6.2f + (0.4f * n)), new Vector3(2f, 0.2f * n, 0.4f), wall);
            }

            Box(features.transform, "BoxLow", new Vector3(13f, 0.5f, -3f), new Vector3(1.2f, 1.0f, 1.2f), wall);
            Box(features.transform, "BoxHigh", new Vector3(13f, 0.75f, -1.2f), new Vector3(1.2f, 1.5f, 1.2f), wall);

            BuildFurniture(scene);
            BuildHairZones(scene);
            BuildHud(scene);
            BuildStations(scene);
            BuildDoors(scene);
            BuildPauseMenu(scene);
            BuildAudio(scene);
            WirePlayer(scene);
            BuildDevTools(scene);
            FindsBuilder.Build(scene);
            BuildBoss(scene);
            GoldieStoryBuilder.Build(scene, GoldieStoryBuilder.PlaygroundSpots);
            EnsureCamera(scene);
            EnsurePersistence();
            WireSaveLifecycle(scene);
            WireConsumers(scene);
            EnsureInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Root objects whose consumers GameRoot binds, in binding order.</summary>
        private static readonly string[] ConsumerRoots = { "Player", ZoneRegistryName, FindsBuilder.RootName, "Hud", "Stations", DoorsName, PantryPanelName, PauseMenuName, AudioRootName, DevToolsName, BossName, GoldieStoryBuilder.RootName };

        private const string PersistencePath = "Assets/Config/Playground/PlaygroundPersistence.asset";

        private const string BalancePath = "Assets/Config/Playground/PlaygroundBalance.asset";

        /// <summary><c>PlaygroundPersistence.asset</c> with a 60 s autosave, created when missing, set as <c>PlaygroundBalance.persistence</c> (docs/specs/09-persistence.md section 5). The house balance copies it.</summary>
        internal static void EnsurePersistence()
        {
            var config = AssetDatabase.LoadAssetAtPath<Golden.Config.PersistenceConfig>(PersistencePath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<Golden.Config.PersistenceConfig>();
                AssetDatabase.CreateAsset(config, PersistencePath);
            }

            var so = new SerializedObject(config);
            so.FindProperty("autosaveIntervalSeconds").floatValue = 60f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            var balance = AssetDatabase.LoadAssetAtPath<Golden.Config.BalanceProfile>(BalancePath);
            if (balance != null)
            {
                SetFields(balance, ("persistence", config));
            }
        }

        /// <summary>A <c>SaveLifecycle</c> on the scene's <c>GameRoot</c>, pointed at its pause menu and HUD (docs/specs/09-persistence.md section 6).</summary>
        internal static void WireSaveLifecycle(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var gameRoot = roots.First(go => go.GetComponent<GameRoot>() != null);
            var pause = roots.Select(go => go.GetComponentInChildren<Golden.Runtime.Player.PauseController>(true)).FirstOrDefault(p => p != null);
            var hud = roots.Select(go => go.GetComponentInChildren<Golden.Runtime.Hud.HudController>(true)).FirstOrDefault(h => h != null);
            SetFields(Ensure<Golden.Runtime.Persistence.SaveLifecycle>(gameRoot), ("pause", pause), ("hud", hud));
        }

        private static readonly (string Id, string Room, Vector3 Center, float Radius, float Hair, HairZoneShape Shape, string? Surface)[] Piles =
        {
            ("pg-pile-01", PlaygroundRoom, new Vector3(-3f, 0f, -4f), 0.5f, 20f, HairZoneShape.PILE, null),
            ("pg-pile-02", PlaygroundRoom, new Vector3(2f, 0f, -3f), 0.8f, 40f, HairZoneShape.PILE, null),
            ("pg-pile-03", PlaygroundRoom, new Vector3(-6f, 0f, 1f), 1.0f, 80f, HairZoneShape.PILE, null),
            ("pg-pile-04", PlaygroundRoom, new Vector3(4f, 0f, 3f), 1.5f, 150f, HairZoneShape.PILE, null),
            ("pg-pile-05", PlaygroundRoom, new Vector3(-2f, 0f, 6f), 2.0f, 300f, HairZoneShape.PILE, null),
            ("pg-pile-06", PlaygroundRoom, new Vector3(6f, 0f, 9.1f), 1.0f, 150f, HairZoneShape.PILE, null),
            ("pg-pile-07", NorthRoom, new Vector3(-5f, 0f, 14f), 1.0f, 60f, HairZoneShape.PILE, null),
            ("pg-pile-08", NorthRoom, new Vector3(4f, 0f, 16f), 1.4f, 120f, HairZoneShape.PILE, null),
            ("pg-pile-09", NorthRoom, new Vector3(0f, 0f, 21f), 1.8f, 200f, HairZoneShape.PILE, null),
            ("pg-drape-couch", NorthRoom, Vector3.zero, 1.0f, 80f, HairZoneShape.DRAPE, "Couch"),
            ("pg-drape-table", NorthRoom, Vector3.zero, 0.6f, 30f, HairZoneShape.DRAPE, "CoffeeTable"),
            ("pg-drape-dresser", NorthRoom, Vector3.zero, 0.6f, 40f, HairZoneShape.DRAPE, "Dresser"),
        };

        private static void BuildHairZones(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == HairZonesName || go.name == ZoneRegistryName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(HairZonesName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var authored = new List<HairZoneAuthoring>();
            var furniture = scene.GetRootGameObjects().First(go => go.name == FurnitureName);
            foreach (var pile in Piles)
            {
                var zone = new GameObject(pile.Id);
                zone.transform.SetParent(root.transform, false);
                var authoring = zone.AddComponent<HairZoneAuthoring>();
                if (pile.Surface == null)
                {
                    zone.transform.position = pile.Center;
                    authoring.Configure(pile.Id, pile.Room, pile.Radius, pile.Hair, pile.Shape);
                    AddPileVisual(zone);
                }
                else
                {
                    var surface = furniture.transform.Find(pile.Surface).GetComponent<FurnitureAuthoring>();
                    zone.transform.position = surface.Top.Center;
                    authoring.Configure(pile.Id, pile.Room, pile.Radius, pile.Hair, pile.Shape, surface);
                    AddDrapeVisual(zone, surface);
                }

                authored.Add(authoring);
            }

            var registryObject = new GameObject(ZoneRegistryName);
            SceneManager.MoveGameObjectToScene(registryObject, scene);
            var registry = registryObject.AddComponent<HairZoneRegistry>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            registry.SetZones(authored.ToArray(), player != null ? player.transform : registryObject.transform);

            var gameRoot = scene.GetRootGameObjects().Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            if (gameRoot != null)
            {
                var so = new SerializedObject(gameRoot);
                so.FindProperty("zoneRegistry").objectReferenceValue = registry;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>A root <c>Hud</c> with <c>UIDocument</c> and <c>HudController</c> (docs/specs/10-hud-and-devtools.md section 6).</summary>
        internal static void BuildHud(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == "Hud"))
            {
                Object.DestroyImmediate(old);
            }

            var hud = new GameObject("Hud");
            SceneManager.MoveGameObjectToScene(hud, scene);
            var document = hud.AddComponent<UnityEngine.UIElements.UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/Hud.uxml");
            document.sortingOrder = 0;
            var controller = hud.AddComponent<Golden.Runtime.Hud.HudController>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            SetFields(controller, ("document", document), ("config", PlaygroundHud()), ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null));
        }

        private static Golden.Config.HudConfig PlaygroundHud()
        {
            const string path = "Assets/Config/Playground/PlaygroundHud.asset";
            var config = AssetDatabase.LoadAssetAtPath<Golden.Config.HudConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<Golden.Config.HudConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            var so = new SerializedObject(config);
            so.FindProperty("messageSeconds").floatValue = 3f;
            so.FindProperty("maxMessages").intValue = 3;
            so.FindProperty("containerAmberAt").floatValue = 0.75f;
            so.FindProperty("containerRedAt").floatValue = 0.90f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        public const string GarbageBinPrefabPath = "Assets/Prefabs/Stations/GarbageBin.prefab";

        public const string PantryPrefabPath = "Assets/Prefabs/Stations/Pantry.prefab";

        /// <summary>The root object holding the pantry's UIDocument and PantryPanel.</summary>
        private const string PantryPanelName = "PantryPanel";

        /// <summary>The root object holding the pause menu's UIDocument and PauseController.</summary>
        private const string PauseMenuName = "PauseMenu";

        /// <summary>A root <c>Stations</c> holding the garbage bin and the pantry, and the root <c>PantryPanel</c> (docs/specs/07-economy-and-disposal.md section 7, 08-pantry-and-upgrades.md section 7).</summary>
        private static void BuildStations(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == "Stations" || go.name == PantryPanelName))
            {
                Object.DestroyImmediate(old);
            }

            var stations = new GameObject("Stations");
            SceneManager.MoveGameObjectToScene(stations, scene);
            var bin = (GameObject)PrefabUtility.InstantiatePrefab(GarbageBinPrefab(), scene);
            bin.transform.SetParent(stations.transform, false);
            bin.transform.SetPositionAndRotation(new Vector3(-1.5f, 0f, -9.3f), Quaternion.identity);

            var pantry = (GameObject)PrefabUtility.InstantiatePrefab(PantryPrefab(), scene);
            pantry.transform.SetParent(stations.transform, false);
            pantry.transform.SetPositionAndRotation(new Vector3(1.5f, 0f, -9.3f), Quaternion.identity);

            var panelRoot = new GameObject(PantryPanelName);
            SceneManager.MoveGameObjectToScene(panelRoot, scene);
            var document = panelRoot.AddComponent<UnityEngine.UIElements.UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/PantryPanel.uxml");
            document.sortingOrder = 10;
            var panel = panelRoot.AddComponent<Golden.Runtime.Pantry.PantryPanel>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            SetFields(panel, ("document", document), ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null), ("art", PantryArtBaker.Catalog()));
            SetFields(pantry.GetComponent<Golden.Runtime.Stations.PantryStation>(), ("panel", panel));
        }

        public const string AudioFolder = "Assets/Audio";
        public const string CueBankPath = AudioFolder + "/CueBank.asset";
        public const string AudioRootName = "Audio";

        /// <summary>The section 5 table: cue, volume, pitch range and minimum interval; no clips, no overrides.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (Golden.Presentation.Audio.AudioCueId Cue, float Volume, float PitchMin, float PitchMax, float MinInterval)[] CueTable =
        {
            (Golden.Presentation.Audio.AudioCueId.FOOTSTEP, 0.4f, 0.9f, 1.1f, 0.1f),
            (Golden.Presentation.Audio.AudioCueId.JUMP, 0.5f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.TOOL_SWING, 0.4f, 0.9f, 1.1f, 0f),
            (Golden.Presentation.Audio.AudioCueId.LAND, 0.5f, 0.95f, 1.05f, 0.1f),
            (Golden.Presentation.Audio.AudioCueId.COLLECT_USE, 0.6f, 0.95f, 1.05f, 0f),
            (Golden.Presentation.Audio.AudioCueId.COLLECT_LOOP, 0.5f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.COLLECT_DENIED, 0.5f, 1.0f, 1.0f, 0.5f),
            (Golden.Presentation.Audio.AudioCueId.CONTAINER_WARNING, 0.7f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.DEPOSIT, 0.8f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.PURCHASE, 0.7f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.PURCHASE_DENIED, 0.6f, 1.0f, 1.0f, 0.3f),
            (Golden.Presentation.Audio.AudioCueId.UI_OPEN, 0.5f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.UI_CLOSE, 0.5f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.DOOR_OPEN, 0.6f, 0.95f, 1.05f, 0f),
            (Golden.Presentation.Audio.AudioCueId.SIGN_DROP, 0.6f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.BOSS_BARK, 0.8f, 0.95f, 1.05f, 0f),
            (Golden.Presentation.Audio.AudioCueId.BOSS_ROAR, 0.9f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.BOSS_WHIMPER, 0.6f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.HAIRBALL_LAUNCH, 0.5f, 0.9f, 1.1f, 0.05f),
            (Golden.Presentation.Audio.AudioCueId.HAIRBALL_LAND, 0.5f, 0.9f, 1.1f, 0.05f),
            (Golden.Presentation.Audio.AudioCueId.SPLAT, 0.8f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.BOSS_PHASE_WON, 0.7f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.VICTORY_RISE, 0.8f, 1.0f, 1.0f, 0f),
            (Golden.Presentation.Audio.AudioCueId.FIND_POP, 0.7f, 0.95f, 1.1f, 0.05f),
            (Golden.Presentation.Audio.AudioCueId.FIND_PICKUP, 0.8f, 1.0f, 1.0f, 0.05f),
        };

        /// <summary>Creates or updates <c>Assets/Audio/CueBank.asset</c> with the section 5 table, no clips, no overrides and 12 voices.</summary>
        private static Golden.Presentation.Audio.AudioCueBank CueBank()
        {
            if (!AssetDatabase.IsValidFolder(AudioFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Audio");
            }

            var bank = AssetDatabase.LoadAssetAtPath<Golden.Presentation.Audio.AudioCueBank>(CueBankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<Golden.Presentation.Audio.AudioCueBank>();
                AssetDatabase.CreateAsset(bank, CueBankPath);
            }

            var entries = CueTable
                .Select(row => new Golden.Presentation.Audio.AudioCueEntry(row.Cue, new AudioClip[0], row.Volume, row.PitchMin, row.PitchMax, row.MinInterval))
                .ToArray();
            bank.Configure(entries, new Golden.Presentation.Audio.ToolCueOverride[0], 12);
            EditorUtility.SetDirty(bank);
            var problems = bank.Validate();
            if (problems.Count > 0)
            {
                throw new System.InvalidOperationException("CueBank is invalid: " + string.Join("; ", problems));
            }

            return bank;
        }

        /// <summary>A root <c>Audio</c> holding <c>AudioCuePlayer</c> and <c>AudioCueRouter</c> wired to the cue bank (docs/specs/12-audio-feedback.md section 7).</summary>
        internal static void BuildAudio(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == AudioRootName))
            {
                Object.DestroyImmediate(old);
            }

            var bank = CueBank();
            var audio = new GameObject(AudioRootName);
            SceneManager.MoveGameObjectToScene(audio, scene);
            var player = audio.AddComponent<Golden.Presentation.Audio.AudioCuePlayer>();
            var router = audio.AddComponent<Golden.Presentation.Audio.AudioCueRouter>();
            SetFields(player, ("bank", bank));
            SetFields(router, ("player", player), ("bank", bank));
        }

        /// <summary>Writes <c>GarbageBin.prefab</c> per docs/specs/07-economy-and-disposal.md section 6.</summary>
        private static GameObject GarbageBinPrefab()
        {
            var model = Model("GarbageBin");
            var root = new GameObject("GarbageBin") { layer = Golden.Runtime.Interaction.InteractionScanner.StationLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.5f, 0f);
                box.size = new Vector3(0.6f, 1.0f, 0.6f);
                root.AddComponent<Golden.Runtime.Stations.GarbageBinStation>();
                var body = ModelPart(model, "Body", root.transform, Vector3.zero);
                var liner = ModelPart(model, "Liner", root.transform, Vector3.zero);
                var hinge = new GameObject("LidHinge");
                hinge.layer = root.layer;
                hinge.transform.SetParent(root.transform, false);
                hinge.transform.localPosition = new Vector3(0f, 1.0f, -0.3f);
                var lid = ModelPart(model, "LidHinge/Lid", hinge.transform, new Vector3(0f, 0.025f, 0.3f));
                root.AddComponent<Golden.Presentation.Stations.GarbageBinFeedback>().Configure(hinge.transform, LitMaterial("Hair", Hex(0xD9A441)));
                root.AddComponent<Golden.Runtime.Interaction.InteractableHighlight>().Configure(new Renderer[] { body, lid, liner });
                Directory.CreateDirectory(Path.GetDirectoryName(GarbageBinPrefabPath)!);
                return PrefabUtility.SaveAsPrefabAsset(root, GarbageBinPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A child of <paramref name="parent"/> drawing the mesh and materials of <paramref name="model"/>'s part at <paramref name="path"/>.</summary>
        private static Renderer ModelPart(GameObject model, string path, Transform parent, Vector3 localPosition)
        {
            var source = model.transform.Find(path);
            var part = new GameObject(source.name) { layer = parent.gameObject.layer };
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            return renderer;
        }

        /// <summary>Writes <c>Pantry.prefab</c> per docs/specs/08-pantry-and-upgrades.md section 6.</summary>
        private static GameObject PantryPrefab()
        {
            var root = new GameObject("Pantry") { layer = Golden.Runtime.Interaction.InteractionScanner.StationLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.0f, 0f);
                box.size = new Vector3(1.2f, 2.0f, 0.6f);
                root.AddComponent<Golden.Runtime.Stations.PantryStation>();
                var model = Model("Pantry");
                var body = ModelPart(model, "Body", root.transform, Vector3.zero);
                var doorLine = ModelPart(model, "Handles", root.transform, Vector3.zero);
                doorLine.name = "DoorLine";
                root.AddComponent<Golden.Runtime.Interaction.InteractableHighlight>().Configure(new Renderer[] { body, doorLine });
                Directory.CreateDirectory(Path.GetDirectoryName(PantryPrefabPath)!);
                return PrefabUtility.SaveAsPrefabAsset(root, PantryPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.layer = parent.gameObject.layer;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        public const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";

        /// <summary>Adds the player's interaction and collection components to <c>Player.prefab</c>, then points the scene instance at the scene's HUD.</summary>
        internal static void WirePlayer(Scene scene)
        {
            var contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var input = contents.GetComponent<Golden.Runtime.Player.PlayerInputReader>();
                var look = contents.GetComponent<Golden.Runtime.Player.PlayerLook>();
                var scanner = Ensure<Golden.Runtime.Interaction.InteractionScanner>(contents);
                SetFields(scanner, ("input", input), ("look", look));
                var driver = Ensure<Golden.Runtime.Collection.CollectionDriver>(contents);
                SetFields(driver, ("input", input), ("look", look));
                SetFields(Ensure<Golden.Runtime.Collection.EquipmentSwitcher>(contents), ("input", input));
                SetFields(Ensure<Golden.Runtime.Collection.BlackHoleLauncher>(contents), ("input", input), ("look", look));
                Ensure<Golden.Runtime.Containers.ContainerMessages>(contents);
                BuildHeldTool(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            WirePlayerInstance(scene);
        }

        /// <summary>Points the scene's <c>Player</c> instance at the scene's HUD and GameRoot, leaving <c>Player.prefab</c> unchanged.</summary>
        internal static void WirePlayerInstance(Scene scene)
        {
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            var hud = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Hud");
            if (player != null && hud != null)
            {
                SetFields(player.GetComponent<Golden.Runtime.Interaction.InteractionScanner>(), ("hud", hud.GetComponent<Golden.Runtime.Hud.HudController>()));
                var gameRoot = scene.GetRootGameObjects().Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
                SetFields(player.GetComponent<Golden.Runtime.Collection.CollectionDriver>(), ("hud", hud.GetComponent<Golden.Runtime.Hud.HudController>()), ("root", gameRoot));
                SetFields(player.GetComponent<Golden.Runtime.Containers.ContainerMessages>(), ("hud", hud.GetComponent<Golden.Runtime.Hud.HudController>()));
            }
        }

        /// <summary>The <c>HeldTool</c> child of <c>CameraPivot</c> with <c>HeldToolView</c> and <c>CollectionEffects</c> (docs/specs/05-collection-and-equipment.md rule 3.6).</summary>
        private static void BuildHeldTool(GameObject player)
        {
            var pivot = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "CameraPivot");
            var existing = pivot.Find("HeldTool");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var held = new GameObject("HeldTool");
            held.transform.SetParent(pivot, false);
            held.transform.localPosition = new Vector3(0.28f, -0.3f, 0.5f);
            var tool = LitMaterial("Tool", Hex(0xB8B8B8));
            tool.SetFloat("_Metallic", 0.8f);
            tool.SetFloat("_Smoothness", 0.6f);
            var roller = LitMaterial("Roller", Hex(0xF4F1E8));
            var view = held.AddComponent<Golden.Presentation.Equipment.HeldToolView>();
            view.Configure(ToolVisuals(), Model("Hands"), Model("Tweezers"), tool, roller);
            ConfigureMjolnir(view);
            var hair = LitMaterial("Hair", Hex(0xD9A441));
            view.ConfigureRigs(hair);
            var toolModels = ToolModelAssets.Write();
            view.ConfigureModels(toolModels);
            var effects = held.AddComponent<Golden.Presentation.Equipment.CollectionEffects>();
            effects.Configure(view, hair);
            var blackHoles = held.AddComponent<Golden.Presentation.Equipment.BlackHoleView>();
            blackHoles.Configure(tool, hair);
            blackHoles.ConfigureFx(toolModels);
        }

        /// <summary>The Mjolnir viewmodel's materials (docs/specs/05-collection-and-equipment.md rule 3.6.9): the existing <c>Steel.mat</c> for the head, and <c>Leather.mat</c> and <c>Bronze.mat</c>, created when missing, for the grip and strap and for the bands and pommel.</summary>
        private static void ConfigureMjolnir(Golden.Presentation.Equipment.HeldToolView view)
        {
            var steelPath = $"{ArtFolder}/Steel.mat";
            var steel = AssetDatabase.LoadAssetAtPath<Material>(steelPath);
            if (steel == null)
            {
                throw new FileNotFoundException($"{steelPath} is missing", steelPath);
            }

            var leather = LitMaterial("Leather", Hex(0x5C3A21));
            var bronze = LitMaterial("Bronze", Hex(0x9C7A3C));
            bronze.SetFloat("_Metallic", 0.7f);
            bronze.SetFloat("_Smoothness", 0.5f);
            view.ConfigureMjolnir(steel, leather, bronze);
        }

        /// <summary>The model <c>Assets/Art/Models/&lt;name&gt;/&lt;name&gt;.fbx</c> (docs/specs/25-art-pipeline.md section 3).</summary>
        private static GameObject Model(string name)
        {
            var path = $"{ArtModelImport.ModelsFolder}/{name}/{name}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                throw new FileNotFoundException($"Export {path} with art-source/{name.ToLowerInvariant()}/build.py first", path);
            }

            return model;
        }

        private static Golden.Presentation.Equipment.ToolVisualCatalog ToolVisuals()
        {
            var path = $"{ArtFolder}/ToolVisuals.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<Golden.Presentation.Equipment.ToolVisualCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<Golden.Presentation.Equipment.ToolVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            catalog.Configure(new[]
            {
                new Golden.Presentation.Equipment.ToolVisualEntry("tweezers", Golden.Presentation.Equipment.ToolModelKind.TWEEZERS),
                new Golden.Presentation.Equipment.ToolVisualEntry("lint-roller", Golden.Presentation.Equipment.ToolModelKind.LINT_ROLLER),
                new Golden.Presentation.Equipment.ToolVisualEntry("mjolnir", Golden.Presentation.Equipment.ToolModelKind.MJOLNIR),
                new Golden.Presentation.Equipment.ToolVisualEntry("broom", Golden.Presentation.Equipment.ToolModelKind.BROOM),
                new Golden.Presentation.Equipment.ToolVisualEntry("hand-vacuum", Golden.Presentation.Equipment.ToolModelKind.HAND_VACUUM),
                new Golden.Presentation.Equipment.ToolVisualEntry("shop-vacuum", Golden.Presentation.Equipment.ToolModelKind.SHOP_VACUUM),
                new Golden.Presentation.Equipment.ToolVisualEntry("experiment-g1", Golden.Presentation.Equipment.ToolModelKind.EXPERIMENT_G1),
                new Golden.Presentation.Equipment.ToolVisualEntry("furiminator", Golden.Presentation.Equipment.ToolModelKind.FURIMINATOR),
                new Golden.Presentation.Equipment.ToolVisualEntry("particle-obliterator", Golden.Presentation.Equipment.ToolModelKind.PARTICLE_OBLITERATOR),
                new Golden.Presentation.Equipment.ToolVisualEntry("pocket-black-holes", Golden.Presentation.Equipment.ToolModelKind.POCKET_BLACK_HOLES),
            });
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static T Ensure<T>(GameObject host)
            where T : Component
        {
            var component = host.GetComponent<T>();
            return component != null ? component : host.AddComponent<T>();
        }

        /// <summary>Assigns serialized object references by field name.</summary>
        internal static void SetFields(Object target, params (string Field, Object? Value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var property = so.FindProperty(field);
                if (property == null)
                {
                    throw new System.InvalidOperationException($"{target.GetType().Name} has no field {field}");
                }

                property.objectReferenceValue = value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets GameRoot.consumers to every IGameRootConsumer under <see cref="ConsumerRoots"/>, in that order.</summary>
        private static void WireConsumers(Scene scene) => WireConsumers(scene, ConsumerRoots);

        /// <summary>Sets GameRoot.consumers to every IGameRootConsumer under the roots named <paramref name="rootNames"/>, in that order, then those on the GameRoot object.</summary>
        internal static void WireConsumers(Scene scene, IReadOnlyList<string> rootNames)
        {
            var roots = scene.GetRootGameObjects();
            var gameRoot = roots.Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            if (gameRoot == null)
            {
                return;
            }

            var consumers = new List<MonoBehaviour>();
            foreach (var name in rootNames)
            {
                var root = roots.FirstOrDefault(go => go.name == name);
                if (root == null)
                {
                    continue;
                }

                consumers.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b is IGameRootConsumer));
            }

            // Consumers on the GameRoot object itself, such as SaveLifecycle, bind last (docs/specs/09-persistence.md section 6).
            consumers.AddRange(gameRoot.GetComponents<MonoBehaviour>().Where(b => b is IGameRootConsumer && !consumers.Contains(b)));

            var so = new SerializedObject(gameRoot);
            var list = so.FindProperty("consumers");
            list.arraySize = consumers.Count;
            for (var i = 0; i < consumers.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = consumers[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Adds the zone's placeholder pile (docs/specs/04-hair-world.md rule 3.8).</summary>
        internal static void AddPileVisual(GameObject zone)
        {
            var visual = zone.AddComponent<HairPileVisual>();
            visual.Configure(zone.name, HairVisuals());
        }

        /// <summary>The folder the baked drape meshes are saved in (docs/specs/14-furniture.md rule 3.3.3).</summary>
        private const string DrapeFolder = "Assets/Art/Placeholder/Drapes";

        /// <summary>The fur material the drape tufts use: <c>Golden/CartoonFur</c> with the strand fan of <c>HairTuftCard</c>, apart from the clumped floor piles.</summary>
        private const string DrapeFurMaterialPath = "Assets/Art/Placeholder/Drapes/DrapeFur.mat";

        /// <summary>How far above the top the drape's obstacles are gathered, in meters.</summary>
        private const float DrapeReachAbove = 0.5f;

        /// <summary>Settles a cloth sheet over <paramref name="surface"/>, covers it in tufts, saves the mesh and adds the zone's drape (docs/specs/14-furniture.md rule 3.3).</summary>
        internal static void AddDrapeVisual(GameObject zone, FurnitureAuthoring surface)
        {
            var top = surface.Top;
            var obstacles = DrapeObstacles(zone.scene, top.Center, top.Size, top.Rotation);
            var sheet = DrapeCloth.Settle(top.Center, top.Size, top.Rotation, obstacles, out var columns, out var rows, out var live);
            var mesh = DrapeFur.Build(sheet, live, columns, rows, zone.name, out var tuftCount);
            var visual = zone.AddComponent<HairDrapeVisual>();
            visual.Configure(zone.name, HairVisuals(), SaveDrapeMesh(zone.name, mesh), tuftCount, AssetDatabase.LoadAssetAtPath<Material>(DrapeFurMaterialPath));
            visual.ConfigureSheet(SaveDrapeMesh(zone.name + "-sheet", DrapeFur.BuildSheet(sheet, live, columns, rows, zone.name)));
        }

        /// <summary>Roots whose meshes never hold a drape: the hair zones themselves and the house's Blender skins, which stand over placeholders the cloth already meets.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly string[] DrapeIgnoredRoots = { HairZonesName, HouseSkins.RootName };

        /// <summary>Every scene mesh whose bounds meet the sheet's reach, as an oriented box (docs/specs/14-furniture.md rule 3.3.1.2), except under <see cref="DrapeIgnoredRoots"/>.</summary>
        private static List<DrapeBox> DrapeObstacles(Scene scene, Vector3 center, Vector2 size, Quaternion rotation)
        {
            var corners = new Bounds(center, Vector3.zero);
            var half = new Vector3((size.x / 2f) + DrapeCloth.Overhang, 0f, (size.y / 2f) + DrapeCloth.Overhang);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    corners.Encapsulate(center + (rotation * new Vector3(sx * half.x, 0f, sz * half.z)));
                }
            }

            var reach = new Bounds(corners.center, corners.size);
            reach.SetMinMax(new Vector3(reach.min.x, 0f, reach.min.z), new Vector3(reach.max.x, center.y + DrapeReachAbove, reach.max.z));
            var boxes = new List<DrapeBox>();
            foreach (var root in scene.GetRootGameObjects().Where(go => !DrapeIgnoredRoots.Contains(go.name)))
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (filter.sharedMesh == null || renderer == null || !renderer.bounds.Intersects(reach))
                    {
                        continue;
                    }

                    var local = filter.sharedMesh.bounds;
                    var transform = filter.transform;
                    boxes.Add(new DrapeBox(transform.TransformPoint(local.center), Vector3.Scale(local.extents, transform.lossyScale), transform.rotation));
                }
            }

            return boxes;
        }

        /// <summary>Writes <paramref name="mesh"/> to the drape folder, replacing any older bake, and returns the saved asset.</summary>
        private static Mesh SaveDrapeMesh(string zoneId, Mesh mesh)
        {
            if (!AssetDatabase.IsValidFolder(DrapeFolder))
            {
                AssetDatabase.CreateFolder("Assets/Art/Placeholder", "Drapes");
            }

            var path = $"{DrapeFolder}/{zoneId}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>The section 5 placement table: prefab, position and yaw.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, Vector3 Position, float Yaw)[] FurniturePlacement =
        {
            ("Couch", new Vector3(-6f, 0f, 23.95f), 0f),
            ("CoffeeTable", new Vector3(-6f, 0f, 22.35f), 0f),
            ("Chair", new Vector3(-8.4f, 0f, 22.2f), 90f),
            ("Dresser", new Vector3(9.75f, 0f, 19f), -90f),
        };

        /// <summary>Writes the four furniture prefabs and places one of each under a root <c>Furniture</c> (docs/specs/14-furniture.md section 5, rule 3.1).</summary>
        private static void BuildFurniture(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == FurnitureName))
            {
                Object.DestroyImmediate(old);
            }

            var fabric = LitMaterial("Fabric", Hex(0x5B7C99));
            var wood = LitMaterial("Wood", Hex(0x8D6E63));
            var darkWood = LitMaterial("DarkWood", Hex(0x6D4C41));
            var lines = LitMaterial("Letter", Hex(0x303030));
            var prefabs = new Dictionary<string, GameObject>
            {
                ["Couch"] = CouchPrefab(fabric),
                ["Chair"] = ChairPrefab(wood),
                ["CoffeeTable"] = CoffeeTablePrefab(wood),
                ["Dresser"] = DresserPrefab(darkWood, lines),
            };

            var root = new GameObject(FurnitureName);
            SceneManager.MoveGameObjectToScene(root, scene);
            foreach (var row in FurniturePlacement)
            {
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[row.Name], scene);
                piece.transform.SetParent(root.transform, false);
                piece.transform.SetPositionAndRotation(row.Position, Quaternion.Euler(0f, row.Yaw, 0f));
            }
        }

        /// <summary>Couch: seat, back and two arms; the hair lies on the seat between the arms and in front of the back.</summary>
        private static GameObject CouchPrefab(Material fabric) =>
            FurniturePrefab("Couch", FurnitureKind.COUCH, new Vector3(2.2f, 0.9f, 0.9f), new Vector3(0f, 0.45f, -0.1f), new Vector2(1.8f, 0.7f), root =>
            {
                Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, 0.225f, 0f), new Vector3(2.2f, 0.45f, 0.9f), fabric);
                Part(PrimitiveType.Cube, "Back", root, new Vector3(0f, 0.675f, 0.35f), new Vector3(2.2f, 0.45f, 0.2f), fabric);

                // The front faces local -z, so a sitter's left hand is +x.
                Part(PrimitiveType.Cube, "ArmLeft", root, new Vector3(1.0f, 0.55f, 0f), new Vector3(0.2f, 0.2f, 0.9f), fabric);
                Part(PrimitiveType.Cube, "ArmRight", root, new Vector3(-1.0f, 0.55f, 0f), new Vector3(0.2f, 0.2f, 0.9f), fabric);
            });

        /// <summary>Chair: seat, four legs and a back.</summary>
        private static GameObject ChairPrefab(Material wood) =>
            FurniturePrefab("Chair", FurnitureKind.CHAIR, new Vector3(0.5f, 0.97f, 0.5f), new Vector3(0f, 0.475f, 0f), new Vector2(0.5f, 0.5f), root =>
            {
                Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.05f, 0.5f), wood);
                Legs(root, 0.23f, 0.23f, new Vector3(0.04f, 0.45f, 0.04f), wood);
                Part(PrimitiveType.Cube, "Back", root, new Vector3(0f, 0.72f, 0.225f), new Vector3(0.5f, 0.5f, 0.05f), wood);
            });

        /// <summary>Coffee table: a top on four legs.</summary>
        private static GameObject CoffeeTablePrefab(Material wood) =>
            FurniturePrefab("CoffeeTable", FurnitureKind.COFFEE_TABLE, new Vector3(1.2f, 0.425f, 0.6f), new Vector3(0f, 0.425f, 0f), new Vector2(1.2f, 0.6f), root =>
            {
                Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.05f, 0.6f), wood);
                Legs(root, 0.575f, 0.275f, new Vector3(0.05f, 0.4f, 0.05f), wood);
            });

        /// <summary>Dresser: a body with three drawer lines on its front.</summary>
        private static GameObject DresserPrefab(Material darkWood, Material lines) =>
            FurniturePrefab("Dresser", FurnitureKind.DRESSER, new Vector3(1.2f, 1.0f, 0.5f), new Vector3(0f, 1.0f, 0f), new Vector2(1.2f, 0.5f), root =>
            {
                Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1.0f, 0.5f), darkWood);
                foreach (var y in new[] { 0.3f, 0.6f, 0.85f })
                {
                    Part(PrimitiveType.Cube, "Drawer", root, new Vector3(0f, y, -0.255f), new Vector3(1.1f, 0.01f, 0.01f), lines);
                }
            });

        /// <summary>Four legs of <paramref name="size"/> standing on the floor at (+-x, +-z).</summary>
        internal static void Legs(Transform root, float x, float z, Vector3 size, Material material)
        {
            foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            {
                Part(PrimitiveType.Cube, "Leg", root, new Vector3(sx * x, size.y / 2f, sz * z), size, material);
            }
        }

        /// <summary>Writes <c>Assets/Prefabs/Furniture/&lt;name&gt;.prefab</c>: a static root on layer Environment with one BoxCollider from the floor up to <paramref name="colliderSize"/>, <c>FurnitureAuthoring</c>, and collider-less parts (rule 3.1).</summary>
        internal static GameObject FurniturePrefab(string name, FurnitureKind kind, Vector3 colliderSize, Vector3 topCenter, Vector2 topSize, System.Action<Transform> parts)
        {
            var root = new GameObject(name) { layer = EnvironmentLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, colliderSize.y / 2f, 0f);
                box.size = colliderSize;
                root.AddComponent<FurnitureAuthoring>().Configure(kind, name, topCenter, topSize);
                parts(root.transform);
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.isStatic = true;
                }

                var path = $"{FurniturePrefabFolder}/{name}.prefab";
                Directory.CreateDirectory(FurniturePrefabFolder);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Creates or updates <c>HairVisuals.asset</c> and <c>HairCarpet.mat</c>.</summary>
        internal static HairVisualConfig HairVisuals()
        {
            var path = $"{ArtFolder}/HairVisuals.asset";
            var config = AssetDatabase.LoadAssetAtPath<HairVisualConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<HairVisualConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            var models = PileModels();
            config.Configure(models, 8f, 0.03f);
            config.ConfigureField(HairShellMaterial(), HairChunkMaterial());
            config.ConfigureHeaps(24f, 0.75f, 5.6f);
            config.ConfigureStrands(AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Art/Shaders/HairStrands.compute"), HairStrandMaterial(), 0.3f, 0.25f);
            foreach (var model in models)
            {
                // The piles' fur leans toward a tool pulling it (docs/specs/28-hair-at-scale.md rule 3.3).
                foreach (var renderer in model.Model != null ? model.Model.GetComponentsInChildren<Renderer>(true) : new Renderer[0])
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material != null && material.HasProperty("_SuctionResponse"))
                        {
                            material.SetFloat("_SuctionResponse", 1f);
                            material.enableInstancing = true;
                            EditorUtility.SetDirty(material);
                        }
                    }
                }
            }

            var drapeFur = AssetDatabase.LoadAssetAtPath<Material>(DrapeFurMaterialPath);
            if (drapeFur != null)
            {
                // Drape tufts are fanned strands over the cloth's shell fur; dense wisp balls read as petals at room distance.
                drapeFur.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/HairTuftCard.png"));
                drapeFur.SetFloat("_SuctionResponse", 1f);
                EditorUtility.SetDirty(drapeFur);
            }

            EditorUtility.SetDirty(config);
            TransparentMaterial("HairCarpet", Hex(0xD9A441));
            return config;
        }

        /// <summary>The shell fur over each pile's envelope (docs/specs/28-hair-at-scale.md rule 3.2): golden strands 0.07 of the model long, 240 to the model unit, combed down and curling.</summary>
        private static Material HairShellMaterial()
        {
            var path = $"{ArtFolder}/HairShell.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Golden/HairShell"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Golden/HairShell");
            material.SetColor("_RootColor", Hex(0x7A4C1E));
            material.SetColor("_TipColor", Hex(0xF4C67C));
            material.SetColor("_ShadeColor", Hex(0x9A5A26));
            material.SetColor("_TranslucencyColor", Hex(0xFFD58A));
            material.SetFloat("_ShellHeight", 0.07f);
            material.SetFloat("_Density", 240f);
            material.SetFloat("_Droop", 0.045f);
            material.SetFloat("_Curl", 0.6f);
            material.SetFloat("_WindStrength", 0.015f);
            material.SetFloat("_SuctionResponse", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A room's interior as a <c>HairRoomVolume</c>, in world coordinates, for the hair's room reveal (docs/specs/28-hair-at-scale.md rule 3.1.4).</summary>
        private static void RoomVolume(Transform parent, string roomId, Vector3 min, Vector3 max)
        {
            var go = new GameObject($"Volume-{roomId}");
            go.transform.SetParent(parent, false);
            go.AddComponent<Golden.Presentation.Hair.HairRoomVolume>().Configure(roomId, min, max);
            // The same box tells Goldie's story which room the player stands in (docs/specs/20-goldie-story.md).
            var authoring = new SerializedObject(go.AddComponent<Golden.Runtime.Architecture.RoomAuthoring>());
            authoring.FindProperty("roomId").stringValue = roomId;
            authoring.FindProperty("interiorMin").vector3Value = min;
            authoring.FindProperty("interiorMax").vector3Value = max;
            authoring.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The piles' simulated strands (docs/specs/28-hair-at-scale.md rule 3.3): the shell fur's root and tip colors, 1.6 mm at the root.</summary>
        private static Material HairStrandMaterial()
        {
            var path = $"{ArtFolder}/HairStrand.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Golden/HairStrand"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Golden/HairStrand");
            material.SetColor("_RootColor", Hex(0x7E4D1D));
            material.SetColor("_TipColor", Hex(0xE2A653));
            material.SetColor("_SheenColor", Hex(0xFFE7B8));
            material.SetColor("_ShadeColor", Hex(0x9A5A26));
            material.SetFloat("_Width", 0.0022f);
            material.SetFloat("_Sheen", 0.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The fur chunks torn from piles (docs/specs/28-hair-at-scale.md rule 3.4): the piles' own fur on the wisp card, lit by the particle color.</summary>
        private static Material HairChunkMaterial()
        {
            var path = $"{ArtFolder}/HairChunk.mat";
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Models/HairHeap/Materials/HairFur.mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = source != null ? new Material(source) : new Material(Shader.Find("Golden/CartoonFur"));
                AssetDatabase.CreateAsset(material, path);
            }
            else if (source != null)
            {
                material.CopyPropertiesFromMaterial(source);
            }

            material.SetFloat("_EdgeFade", 0f);
            material.SetFloat("_SuctionResponse", 0f);
            // Mesh particles draw instanced with the shader's procedural setup when instancing is on, which reads the field's buffer.
            material.enableInstancing = false;
            material.SetFloat("_WindStrength", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The five hair pile models and the most hair each shows (docs/specs/25-art-pipeline.md section 4.4).</summary>
        private static HairPileModel[] PileModels() => new[]
        {
            new HairPileModel(10f, Model("HairTuft")),
            new HairPileModel(50f, Model("HairClump")),
            new HairPileModel(100f, Model("HairMound")),
            new HairPileModel(250f, Model("HairHeap")),
            new HairPileModel(500f, Model("HairDrift")),
        };

        internal static Material TransparentMaterial(string name, Color color)
        {
            var material = LitMaterial(name, color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(material);
            return material;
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

        private static void EnsureCamera(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            if (roots.Any(go => go.name == "Main Camera" || go.name == "Player"))
            {
                return;
            }

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -8f), Quaternion.identity);
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        private static void EnsureInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Any(s => s.path == ScenePath))
            {
                return;
            }

            EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }

        internal static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = EnvironmentLayer;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = center;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        /// <summary>The ceilings, walls and lintels cast shadows, so daylight enters the rooms only through the windows (docs/specs/15-lighting.md rule 3.1.4).</summary>
        internal static void Shell(GameObject box) =>
            box.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;

        private const string DevToolsName = "DevTools";

        /// <summary>A root <c>DevTools</c> with <c>UIDocument</c> (<c>DevPanel.uxml</c>, sort order 20) and <c>DevPanel</c> pointed at the player and <c>GameRoot</c> (docs/specs/10-hud-and-devtools.md section 7).</summary>
        internal static void BuildDevTools(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == DevToolsName))
            {
                Object.DestroyImmediate(old);
            }

            var devRoot = new GameObject(DevToolsName);
            SceneManager.MoveGameObjectToScene(devRoot, scene);
            var document = devRoot.AddComponent<UnityEngine.UIElements.UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/DevPanel.uxml");
            document.sortingOrder = 20;
            var panel = devRoot.AddComponent<Golden.DevTools.Panel.DevPanel>();
            devRoot.AddComponent<Golden.DevTools.Overlays.ZoneLabels>();
            SetFields(devRoot.AddComponent<Golden.DevTools.Overlays.StateInspector>(), ("document", document));
            SetFields(devRoot.AddComponent<Golden.DevTools.Overlays.ServiceList>(), ("document", document));
            SetFields(devRoot.AddComponent<Golden.DevTools.Overlays.FpsOverlay>(), ("document", document));
            devRoot.AddComponent<Golden.DevTools.Overlays.PresentationToggle>();
            SetFields(devRoot.AddComponent<Golden.DevTools.Scenarios.ScenarioBoot>(), ("library", AssetDatabase.LoadAssetAtPath<Golden.DevTools.Scenarios.ScenarioLibrary>("Assets/DevTools/Scenarios/ScenarioLibrary.asset")));
            SetFields(devRoot.AddComponent<Golden.DevTools.Scenarios.BossBoot>(), ("panel", panel));
            var roots = scene.GetRootGameObjects();
            var player = roots.FirstOrDefault(go => go.name == "Player");
            var gameRoot = roots.Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            SetFields(
                panel,
                ("document", document),
                ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null),
                ("look", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerLook>() : null),
                ("root", gameRoot));
        }

        /// <summary>A root <c>PauseMenu</c> with <c>UIDocument</c> (sort order 20) and <c>PauseController</c> (docs/specs/02-player-controller.md rule 3.5.2).</summary>
        internal static void BuildPauseMenu(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == PauseMenuName))
            {
                Object.DestroyImmediate(old);
            }

            var menuRoot = new GameObject(PauseMenuName);
            SceneManager.MoveGameObjectToScene(menuRoot, scene);
            var document = menuRoot.AddComponent<UnityEngine.UIElements.UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/PauseMenu.uxml");
            document.sortingOrder = 20;
            var pause = menuRoot.AddComponent<Golden.Runtime.Player.PauseController>();
            var player = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Player");
            SetFields(pause, ("document", document), ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null));
        }

        /// <summary>Goldie's door in the north room's north wall (docs/specs/27-final-boss.md rule 7.1).</summary>
        public const string GoldieDoorId = "pg-door-goldie";

        /// <summary>
        /// The door table of docs/specs/13-doors.md section 5 and docs/specs/27-final-boss.md rule 7.1: id, name, the rooms it joins,
        /// blocking zone or null, required cleanliness, doorway center, slide direction.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Id, string Name, string From, string To, string? BlockedBy, float Required, Vector3 Center, float SlideDirection)[] DoorTable =
        {
            ("pg-door-west", "West Door", PlaygroundRoom, NorthRoom, null, 0f, new Vector3(-6f, 0f, 10.25f), -1f),
            ("pg-door-east", "East Door", PlaygroundRoom, NorthRoom, "pg-pile-06", 0f, new Vector3(6f, 0f, 10.25f), 1f),
            (GoldieDoorId, "Goldie's Door", NorthRoom, BossArenaBuilder.ArenaRoom, null, BossArenaBuilder.RequiredCleanliness, new Vector3(0f, 0f, 24.75f), -1f),
        };

        /// <summary>A root <c>Doors</c> holding <c>DoorRegistry</c> and one door per row of <see cref="DoorTable"/> (docs/specs/13-doors.md rule 7.4).</summary>
        private static void BuildDoors(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == DoorsName))
            {
                Object.DestroyImmediate(old);
            }

            var material = LitMaterial("Door", Hex(0x8D6E63));
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);

            var zonesRoot = scene.GetRootGameObjects().First(go => go.name == HairZonesName);
            var root = new GameObject(DoorsName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var registry = root.AddComponent<Golden.Runtime.Doors.DoorRegistry>();
            // The hair of a room shows once a door into it opens (docs/specs/28-hair-at-scale.md rule 3.1.4).
            root.AddComponent<Golden.Presentation.Hair.HairRevealer>();
            var authored = new List<Golden.Runtime.Doors.DoorAuthoring>();
            foreach (var row in DoorTable)
            {
                var door = new GameObject(row.Id) { layer = Golden.Runtime.Interaction.InteractionScanner.StationLayer };
                door.transform.SetParent(root.transform, false);
                door.transform.position = row.Center;

                var blocking = row.BlockedBy == null ? null : zonesRoot.transform.Find(row.BlockedBy).GetComponent<HairZoneAuthoring>();
                var authoring = door.AddComponent<Golden.Runtime.Doors.DoorAuthoring>();
                authoring.Configure(row.Id, row.Name, row.From, row.To, blocking, row.Required);
                authored.Add(authoring);

                var box = door.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.2f, 0f);
                box.size = new Vector3(1.4f, 2.4f, 0.5f);
                var station = door.AddComponent<Golden.Runtime.Doors.DoorStation>();
                station.Configure(authoring, box);

                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "Panel";
                panel.layer = door.layer;
                Object.DestroyImmediate(panel.GetComponent<Collider>());
                panel.transform.SetParent(door.transform, false);
                panel.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                panel.transform.localScale = new Vector3(1.4f, 2.4f, 0.1f);
                var renderer = panel.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                panel.AddComponent<Golden.Presentation.Doors.DoorView>().Configure(row.Id, panel.transform, row.SlideDirection);

                door.AddComponent<Golden.Runtime.Interaction.InteractableHighlight>().Configure(new Renderer[] { renderer });
                if (row.Required > 0f)
                {
                    // The sign hangs on the north room's side of the door, where the player reads it (rule 3.1.5).
                    BossArenaBuilder.BuildSign(door.transform, station, row.Id, Vector3.back, 0f);
                }
            }

            registry.SetDoors(authored.ToArray());

            var gameRoot = scene.GetRootGameObjects().Select(go => go.GetComponent<GameRoot>()).FirstOrDefault(r => r != null);
            if (gameRoot != null)
            {
                SetFields(gameRoot, ("doorRegistry", registry));
            }
        }

        /// <summary>The root object holding Goldie's passage, the arena and the boss components (docs/specs/27-final-boss.md section 7).</summary>
        public const string BossName = "Boss";

        /// <summary>The playground's boss configuration (docs/specs/27-final-boss.md section 5).</summary>
        public const string BossConfigPath = "Assets/Config/Levels/PlaygroundBoss.asset";

        private const string LevelPath = "Assets/Config/Playground/PlaygroundLevel.asset";

        /// <summary>The playground arena's center on its floor, 200 m below the level (rule 7.2).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 ArenaCenter = new Vector3(0f, -200f, 60f);

        /// <summary>The passage portal at the passage's far end, 3.75 m north of Goldie's door.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 PassagePortal = new Vector3(0f, 0f, 28.5f);

        /// <summary>The kick-out point in front of Goldie's door, facing north (rule 7.4).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 KickOutPoint = new Vector3(0f, 0f, 23.5f);

        /// <summary>The final shot's camera (rule 7.4).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 FinalShotPosition = new Vector3(0f, 1.7f, 0f);

        /// <summary>The pantry corner the final shot looks toward: the pantry's front at (1.5, 0, -9.3) (rule 7.4).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3 PantryCorner = new Vector3(1.5f, 0f, -9.3f);

        /// <summary>
        /// A root <c>Boss</c> holding Goldie's passage (3 m wide and 4 m long, north of her door, with the portal at its end), the arena at
        /// (0, -200, 60) with its entrance on its south wall, and the boss components; writes <c>PlaygroundBoss.asset</c> and assigns it
        /// to the playground level, with the room <c>goldies-room</c> (docs/specs/27-final-boss.md section 7).
        /// </summary>
        private static void BuildBoss(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == BossName))
            {
                Object.DestroyImmediate(old);
            }

            var boss = new GameObject(BossName);
            SceneManager.MoveGameObjectToScene(boss, scene);
            BuildPassage(boss.transform);
            var arena = BossArenaBuilder.Build(scene, boss.transform, PassagePortal, ArenaCenter);
            BossArenaBuilder.BuildSystems(scene, boss.transform, arena);

            var look = PantryCorner - FinalShotPosition;
            look.y = 0f;
            var finalBed = FinalShotPosition + (look.normalized * 3f);
            finalBed.y = 0f;
            var level = AssetDatabase.LoadAssetAtPath<Golden.Config.LevelConfig>(LevelPath);
            if (level == null)
            {
                throw new FileNotFoundException($"{LevelPath} is missing", LevelPath);
            }

            BossArenaBuilder.WriteBossConfig(BossConfigPath, level, GoldieDoorId, arena, KickOutPoint, 0f, FinalShotPosition, finalBed);
        }

        /// <summary>
        /// Goldie's passage north of her door (rule 3.2.1): inside x -1.5 to 1.5 and z 25 to 29, 4 m high, with a floor from the doorway (z 24.75), a ceiling, two side
        /// walls, a dark end wall and a small warm light; the portal stands in its last meter.
        /// </summary>
        private static void BuildPassage(Transform boss)
        {
            var wall = LitMaterial("Wall", Hex(0xB5B5B5));
            var dark = LitMaterial("Letter", Hex(0x303030));
            var passage = new GameObject("Passage") { layer = EnvironmentLayer };
            passage.transform.SetParent(boss, false);
            Box(passage.transform, "PassageFloor", new Vector3(0f, -0.25f, 27f), new Vector3(4f, 0.5f, 4.5f), wall);
            Box(passage.transform, "PassageCeiling", new Vector3(0f, 4.25f, 27.125f), new Vector3(4f, 0.5f, 4.25f), wall);
            Box(passage.transform, "PassageWallWest", new Vector3(-1.75f, 2f, 27.125f), new Vector3(0.5f, 4f, 4.25f), wall);
            Box(passage.transform, "PassageWallEast", new Vector3(1.75f, 2f, 27.125f), new Vector3(0.5f, 4f, 4.25f), wall);
            Box(passage.transform, "PassageEnd", new Vector3(0f, 2f, 29.25f), new Vector3(4f, 4f, 0.5f), dark);
            // The passage casts no shadow: it stands in the sun's path to the north room's north-east window, and it has its own lamp.
            foreach (var renderer in passage.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var lamp = Fixture(passage.transform, "PassageLight", new Vector3(0f, 3.6f, 26.5f));
            AddLight(lamp, Vector3.zero, LightType.Point, 5f, 1.5f, LightShadows.None);
        }

        /// <summary><c>GridNorth.mat</c>: <c>Grid.mat</c>'s texture tiled (21, 14) for the north room's floor.</summary>
        private static Material GridNorthMaterial(Material grid)
        {
            var material = LitMaterial("GridNorth", Color.white);
            material.SetTexture("_BaseMap", grid.GetTexture("_BaseMap"));
            material.SetTextureScale("_BaseMap", new Vector2(21f, 14f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary><c>Glass.mat</c>: URP Lit, transparent, <c>#DDEEFF</c> at alpha 0.12, smoothness 0.95 (rule 3.2.2).</summary>
        internal static Material GlassMaterial()
        {
            var color = Hex(0xDDEEFF);
            color.a = 0.12f;
            var material = TransparentMaterial("Glass", color);
            material.SetFloat("_Smoothness", 0.95f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary><c>Frame.mat</c>: URP Lit <c>#ECECEC</c> for window frames (rule 3.2.3) and the fixtures' bodies.</summary>
        internal static Material FrameMaterial() => LitMaterial("Frame", Hex(0xECECEC));

        /// <summary><c>Sky.mat</c>: <c>Skybox/Procedural</c>, high-quality sun disc, sun size 0.04, atmosphere thickness 0.9, exposure 1.2 (rule 3.1.2).</summary>
        private static Material SkyMaterial()
        {
            var path = $"{ArtFolder}/Sky.mat";
            Directory.CreateDirectory(ArtFolder);
            var shader = Shader.Find("Skybox/Procedural");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            // _SunDisk is a KeywordEnum (None, Simple, High Quality): 2 and its keyword select High Quality.
            material.SetFloat("_SunDisk", 2f);
            material.DisableKeyword("_SUNDISK_NONE");
            material.DisableKeyword("_SUNDISK_SIMPLE");
            material.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            material.SetFloat("_SunSize", 0.04f);
            material.SetFloat("_AtmosphereThickness", 0.9f);
            material.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// The three walls with windows (docs/specs/15-lighting.md rule 3.2): each wall keeps its name and outer extents as an empty
        /// parent under <c>Room</c> holding boxes that cover the wall except its openings, and one window per opening.
        /// Every window has the same height: center y 1.75, height 1.6, so the opening runs y 0.95 to 2.55 (1.75 -/+ 0.8);
        /// the sill under it runs y 0 to 0.95 (center 0.475, height 0.95) and the header over it y 2.55 to 4 (center 3.275, height 1.45).
        /// </summary>
        private static void BuildWindows(Transform room, Material wall)
        {
            var glass = GlassMaterial();
            var frame = FrameMaterial();

            // WallWest: was center (-15.25, 2, 0), size (0.5, 4, 21), so it runs z -10.5 to 10.5.
            // WindowWestSouth z -4 -/+ 1.0 = -5 to -3; WindowWestNorth z 4 -/+ 1.0 = 3 to 5.
            // Full-height piers: z -10.5 to -5 (center -7.75, length 5.5); -3 to 3 (center 0, length 6); 5 to 10.5 (center 7.75, length 5.5).
            // Check: 5.5 + 2 + 6 + 2 + 5.5 = 21.
            var west = WallParent(room, "WallWest");
            Shell(Box(west, "WallWestSouth", new Vector3(-15.25f, 2f, -7.75f), new Vector3(0.5f, 4f, 5.5f), wall));
            Shell(Box(west, "WallWestMiddle", new Vector3(-15.25f, 2f, 0f), new Vector3(0.5f, 4f, 6f), wall));
            Shell(Box(west, "WallWestNorth", new Vector3(-15.25f, 2f, 7.75f), new Vector3(0.5f, 4f, 5.5f), wall));
            Shell(Box(west, "WallWestSillSouth", new Vector3(-15.25f, 0.475f, -4f), new Vector3(0.5f, 0.95f, 2f), wall));
            Shell(Box(west, "WallWestHeaderSouth", new Vector3(-15.25f, 3.275f, -4f), new Vector3(0.5f, 1.45f, 2f), wall));
            Shell(Box(west, "WallWestSillNorth", new Vector3(-15.25f, 0.475f, 4f), new Vector3(0.5f, 0.95f, 2f), wall));
            Shell(Box(west, "WallWestHeaderNorth", new Vector3(-15.25f, 3.275f, 4f), new Vector3(0.5f, 1.45f, 2f), wall));
            Window(west, "WindowWestSouth", new Vector3(-15.25f, 1.75f, -4f), 2.0f, 1.6f, AlongZ, glass, frame);
            Window(west, "WindowWestNorth", new Vector3(-15.25f, 1.75f, 4f), 2.0f, 1.6f, AlongZ, glass, frame);

            // NorthWallNorth: was center (0, 2, 24.75), size (21, 4, 0.5), so it runs x -10.5 to 10.5.
            // WindowNorthWest x -5 -/+ 1.2 = -6.2 to -3.8; WindowNorthEast x 5 -/+ 1.2 = 3.8 to 6.2.
            // Full-height piers: x -10.5 to -6.2 (center -8.35, length 4.3); -3.8 to 3.8 (center 0, length 7.6); 6.2 to 10.5 (center 8.35, length 4.3).
            // Check: 4.3 + 2.4 + 7.6 + 2.4 + 4.3 = 21.
            var north = WallParent(room, "NorthWallNorth");
            Shell(Box(north, "NorthWallNorthWest", new Vector3(-8.35f, 2f, 24.75f), new Vector3(4.3f, 4f, 0.5f), wall));
            // Goldie's door (docs/specs/27-final-boss.md rule 7.1) splits the middle pier around a doorway 1.4 m wide and 2.4 m high at x 0:
            // x -3.8 to -0.7 (center -2.25, length 3.1) and 0.7 to 3.8 (center 2.25, length 3.1), and a lintel from y 2.4 to 4 over it.
            Shell(Box(north, "NorthWallNorthMiddleWest", new Vector3(-2.25f, 2f, 24.75f), new Vector3(3.1f, 4f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthMiddleEast", new Vector3(2.25f, 2f, 24.75f), new Vector3(3.1f, 4f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthLintel", new Vector3(0f, 3.2f, 24.75f), new Vector3(1.4f, 1.6f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthEast", new Vector3(8.35f, 2f, 24.75f), new Vector3(4.3f, 4f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthSillWest", new Vector3(-5f, 0.475f, 24.75f), new Vector3(2.4f, 0.95f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthHeaderWest", new Vector3(-5f, 3.275f, 24.75f), new Vector3(2.4f, 1.45f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthSillEast", new Vector3(5f, 0.475f, 24.75f), new Vector3(2.4f, 0.95f, 0.5f), wall));
            Shell(Box(north, "NorthWallNorthHeaderEast", new Vector3(5f, 3.275f, 24.75f), new Vector3(2.4f, 1.45f, 0.5f), wall));
            Window(north, "WindowNorthWest", new Vector3(-5f, 1.75f, 24.75f), 2.4f, 1.6f, AlongX, glass, frame);
            Window(north, "WindowNorthEast", new Vector3(5f, 1.75f, 24.75f), 2.4f, 1.6f, AlongX, glass, frame);

            // NorthWallWest: was center (-10.25, 2, 17.5), size (0.5, 4, 14.5), so it runs z 10.25 to 24.75.
            // WindowNorthRoomWest z 17.5 -/+ 1.0 = 16.5 to 18.5.
            // Full-height piers: z 10.25 to 16.5 (center 13.375, length 6.25); 18.5 to 24.75 (center 21.625, length 6.25).
            // Check: 6.25 + 2 + 6.25 = 14.5.
            var northWest = WallParent(room, "NorthWallWest");
            Shell(Box(northWest, "NorthWallWestSouth", new Vector3(-10.25f, 2f, 13.375f), new Vector3(0.5f, 4f, 6.25f), wall));
            Shell(Box(northWest, "NorthWallWestNorth", new Vector3(-10.25f, 2f, 21.625f), new Vector3(0.5f, 4f, 6.25f), wall));
            Shell(Box(northWest, "NorthWallWestSill", new Vector3(-10.25f, 0.475f, 17.5f), new Vector3(0.5f, 0.95f, 2f), wall));
            Shell(Box(northWest, "NorthWallWestHeader", new Vector3(-10.25f, 3.275f, 17.5f), new Vector3(0.5f, 1.45f, 2f), wall));
            Window(northWest, "WindowNorthRoomWest", new Vector3(-10.25f, 1.75f, 17.5f), 2.0f, 1.6f, AlongZ, glass, frame);
        }

        /// <summary>An empty parent at the origin on layer Environment, so its boxes' local positions are world positions.</summary>
        private static Transform WallParent(Transform room, string name)
        {
            var parent = new GameObject(name) { layer = EnvironmentLayer };
            parent.transform.SetParent(room, false);
            return parent.transform;
        }

        /// <summary>
        /// The house's window stop (docs/specs/23-house-graybox.md rule 3.4.4): a child <c>Opening</c> holding only a BoxCollider on
        /// layer Environment that fills the window's opening through the wall's depth, so nothing walks, jumps or falls through glass.
        /// </summary>
        internal static void WindowStop(Transform window, float width, float height)
        {
            var opening = new GameObject("Opening") { layer = EnvironmentLayer };
            opening.transform.SetParent(window, false);
            opening.AddComponent<BoxCollider>().size = new Vector3(width, height, HouseWallThickness);
        }

        /// <summary>
        /// One window (rule 3.2): a root at the opening's center turned <paramref name="yaw"/> so local x runs along the wall, holding
        /// <c>Opening</c> (a BoxCollider only, wall-deep, on layer Environment, so nothing walks or jumps through), <c>Pane</c>
        /// (Glass.mat, 0.01 m, no collider, no shadow), and four 0.06 m frame bars and a center mullion (Frame.mat, no colliders, casting).
        /// </summary>
        private static void Window(Transform wall, string name, Vector3 center, float width, float height, float yaw, Material glass, Material frame)
        {
            var window = new GameObject(name) { layer = EnvironmentLayer };
            window.transform.SetParent(wall, false);
            window.transform.localPosition = center;
            window.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var opening = new GameObject("Opening") { layer = EnvironmentLayer };
            opening.transform.SetParent(window.transform, false);
            opening.AddComponent<BoxCollider>().size = new Vector3(width, height, WallThickness);

            Part(PrimitiveType.Cube, "Pane", window.transform, Vector3.zero, new Vector3(width, height, PaneDepth), glass).shadowCastingMode = ShadowCastingMode.Off;

            // The bars sit inside the opening's edge: their outer faces lie on the opening's sides.
            var halfBar = FrameBar / 2f;
            Part(PrimitiveType.Cube, "FrameTop", window.transform, new Vector3(0f, (height / 2f) - halfBar, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Part(PrimitiveType.Cube, "FrameBottom", window.transform, new Vector3(0f, halfBar - (height / 2f), 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Part(PrimitiveType.Cube, "FrameLeft", window.transform, new Vector3(halfBar - (width / 2f), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Part(PrimitiveType.Cube, "FrameRight", window.transform, new Vector3((width / 2f) - halfBar, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Part(PrimitiveType.Cube, "Mullion", window.transform, Vector3.zero, new Vector3(FrameBar, height - (2f * FrameBar), FrameDepth), frame);
        }

        /// <summary>
        /// A root <c>Lighting</c> holding <c>Sun</c> (rule 3.1.1) and <c>Volume</c> (rule 3.4.3); sets the skybox, the sun, the ambient
        /// gradient and skybox reflections (rules 3.1.2 and 3.1.3). Every value is set here once; nothing changes it at runtime.
        /// </summary>
        internal static GameObject BuildSun(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == LightingName))
            {
                Object.DestroyImmediate(old);
            }

            var lighting = new GameObject(LightingName);
            SceneManager.MoveGameObjectToScene(lighting, scene);

            // The sun stands in the north-west, 32 degrees up, so its light travels south-east through the west and north windows.
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(lighting.transform, false);
            sunObject.transform.rotation = Quaternion.Euler(32f, 135f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex(0xFFF1D6);
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.lightmapBakeType = LightmapBakeType.Realtime;

            RenderSettings.skybox = SkyMaterial();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex(0x5A6E85);
            RenderSettings.ambientEquatorColor = Hex(0x4A4740);
            RenderSettings.ambientGroundColor = Hex(0x2B2620);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            DynamicGI.UpdateEnvironment();

            BuildVolume(lighting.transform);
            EnablePostProcessing();
            return lighting;
        }

        /// <summary>A global <c>Volume</c> using <c>PlaygroundVolume.asset</c>: ACES tonemapping, bloom threshold 1.1 intensity 0.4, post-exposure 0.2 (rule 3.4.3).</summary>
        private static void BuildVolume(Transform lighting)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            VolumeOverride<UnityEngine.Rendering.Universal.Tonemapping>(profile).mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
            var bloom = VolumeOverride<UnityEngine.Rendering.Universal.Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.4f);
            VolumeOverride<UnityEngine.Rendering.Universal.ColorAdjustments>(profile).postExposure.Override(0.2f);
            EditorUtility.SetDirty(profile);

            var volumeObject = new GameObject("Volume");
            volumeObject.transform.SetParent(lighting, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
        }

        /// <summary>The profile's <typeparamref name="T"/>, added and stored inside the profile asset when missing, and active.</summary>
        private static T VolumeOverride<T>(VolumeProfile profile)
            where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var component))
            {
                component = profile.Add<T>(false);
                component.name = typeof(T).Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        /// <summary>
        /// Turns on post-processing for the player's camera in <c>Player.prefab</c>; without it URP ignores every Volume. The camera has
        /// no UniversalAdditionalCameraData yet, and GetUniversalAdditionalCameraData adds it.
        /// </summary>
        private static void EnablePostProcessing()
        {
            var contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var camera = contents.GetComponentInChildren<Camera>(true);
                UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
                PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>
        /// The indoor lights of rule 3.3 under <paramref name="lighting"/>: six downlights, the ceiling fan, the chandelier, the floor lamp
        /// beside the couch and the table lamp on the dresser. Each fixture is a root at its table position holding collider-less parts
        /// and a child <c>Light</c>; lit parts use <c>Emissive.mat</c> and cast no shadow, so a light inside them is not blocked.
        /// </summary>
        private static void BuildLights(Transform lighting)
        {
            var emissive = EmissiveMaterial();
            var body = FrameMaterial();

            // Downlight01 to Downlight06: z -5 row x -8, 0, 8, then z 5 row; a 0.2 m trim disc from y 3.98 to the ceiling at 4.0.
            var index = 1;
            foreach (var z in new[] { -5f, 5f })
            {
                foreach (var x in new[] { -8f, 0f, 8f })
                {
                    var downlight = Fixture(lighting, $"Downlight{index++:00}", new Vector3(x, 3.98f, z));
                    Glow(Part(PrimitiveType.Cylinder, "Trim", downlight, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.01f, 0.2f), emissive));
                    var spot = AddLight(downlight, Vector3.zero, LightType.Spot, 6f, 4f, LightShadows.None);
                    spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    spot.spotAngle = 100f;
                    spot.innerSpotAngle = 60f;
                }
            }

            // CeilingFan at (0, 3.55, 0): a 0.3 by 0.12 m housing (y 3.49 to 3.61), a downrod from 3.61 to the ceiling at 4.0
            // (0.39 m, center 0.06 + 0.195 = 0.255 above the root), four 0.6 m blades from radius 0.15 to 0.75 (center 0.45),
            // and a 0.2 m bowl under the housing (center 0.06 + 0.1 = 0.16 below the root) with the light at its center.
            var fan = Fixture(lighting, "CeilingFan", new Vector3(0f, 3.55f, 0f));
            Part(PrimitiveType.Cylinder, "Housing", fan, Vector3.zero, new Vector3(0.3f, 0.06f, 0.3f), body);
            Part(PrimitiveType.Cylinder, "Downrod", fan, new Vector3(0f, 0.255f, 0f), new Vector3(0.03f, 0.195f, 0.03f), body);
            for (var i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0f, 90f * i, 0f);
                var blade = Part(PrimitiveType.Cube, $"Blade{i + 1}", fan, turn * new Vector3(0.45f, 0f, 0f), new Vector3(0.6f, 0.02f, 0.12f), body);
                blade.transform.localRotation = turn;
            }

            Glow(Part(PrimitiveType.Sphere, "Bowl", fan, new Vector3(0f, -0.16f, 0f), new Vector3(0.2f, 0.2f, 0.2f), emissive));
            AddLight(fan, new Vector3(0f, -0.16f, 0f), LightType.Point, 9f, 3f, LightShadows.Soft);

            // Chandelier at (0, 3.2, 17.5): a 0.8 m rod up to the ceiling at 4.0 (center 0.4), a 0.6 m ring of twelve
            // 0.16 m segments at radius 0.3 (chord 2 x 0.3 x sin 15 = 0.155), six spokes from the rod to the ring, and six
            // 0.05 m bulbs on 0.06 m arms standing on the ring between the spokes. The light hangs 0.08 m under the hub.
            var chandelier = Fixture(lighting, "Chandelier", new Vector3(0f, 3.2f, 17.5f));
            Part(PrimitiveType.Cylinder, "Rod", chandelier, new Vector3(0f, 0.4f, 0f), new Vector3(0.02f, 0.4f, 0.02f), body);
            for (var i = 0; i < 12; i++)
            {
                var turn = Quaternion.Euler(0f, 30f * i, 0f);
                var segment = Part(PrimitiveType.Cube, $"Ring{i + 1}", chandelier, turn * new Vector3(0f, 0f, 0.3f), new Vector3(0.16f, 0.025f, 0.025f), body);
                segment.transform.localRotation = turn;
            }

            for (var i = 0; i < 6; i++)
            {
                var spokeTurn = Quaternion.Euler(0f, 60f * i, 0f);
                var spoke = Part(PrimitiveType.Cube, $"Spoke{i + 1}", chandelier, spokeTurn * new Vector3(0f, 0f, 0.15f), new Vector3(0.015f, 0.015f, 0.3f), body);
                spoke.transform.localRotation = spokeTurn;

                // Ring top at 0.0125; arm 0.0125 to 0.0725 (center 0.0425); bulb center 0.0725 + 0.025 = 0.0975.
                var bulbTurn = Quaternion.Euler(0f, (60f * i) + 30f, 0f);
                Part(PrimitiveType.Cube, $"Arm{i + 1}", chandelier, (bulbTurn * new Vector3(0f, 0f, 0.3f)) + new Vector3(0f, 0.0425f, 0f), new Vector3(0.015f, 0.06f, 0.015f), body);
                Glow(Part(PrimitiveType.Sphere, $"Bulb{i + 1}", chandelier, (bulbTurn * new Vector3(0f, 0f, 0.3f)) + new Vector3(0f, 0.0975f, 0f), new Vector3(0.05f, 0.05f, 0.05f), emissive));
            }

            AddLight(chandelier, new Vector3(0f, -0.08f, 0f), LightType.Point, 10f, 3.5f, LightShadows.Soft);

            // FloorLamp at (-3.7, 0, 23.9), east of the couch (x -7.1 to -4.9): a 0.3 m base disc (y 0 to 0.03), a 1.5 m pole
            // (y 0 to 1.5, center 0.75), a 0.35 m shade from y 1.3 to 1.6 (center 1.45), the light at y 1.4 inside the shade.
            var floorLamp = Fixture(lighting, "FloorLamp", new Vector3(-3.7f, 0f, 23.9f));
            Part(PrimitiveType.Cylinder, "Base", floorLamp, new Vector3(0f, 0.015f, 0f), new Vector3(0.3f, 0.015f, 0.3f), body);
            Part(PrimitiveType.Cylinder, "Pole", floorLamp, new Vector3(0f, 0.75f, 0f), new Vector3(0.03f, 0.75f, 0.03f), body);
            Glow(Part(PrimitiveType.Cylinder, "Shade", floorLamp, new Vector3(0f, 1.45f, 0f), new Vector3(0.35f, 0.15f, 0.35f), emissive));
            AddLight(floorLamp, new Vector3(0f, 1.4f, 0f), LightType.Point, 4f, 1.6f, LightShadows.None);

            // TableLamp on the dresser's top at (9.75, 1.0, 19): a 0.3 m base (y 1.0 to 1.3, center 0.15 above the root), a
            // 0.25 m shade from y 1.3 to 1.5 (center 0.4), the light at y 1.35 (0.35 above the root) inside the shade.
            var tableLamp = Fixture(lighting, "TableLamp", new Vector3(9.75f, 1.0f, 19f));
            Part(PrimitiveType.Cylinder, "Base", tableLamp, new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.15f, 0.12f), body);
            Glow(Part(PrimitiveType.Cylinder, "Shade", tableLamp, new Vector3(0f, 0.4f, 0f), new Vector3(0.25f, 0.1f, 0.25f), emissive));
            AddLight(tableLamp, new Vector3(0f, 0.35f, 0f), LightType.Point, 3.5f, 1.2f, LightShadows.None);
        }

        /// <summary>An empty fixture root under <paramref name="lighting"/> at <paramref name="position"/>.</summary>
        internal static Transform Fixture(Transform lighting, string name, Vector3 position)
        {
            var fixture = new GameObject(name);
            fixture.transform.SetParent(lighting, false);
            fixture.transform.localPosition = position;
            return fixture.transform;
        }

        /// <summary>A child <c>Light</c> in warm white <c>#FFD9A8</c>, realtime, set here once (rule 3.3).</summary>
        internal static Light AddLight(Transform fixture, Vector3 localPosition, LightType type, float range, float intensity, LightShadows shadows)
        {
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(fixture, false);
            lightObject.transform.localPosition = localPosition;
            var light = lightObject.AddComponent<Light>();
            light.type = type;
            light.color = Hex(0xFFD9A8);
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = 1f;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return light;
        }

        /// <summary>A lit part glows and casts no shadow, so the light inside it reaches the room.</summary>
        internal static void Glow(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.Off;

        /// <summary><c>Emissive.mat</c>: URP Lit with emission <c>#FFE2B8</c> at HDR intensity 2, that is the color times 2^2 (rule 3.3).</summary>
        internal static Material EmissiveMaterial()
        {
            var material = LitMaterial("Emissive", Hex(0xFFE2B8));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Hex(0xFFE2B8) * Mathf.Pow(2f, 2f));
            // URP keeps _EMISSION on only while the material's emission mode is realtime direct; with None it turns the keyword off on
            // every reimport, and the fixtures stop glowing.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Places a letter facing into the room; `yaw` turns letter space so +x is the viewer's right.</summary>
        private static void Letter(Transform parent, string letter, Vector3 innerFace, float yaw, Material material)
        {
            var root = new GameObject("Letter" + letter);
            root.layer = EnvironmentLayer;
            root.transform.SetParent(parent, false);
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localPosition = innerFace - (rotation * Vector3.forward * LetterOffset) + (Vector3.up * LetterCenterHeight);
            root.transform.localRotation = rotation;

            var index = 0;
            foreach (var bar in Bars(letter))
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = $"Bar{index++}";
                piece.layer = EnvironmentLayer;
                Object.DestroyImmediate(piece.GetComponent<BoxCollider>());
                piece.transform.SetParent(root.transform, false);
                piece.transform.localPosition = new Vector3(bar.Center.x, bar.Center.y, 0f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, bar.Angle);
                piece.transform.localScale = new Vector3(bar.Size.x, bar.Size.y, LetterDepth);
                piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        private static Bar[] Bars(string letter)
        {
            const float h = LetterHeight;
            const float w = LetterWidth;
            const float side = (w - Stroke) / 2f;
            const float top = (h - Stroke) / 2f;
            switch (letter)
            {
                case "N":
                    var diagonal = Mathf.Sqrt((2f * side * 2f * side) + (2f * top * 2f * top));
                    var angle = Mathf.Atan2(2f * top, 2f * side) * Mathf.Rad2Deg;
                    return new[]
                    {
                        new Bar(-side, 0f, Stroke, h),
                        new Bar(side, 0f, Stroke, h),
                        new Bar(0f, 0f, diagonal, Stroke, -angle),
                    };
                case "E":
                    return new[]
                    {
                        new Bar(-side, 0f, Stroke, h),
                        new Bar(0f, top, w, Stroke),
                        new Bar(-0.05f, 0f, w - 0.1f, Stroke),
                        new Bar(0f, -top, w, Stroke),
                    };
                case "S":
                    return new[]
                    {
                        new Bar(0f, top, w, Stroke),
                        new Bar(-side, top / 2f, Stroke, top),
                        new Bar(0f, 0f, w, Stroke),
                        new Bar(side, -top / 2f, Stroke, top),
                        new Bar(0f, -top, w, Stroke),
                    };
                default:
                    var half = Mathf.Sqrt((side * side) + (top * top));
                    var slope = Mathf.Atan2(top, side) * Mathf.Rad2Deg;
                    return new[]
                    {
                        new Bar(-side, 0f, Stroke, h),
                        new Bar(side, 0f, Stroke, h),
                        new Bar(-side / 2f, -top / 2f, half, Stroke, slope),
                        new Bar(side / 2f, -top / 2f, half, Stroke, -slope),
                    };
            }
        }

        internal static Material GridMaterial()
        {
            var texturePath = $"{ArtFolder}/Grid.png";
            Directory.CreateDirectory(ArtFolder);
            var texture = new Texture2D(GridSize, GridSize, TextureFormat.RGBA32, false);
            var background = Hex(0x8A8A8A);
            var line = Hex(0x5A5A5A);
            for (var y = 0; y < GridSize; y++)
            {
                for (var x = 0; x < GridSize; x++)
                {
                    var onLine = x % GridSpacing < GridLine || y % GridSpacing < GridLine;
                    texture.SetPixel(x, y, onLine ? line : background);
                }
            }

            File.WriteAllBytes(texturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();

            var material = LitMaterial("Grid", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetTextureScale("_BaseMap", new Vector2(31f, 21f));
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material LitMaterial(string name, Color color)
        {
            var path = $"{ArtFolder}/{name}.mat";
            Directory.CreateDirectory(ArtFolder);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Color Hex(int rgb) =>
            new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 0xFF);
    }
}
