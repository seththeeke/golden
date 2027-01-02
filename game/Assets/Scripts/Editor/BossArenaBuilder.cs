using System.Collections.Generic;
using System.Linq;
using Golden.Presentation.Boss;
using Golden.Runtime.Boss;
using Golden.Runtime.Doors;
using Golden.Runtime.Interaction;
using Golden.Runtime.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Golden.Editor
{
    /// <summary>
    /// Builds Goldie's room (docs/specs/27-final-boss.md rule 3.2 and section 7): the barn 50 by 50 m inside with its straw floor, plank
    /// walls, gable roof, rafters, gable windows, dog flap and fixed lights; the dog bed; the entrance and its vestibule with the exit
    /// portal; the passage portal; the gate; Goldie's view and the storm cloud. <see cref="BuildSystems"/> adds the scene's boss
    /// components, and <see cref="BuildSign"/> hangs Goldie's sign on her door. The playground and the house share it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BossArenaBuilder
    {
        /// <summary>The arena root's name under the parent.</summary>
        public const string ArenaName = "Arena";

        /// <summary>The object holding the boss components under the parent.</summary>
        public const string SystemsName = "BossSystems";

        /// <summary>Half the arena's inside width (rule 3.2.2).</summary>
        public const float HalfWidth = 25f;

        /// <summary>The walls' height (rule 3.2.2).</summary>
        public const float WallHeight = 8f;

        /// <summary>The roof ridge's height above the floor (rule 3.2.2).</summary>
        public const float RidgeHeight = 20f;

        /// <summary>The dog bed's size: 8 m along x, 6 m along z, 1.2 m high (rule 3.2.4).</summary>
        public static Vector3 BedSize => new Vector3(8f, 1.2f, 6f);

        private const float Wall = 0.5f;
        private const float RafterSpacing = 5f;
        private const float RafterDepth = 0.3f;
        private const float RafterHeight = 0.4f;
        private const float RoofThickness = 0.3f;
        private const float RoofOverhang = 0.6f;
        private const int GableStrips = 6;
        private const float EntranceWidth = 3f;
        private const float EntranceHeight = 4f;
        private const float FlapWidth = 2f;
        private const float FlapHeight = 1.5f;
        private const float VestibuleDepth = 4f;
        private const float VestibuleHeight = 4f;
        private const float WindowWidth = 3f;
        private const float WindowHeight = 2f;
        private const float WindowBottom = 14f;
        private const float PortalDepth = 1f;
        private const float PortalHeight = 3f;
        private const float SpawnInset = 3f;
        private const float ReturnDistance = 2f;
        private const int IgnoreRaycastLayer = 2;

        /// <summary>What <see cref="Build"/> made, for the wiring that follows.</summary>
        public sealed class BossArena
        {
            internal BossArena(Transform root, Transform entrance, Transform passageReturn, ArenaPortal passagePortal, ArenaPortal exitPortal, GameObject gate, DogBedStation bed, CapsuleCollider cloudBlocker, Vector3 inward)
            {
                Root = root;
                Entrance = entrance;
                PassageReturn = passageReturn;
                PassagePortal = passagePortal;
                ExitPortal = exitPortal;
                Gate = gate;
                Bed = bed;
                CloudBlocker = cloudBlocker;
                Inward = inward;
            }

            /// <summary>The arena's root, at its center on the floor.</summary>
            public Transform Root { get; }

            /// <summary>Where the passage portal puts the player: inside the entrance, facing the bed.</summary>
            public Transform Entrance { get; }

            /// <summary>Where the exit portal puts the player: in the passage, facing Goldie's door.</summary>
            public Transform PassageReturn { get; }

            /// <summary>The portal at the passage's end.</summary>
            public ArenaPortal PassagePortal { get; }

            /// <summary>The portal in the entrance's vestibule.</summary>
            public ArenaPortal ExitPortal { get; }

            /// <summary>The gate in the entrance, shut while an attempt runs.</summary>
            public GameObject Gate { get; }

            /// <summary>The dog bed's station.</summary>
            public DogBedStation Bed { get; }

            /// <summary>The storm cloud's blocking cylinder, disabled until the storm.</summary>
            public CapsuleCollider CloudBlocker { get; }

            /// <summary>The direction from the passage into the arena, along one axis.</summary>
            public Vector3 Inward { get; }

            /// <summary>The dog flap's floor point, just inside the wall opposite the entrance.</summary>
            public Vector3 DogFlap => Root.position + (Inward * (HalfWidth - 1f));
        }

        /// <summary>
        /// Builds the arena centered on <paramref name="arenaCenter"/> (the floor's center) under <paramref name="parent"/>, with its entrance on
        /// the wall that faces <paramref name="entrancePortal"/>, the passage portal at <paramref name="entrancePortal"/> and the exit portal
        /// in a vestibule behind the entrance.
        /// </summary>
        public static BossArena Build(Scene scene, Transform parent, Vector3 entrancePortal, Vector3 arenaCenter)
        {
            var existing = parent.Find(ArenaName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var straw = PlaygroundBuilder.LitMaterial("Straw", PlaygroundBuilder.Hex(0xD8B45A));
            var plank = PlaygroundBuilder.LitMaterial("BarnPlank", PlaygroundBuilder.Hex(0x8B5A2B));
            var rafter = PlaygroundBuilder.LitMaterial("BarnRafter", PlaygroundBuilder.Hex(0x4E3220));
            var bedMaterial = PlaygroundBuilder.LitMaterial("DogBed", PlaygroundBuilder.Hex(0xA63D40));
            var dark = PlaygroundBuilder.LitMaterial("Letter", PlaygroundBuilder.Hex(0x303030));

            var root = new GameObject(ArenaName) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(parent, false);
            root.transform.position = arenaCenter;
            var arena = root.transform;

            var flat = arenaCenter - entrancePortal;
            flat.y = 0f;
            var inward = Mathf.Abs(flat.x) > Mathf.Abs(flat.z) ? new Vector3(Mathf.Sign(flat.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(flat.z));
            var entranceSide = -inward;

            var span = (2f * HalfWidth) + (2f * Wall);
            Shadowed(PlaygroundBuilder.Box(arena, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(span, 0.5f, span), straw));
            foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                var name = "Wall" + SideName(side);
                if (side == entranceSide)
                {
                    WallWithOpening(arena, name, side, EntranceWidth, EntranceHeight, plank);
                }
                else if (side == inward)
                {
                    WallWithOpening(arena, name, side, FlapWidth, FlapHeight, plank);
                }
                else
                {
                    Shadowed(PlaygroundBuilder.Box(arena, name, (side * (HalfWidth + (Wall / 2f))) + (Vector3.up * (WallHeight / 2f)), Size(side, span, WallHeight, Wall), plank));
                }
            }

            BuildGables(arena, plank, dark);
            BuildRoof(arena, plank, rafter);
            BuildFlap(arena, inward, rafter);
            BuildLights(arena);

            var bed = BuildBed(arena, bedMaterial);
            BuildVestibule(arena, entranceSide, plank, dark);

            var gate = PlaygroundBuilder.Box(arena, "GateEntrance", (entranceSide * (HalfWidth + (Wall / 2f))) + (Vector3.up * (EntranceHeight / 2f)), Size(entranceSide, EntranceWidth, EntranceHeight, Wall * 0.6f), plank);
            Shadowed(gate);
            gate.SetActive(false);

            var entrance = Marker(arena, "ArenaEntrance", arenaCenter + (entranceSide * (HalfWidth - SpawnInset)), Yaw(inward));
            var passageReturn = Marker(arena, "PassageReturn", entrancePortal - (inward * ReturnDistance), Yaw(-inward));

            var exitPortal = Portal(arena, "ExitPortal", arenaCenter + (entranceSide * (HalfWidth + Wall + VestibuleDepth - (PortalDepth / 2f) - 0.1f)), entranceSide, passageReturn);
            var passagePortal = Portal(arena, "PassagePortal", entrancePortal, inward, entrance);

            var goldie = new GameObject("Goldie");
            goldie.transform.SetParent(arena, false);
            var goldieView = goldie.AddComponent<GoldieView>();
            goldieView.Configure(DogCoat(), bedMaterial);
            GoldieSkin.Apply(goldieView, AssetDatabase.LoadAssetAtPath<Golden.Presentation.Hair.HairVisualConfig>("Assets/Art/Placeholder/HairVisuals.asset"));

            var cloud = new GameObject("StormCloud");
            cloud.transform.SetParent(arena, false);
            var cloudView = cloud.AddComponent<StormCloudView>();
            cloudView.Configure(CloudColumnMaterial(), CloudParticleMaterial());
            cloudView.ConfigureBolts(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxStreak.mat"));
            var blockerObject = new GameObject("CloudBlocker") { layer = PlaygroundBuilder.EnvironmentLayer };
            blockerObject.transform.SetParent(cloud.transform, false);
            var blocker = blockerObject.AddComponent<CapsuleCollider>();
            blocker.direction = 1;
            blocker.enabled = false;

            // The Blender barn over the gray-box shell (docs/specs/29-goldie-art.md section 3.1).
            BossArenaSkins.Apply(arena, inward);
            return new BossArena(arena, entrance, passageReturn, passagePortal, exitPortal, gate, bed, blocker, inward);
        }

        /// <summary>
        /// A child <see cref="SystemsName"/> of <paramref name="parent"/> holding <c>BossDriver</c>, <c>BossPileRegistry</c>, <c>BossPileView</c>,
        /// <c>HairballView</c>, <c>BossHudPanel</c> and <c>EndSequence</c>, with the screen fader, the splat overlay and the final shot camera,
        /// all wired to the scene's player and HUD; points the player's <c>CollectionDriver</c> at the pile registry.
        /// </summary>
        public static void BuildSystems(Scene scene, Transform parent, BossArena arena)
        {
            var existing = parent.Find(SystemsName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var roots = scene.GetRootGameObjects();
            var player = roots.FirstOrDefault(go => go.name == "Player");
            var motor = player != null ? player.GetComponent<PlayerMotor>() : null;
            var look = player != null ? player.GetComponent<PlayerLook>() : null;
            var input = player != null ? player.GetComponent<PlayerInputReader>() : null;
            var hudRoot = roots.FirstOrDefault(go => go.name == "Hud");
            var hud = hudRoot != null ? hudRoot.GetComponent<Golden.Runtime.Hud.HudController>() : null;

            var systems = new GameObject(SystemsName);
            systems.transform.SetParent(parent, false);

            var fader = Overlay(systems.transform, "ScreenFader", 18).gameObject.AddComponent<ScreenFader>();
            fader.Configure(fader.GetComponent<UIDocument>());
            var splatDocument = Overlay(systems.transform, "SplatOverlay", 5);
            var splat = splatDocument.gameObject.AddComponent<SplatOverlay>();
            splat.Configure(splatDocument);
            splat.ConfigureFur(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/HairTuftCard.png"), AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/HairWispCard.png"));
            var endDocument = Overlay(systems.transform, "EndSequence", 16);

            var finalShot = new GameObject("FinalShot");
            finalShot.transform.SetParent(systems.transform, false);
            var camera = finalShot.AddComponent<Camera>();
            camera.enabled = false;
            camera.depth = 10f;

            var driver = systems.AddComponent<BossDriver>();
            driver.Configure(motor, look, fader, arena.Entrance, arena.CloudBlocker, new[] { arena.Gate }, new[] { arena.PassagePortal, arena.ExitPortal });
            var registry = systems.AddComponent<BossPileRegistry>();
            registry.Configure(player != null ? player.transform : null);
            systems.AddComponent<BossPileView>().Configure(PlaygroundBuilder.HairVisuals(), HoleMaterial());
            var hairballs = systems.AddComponent<HairballView>();
            hairballs.Configure(PlaygroundBuilder.LitMaterial("Hair", PlaygroundBuilder.Hex(0xD9A441)));
            hairballs.ConfigureFur(GoldieSkin.HairballFur(), AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxStreak.mat"),
                AssetDatabase.LoadAssetAtPath<Golden.Presentation.Hair.HairVisualConfig>("Assets/Art/Placeholder/HairVisuals.asset"));
            systems.AddComponent<BossHudPanel>().Configure(hud);
            endDocument.gameObject.AddComponent<EndSequence>().Configure(endDocument, input, look, fader, camera);

            arena.PassagePortal.Configure(arena.PassagePortal.GetComponent<BoxCollider>(), arena.Entrance, motor, look, fader);
            arena.ExitPortal.Configure(arena.ExitPortal.GetComponent<BoxCollider>(), arena.PassageReturn, motor, look, fader);
            arena.Bed.Configure(player != null ? player.transform : null);

            if (player != null)
            {
                var collection = player.GetComponent<Golden.Runtime.Collection.CollectionDriver>();
                if (collection != null)
                {
                    PlaygroundBuilder.SetFields(collection, ("bossPiles", registry));
                }
            }
        }

        /// <summary>
        /// Hangs Goldie's sign on <paramref name="station"/>'s door, on the face toward <paramref name="face"/> (a unit vector along one axis from the
        /// door's plane into the room the player stands in): a rope hook above the doorway, a rope and a plank board on layer Station with
        /// <c>GoldieDoorSign</c> and <c>DoorSignView</c> (rules 3.1.5 and 3.1.6).
        /// </summary>
        public static GameObject BuildSign(Transform door, DoorStation station, string doorId, Vector3 face, float floorY)
        {
            var existing = door.Find("GoldieSign");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var plank = PlaygroundBuilder.LitMaterial("BarnPlank", PlaygroundBuilder.Hex(0x8B5A2B));
            var rope = PlaygroundBuilder.LitMaterial("Straw", PlaygroundBuilder.Hex(0xD8B45A));
            var dark = PlaygroundBuilder.LitMaterial("Letter", PlaygroundBuilder.Hex(0x303030));

            var sign = new GameObject("GoldieSign") { layer = InteractionScanner.StationLayer };
            sign.transform.SetParent(door, false);
            sign.transform.localPosition = face * 0.3f;
            sign.transform.rotation = Quaternion.LookRotation(-face, Vector3.up);

            PlaygroundBuilder.Part(PrimitiveType.Cube, "Hook", sign.transform, new Vector3(0f, 2.75f, 0f), new Vector3(0.06f, 0.06f, 0.1f), dark);
            var pivot = new GameObject("SignPivot") { layer = sign.layer };
            pivot.transform.SetParent(sign.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 2.72f, -0.02f);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Rope", pivot.transform, new Vector3(0f, -0.2f, 0f), new Vector3(0.02f, 0.4f, 0.02f), rope);

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.layer = sign.layer;
            board.transform.SetParent(pivot.transform, false);
            board.transform.localPosition = new Vector3(0f, -0.65f, 0f);
            board.transform.localScale = new Vector3(0.9f, 0.5f, 0.04f);
            var boardRenderer = board.GetComponent<MeshRenderer>();
            boardRenderer.sharedMaterial = plank;

            // Two dark strokes stand in for the lettering, which the prompt spells out.
            PlaygroundBuilder.Part(PrimitiveType.Cube, "LineTop", pivot.transform, new Vector3(0f, -0.57f, -0.025f), new Vector3(0.7f, 0.05f, 0.01f), dark);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "LineBottom", pivot.transform, new Vector3(-0.1f, -0.72f, -0.025f), new Vector3(0.5f, 0.05f, 0.01f), dark);

            sign.AddComponent<GoldieDoorSign>().Configure(station);
            sign.AddComponent<DoorSignView>().Configure(doorId, pivot.transform, floorY);
            sign.AddComponent<InteractableHighlight>().Configure(new Renderer[] { boardRenderer });
            return sign;
        }

        /// <summary>The boss's room id (docs/specs/27-final-boss.md rule 3.2.5).</summary>
        public const string ArenaRoom = "goldies-room";

        /// <summary>The boss room's display name.</summary>
        public const string ArenaRoomName = "Goldie's Room";

        /// <summary>The cleanliness Goldie's door waits for (rule 3.1.4).</summary>
        public const float RequiredCleanliness = 0.80f;

        private const int RoutePoints = 16;

        /// <summary>
        /// Creates or updates the level's <c>BossConfig</c> at <paramref name="path"/> with the section 5 values, the positions from
        /// <paramref name="arena"/>'s placement and the level's kick-out point and final shot, and the three routes of rule 7.3; assigns it to
        /// <paramref name="level"/>'s <c>boss</c> and adds the boss room to the level's rooms.
        /// </summary>
        public static Golden.Config.BossConfig WriteBossConfig(string path, Golden.Config.LevelConfig level, string doorId, BossArena arena, Vector3 kickOutPoint, float kickOutYawDegrees, Vector3 finalShotPosition, Vector3 finalBedPoint)
        {
            var folder = System.IO.Path.GetDirectoryName(path)!.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder)!.Replace('\\', '/'), System.IO.Path.GetFileName(folder));
            }

            var config = AssetDatabase.LoadAssetAtPath<Golden.Config.BossConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<Golden.Config.BossConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            var center = arena.Root.position;
            var look = finalBedPoint - finalShotPosition;
            var flat = new Vector2(look.x, look.z).magnitude;
            var finalEuler = new Vector3(-Mathf.Atan2(look.y, flat) * Mathf.Rad2Deg, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f);
            var so = new SerializedObject(config);
            var missing = new List<string>();
            SetString(so, missing, "doorId", doorId);
            SetString(so, missing, "arenaRoomId", ArenaRoom);
            SetFloat(so, missing, "requiredCleanliness", RequiredCleanliness);
            SetVector(so, missing, "arenaCenter", center);
            SetVector(so, missing, "bedCenter", center + (Vector3.up * (BedSize.y / 2f)));
            SetVector(so, missing, "bedHalfExtents", BedSize / 2f);
            SetFloat(so, missing, "bedReachMeters", 2.5f);
            SetVector(so, missing, "dogFlap", arena.DogFlap);
            SetVector(so, missing, "kickOutPoint", kickOutPoint);
            SetFloat(so, missing, "kickOutYawDegrees", kickOutYawDegrees);
            SetVector(so, missing, "finalBedPoint", finalBedPoint);
            SetVector(so, missing, "finalShotPosition", finalShotPosition);
            SetVector(so, missing, "finalShotEulerDegrees", finalEuler);
            foreach (var (field, value) in new[]
            {
                ("strollSeconds", 4f), ("lookSeconds", 2f), ("barkSeconds", 2f), ("growSeconds", 3f), ("rageSeconds", 3f), ("concedeSeconds", 6f),
                ("runTimeLimitSeconds", 90f), ("runSpeedMetersPerSecond", 9f), ("routeChangeSeconds", 6f), ("dropSeconds", 30f),
                ("clumpHair", 6f), ("clumpRadiusMeters", 0.4f),
                ("digTimeLimitSeconds", 120f), ("digScale", 3f), ("holeIntervalSeconds", 9f), ("holeRadiusMeters", 0.8f), ("digRadiusMeters", 20f),
                ("holeStartHair", 10f), ("holeGrowthHairPerSecond", 2f), ("holeOverflowHair", 40f), ("digMoundHair", 40f), ("digMoundRadiusMeters", 1.4f),
                ("stormTimeLimitSeconds", 150f), ("stormScale", 6f), ("waveIntervalSeconds", 20f), ("launchSpreadSeconds", 2f), ("flightSeconds", 0.8f),
                ("aimedFraction", 0.5f), ("leadSeconds", 1.0f), ("aimJitterMeters", 2.5f), ("stormRadiusMeters", 22f), ("cloudRadiusMeters", 6f),
                ("stormMoundHair", 14f), ("stormMoundRadiusMeters", 0.9f), ("hitRadiusMeters", 1.0f), ("splatSeconds", 2f),
            })
            {
                SetFloat(so, missing, field, value);
            }

            foreach (var (field, value) in new[] { ("clumpCount", 40), ("maxActiveHoles", 3), ("holeCount", 12), ("waveCount", 5), ("hairballsPerWave", 15) })
            {
                SetInt(so, missing, field, value);
            }

            SetRoutes(so, missing, center);
            if (missing.Count > 0)
            {
                throw new System.InvalidOperationException("BossConfig has no field " + string.Join(", ", missing));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);

            var levelObject = new SerializedObject(level);
            var boss = levelObject.FindProperty("boss") ?? throw new System.InvalidOperationException("LevelConfig has no field boss");
            boss.objectReferenceValue = config;
            var rooms = levelObject.FindProperty("rooms");
            var hasRoom = false;
            for (var i = 0; i < rooms.arraySize; i++)
            {
                hasRoom |= rooms.GetArrayElementAtIndex(i).FindPropertyRelative("roomId").stringValue == ArenaRoom;
            }

            if (!hasRoom)
            {
                rooms.arraySize++;
                var room = rooms.GetArrayElementAtIndex(rooms.arraySize - 1);
                room.FindPropertyRelative("roomId").stringValue = ArenaRoom;
                room.FindPropertyRelative("displayName").stringValue = ArenaRoomName;
            }

            levelObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
            return config;
        }

        /// <summary>The three run routes of rule 7.3 around the bed at <paramref name="center"/>, 16 points each: a circle of radius 12 m, an ellipse of 20 by 14 m half-axes, and a figure-eight of two 8 m circles centered 9 m east and west.</summary>
        internal static Vector3[][] Routes(Vector3 center)
        {
            var circle = new Vector3[RoutePoints];
            var ellipse = new Vector3[RoutePoints];
            for (var i = 0; i < RoutePoints; i++)
            {
                var angle = 2f * Mathf.PI * i / RoutePoints;
                circle[i] = center + new Vector3(12f * Mathf.Sin(angle), 0f, 12f * Mathf.Cos(angle));
                ellipse[i] = center + new Vector3(20f * Mathf.Sin(angle), 0f, 14f * Mathf.Cos(angle));
            }

            // Each loop starts at its point nearest the bed; the east loop turns one way and the west loop the other, so the route crosses itself at the bed.
            var eight = new Vector3[RoutePoints];
            var half = RoutePoints / 2;
            for (var i = 0; i < half; i++)
            {
                var angle = 2f * Mathf.PI * i / half;
                eight[i] = center + new Vector3(9f - (8f * Mathf.Cos(angle)), 0f, 8f * Mathf.Sin(angle));
                eight[half + i] = center + new Vector3(-9f + (8f * Mathf.Cos(angle)), 0f, 8f * Mathf.Sin(angle));
            }

            return new[] { circle, ellipse, eight };
        }

        private static void SetRoutes(SerializedObject so, List<string> missing, Vector3 center)
        {
            var routes = so.FindProperty("routes");
            if (routes == null)
            {
                missing.Add("routes");
                return;
            }

            var table = Routes(center);
            routes.arraySize = table.Length;
            for (var r = 0; r < table.Length; r++)
            {
                var points = routes.GetArrayElementAtIndex(r).FindPropertyRelative("points");
                if (points == null)
                {
                    missing.Add("routes[].points");
                    return;
                }

                points.arraySize = table[r].Length;
                for (var i = 0; i < table[r].Length; i++)
                {
                    points.GetArrayElementAtIndex(i).vector3Value = table[r][i];
                }
            }
        }

        private static void SetString(SerializedObject so, List<string> missing, string field, string value)
        {
            var property = so.FindProperty(field);
            if (property == null)
            {
                missing.Add(field);
                return;
            }

            property.stringValue = value;
        }

        private static void SetFloat(SerializedObject so, List<string> missing, string field, float value)
        {
            var property = so.FindProperty(field);
            if (property == null)
            {
                missing.Add(field);
                return;
            }

            property.floatValue = value;
        }

        private static void SetInt(SerializedObject so, List<string> missing, string field, int value)
        {
            var property = so.FindProperty(field);
            if (property == null)
            {
                missing.Add(field);
                return;
            }

            property.intValue = value;
        }

        private static void SetVector(SerializedObject so, List<string> missing, string field, Vector3 value)
        {
            var property = so.FindProperty(field);
            if (property == null)
            {
                missing.Add(field);
                return;
            }

            property.vector3Value = value;
        }

        /// <summary>The wall on <paramref name="side"/> as two piers and a lintel around a centered opening from the floor.</summary>
        private static void WallWithOpening(Transform arena, string name, Vector3 side, float width, float height, Material material)
        {
            var parent = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            parent.transform.SetParent(arena, false);
            var along = Along(side);
            var span = (2f * HalfWidth) + (2f * Wall);
            var pier = (span - width) / 2f;
            var plane = side * (HalfWidth + (Wall / 2f));
            Shadowed(PlaygroundBuilder.Box(parent.transform, name + "Left", plane - (along * ((width / 2f) + (pier / 2f))) + (Vector3.up * (WallHeight / 2f)), Size(side, pier, WallHeight, Wall), material));
            Shadowed(PlaygroundBuilder.Box(parent.transform, name + "Right", plane + (along * ((width / 2f) + (pier / 2f))) + (Vector3.up * (WallHeight / 2f)), Size(side, pier, WallHeight, Wall), material));
            Shadowed(PlaygroundBuilder.Box(parent.transform, name + "Lintel", plane + (Vector3.up * (height + ((WallHeight - height) / 2f))), Size(side, width, WallHeight - height, Wall), material));
        }

        /// <summary>The north and south gables from the walls' top to the ridge as stacked strips, each with a high window (rule 3.2.2).</summary>
        private static void BuildGables(Transform arena, Material plank, Material dark)
        {
            var glass = PlaygroundBuilder.GlassMaterial();
            var rise = RidgeHeight - WallHeight;
            var strip = rise / GableStrips;
            var span = (2f * HalfWidth) + (2f * Wall);
            foreach (var side in new[] { Vector3.forward, Vector3.back })
            {
                var parent = new GameObject("Gable" + SideName(side)) { layer = PlaygroundBuilder.EnvironmentLayer };
                parent.transform.SetParent(arena, false);
                var plane = side * (HalfWidth + (Wall / 2f));
                for (var k = 0; k < GableStrips; k++)
                {
                    var bottom = WallHeight + (k * strip);
                    var width = span * (1f - (((k + 0.5f) * strip) / rise));
                    var center = bottom + (strip / 2f);
                    if (bottom >= WindowBottom - 0.01f && bottom < WindowBottom + WindowHeight - 0.01f)
                    {
                        var piece = (width - WindowWidth) / 2f;
                        Shadowed(PlaygroundBuilder.Box(parent.transform, $"Strip{k}West", plane + (Vector3.left * ((WindowWidth / 2f) + (piece / 2f))) + (Vector3.up * center), new Vector3(piece, strip, Wall), plank));
                        Shadowed(PlaygroundBuilder.Box(parent.transform, $"Strip{k}East", plane + (Vector3.right * ((WindowWidth / 2f) + (piece / 2f))) + (Vector3.up * center), new Vector3(piece, strip, Wall), plank));
                        var pane = PlaygroundBuilder.Part(PrimitiveType.Cube, "Window", parent.transform, plane + (Vector3.up * center), new Vector3(WindowWidth, strip, 0.02f), glass);
                        pane.shadowCastingMode = ShadowCastingMode.Off;
                        PlaygroundBuilder.Part(PrimitiveType.Cube, "WindowSill", parent.transform, plane + (Vector3.up * bottom) - (side * 0.1f), new Vector3(WindowWidth + 0.2f, 0.08f, 0.3f), dark);
                    }
                    else
                    {
                        Shadowed(PlaygroundBuilder.Box(parent.transform, $"Strip{k}", plane + (Vector3.up * center), new Vector3(width, strip, Wall), plank));
                    }
                }
            }
        }

        /// <summary>The gable roof with its ridge along z, and a rafter pair with a tie beam every 5 m, in shadow above the lights (rule 3.2.2).</summary>
        private static void BuildRoof(Transform arena, Material plank, Material rafter)
        {
            var rise = RidgeHeight - WallHeight;
            var run = HalfWidth + Wall;
            var slope = Mathf.Sqrt((run * run) + (rise * rise));
            var angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var depth = (2f * HalfWidth) + (2f * Wall) + (2f * RoofOverhang);
            foreach (var sign in new[] { -1f, 1f })
            {
                var slab = PlaygroundBuilder.Box(arena, sign < 0f ? "RoofWest" : "RoofEast", new Vector3(sign * run / 2f, WallHeight + (rise / 2f) + (RoofThickness / 2f), 0f), new Vector3(slope + RoofOverhang, RoofThickness, depth), plank);
                slab.transform.localRotation = Quaternion.Euler(0f, 0f, -sign * angle);
                Shadowed(slab);
            }

            var rafters = new GameObject("Rafters");
            rafters.transform.SetParent(arena, false);
            for (var z = -HalfWidth + RafterSpacing; z < HalfWidth - 0.01f; z += RafterSpacing)
            {
                foreach (var sign in new[] { -1f, 1f })
                {
                    var beam = PlaygroundBuilder.Part(PrimitiveType.Cube, "Rafter", rafters.transform, new Vector3(sign * run / 2f, WallHeight + (rise / 2f) - (RafterHeight / 2f), z), new Vector3(slope, RafterHeight, RafterDepth), rafter);
                    beam.transform.localRotation = Quaternion.Euler(0f, 0f, -sign * angle);
                }

                PlaygroundBuilder.Part(PrimitiveType.Cube, "Tie", rafters.transform, new Vector3(0f, WallHeight - (RafterHeight / 2f), z), new Vector3(2f * HalfWidth, RafterHeight, RafterDepth), rafter);
            }
        }

        /// <summary>The dog flap: a plank flap filling the 2 m opening in the wall opposite the entrance, which Goldie walks through and the player cannot.</summary>
        private static void BuildFlap(Transform arena, Vector3 side, Material rafter)
        {
            var flap = PlaygroundBuilder.Box(arena, "DogFlap", (side * (HalfWidth + (Wall / 2f))) + (Vector3.up * (FlapHeight / 2f)), Size(side, FlapWidth, FlapHeight, 0.1f), rafter);
            Shadowed(flap);
        }

        /// <summary>A warm spot light through each gable window onto the floor and a dim warm fill, fixed and realtime (rule 3.2.3).</summary>
        private static void BuildLights(Transform arena)
        {
            var lights = new GameObject("Lights");
            lights.transform.SetParent(arena, false);
            foreach (var side in new[] { Vector3.forward, Vector3.back })
            {
                var fixture = PlaygroundBuilder.Fixture(lights.transform, "GableSpot" + SideName(side), (side * (HalfWidth - 1f)) + (Vector3.up * (WindowBottom + (WindowHeight / 2f))));
                var spot = PlaygroundBuilder.AddLight(fixture, Vector3.zero, LightType.Spot, 40f, 220f, LightShadows.Soft);
                var target = -side * (HalfWidth * 0.4f);
                spot.transform.rotation = Quaternion.LookRotation(target - fixture.localPosition, Vector3.up);
                spot.spotAngle = 55f;
                spot.innerSpotAngle = 30f;
            }

            // The fill hangs under the ridge and reaches every wall, warm as the hay (docs/specs/29-goldie-art.md rule 3.1.6).
            var fill = PlaygroundBuilder.Fixture(lights.transform, "Fill", Vector3.up * 12f);
            var fillLight = PlaygroundBuilder.AddLight(fill, Vector3.zero, LightType.Point, 48f, 140f, LightShadows.None);
            fillLight.color = new Color(1f, 0.82f, 0.6f);
        }

        /// <summary>The bed: an oval 8 by 6 m and 1.2 m high at the center, whose convex collider on layer Station blocks movement and takes focus, with a cushion on top.</summary>
        private static DogBedStation BuildBed(Transform arena, Material bedMaterial)
        {
            var root = new GameObject("DogBed") { layer = InteractionScanner.StationLayer };
            root.transform.SetParent(arena, false);
            var size = BedSize;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.layer = root.layer;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, size.y / 2f, 0f);
            body.transform.localScale = new Vector3(size.x, size.y / 2f, size.z);
            var bodyRenderer = body.GetComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = bedMaterial;
            bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
            var collider = body.AddComponent<MeshCollider>();
            collider.sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;
            collider.convex = true;

            var cushion = PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Cushion", root.transform, new Vector3(0f, size.y + 0.02f, 0f), new Vector3(size.x * 0.78f, 0.04f, size.z * 0.74f), PlaygroundBuilder.LitMaterial("Fabric", PlaygroundBuilder.Hex(0x5B7C99)));
            var station = root.AddComponent<DogBedStation>();
            root.AddComponent<InteractableHighlight>().Configure(new Renderer[] { bodyRenderer, cushion });
            return station;
        }

        /// <summary>The short room behind the entrance that holds the exit portal: floor, ceiling, side walls and a dark end wall.</summary>
        private static void BuildVestibule(Transform arena, Vector3 side, Material plank, Material dark)
        {
            var parent = new GameObject("Vestibule") { layer = PlaygroundBuilder.EnvironmentLayer };
            parent.transform.SetParent(arena, false);
            var along = Along(side);
            var middle = side * (HalfWidth + Wall + (VestibuleDepth / 2f));
            var width = EntranceWidth + (2f * Wall);
            Shadowed(PlaygroundBuilder.Box(parent.transform, "VestibuleFloor", middle + (Vector3.down * 0.25f), Size(side, width, 0.5f, VestibuleDepth), plank));
            Shadowed(PlaygroundBuilder.Box(parent.transform, "VestibuleCeiling", middle + (Vector3.up * (VestibuleHeight + 0.25f)), Size(side, width, 0.5f, VestibuleDepth), plank));
            foreach (var sign in new[] { -1f, 1f })
            {
                Shadowed(PlaygroundBuilder.Box(parent.transform, sign < 0f ? "VestibuleLeft" : "VestibuleRight", middle + (along * (sign * ((EntranceWidth / 2f) + (Wall / 2f)))) + (Vector3.up * (VestibuleHeight / 2f)), Size(side, Wall, VestibuleHeight, VestibuleDepth), plank));
            }

            Shadowed(PlaygroundBuilder.Box(parent.transform, "VestibuleEnd", (side * (HalfWidth + Wall + VestibuleDepth + (Wall / 2f))) + (Vector3.up * (VestibuleHeight / 2f)), Size(side, width, VestibuleHeight, Wall), dark));
        }

        /// <summary>A portal at <paramref name="position"/> (world, on the floor) turned to face <paramref name="facing"/>, with a trigger box 3 m wide, 3 m high and 1 m deep.</summary>
        private static ArenaPortal Portal(Transform parent, string name, Vector3 position, Vector3 facing, Transform destination)
        {
            var portal = new GameObject(name) { layer = IgnoreRaycastLayer };
            portal.transform.SetParent(parent, false);
            portal.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Yaw(facing), 0f));
            var box = portal.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, PortalHeight / 2f, 0f);
            box.size = new Vector3(EntranceWidth, PortalHeight, PortalDepth);
            var component = portal.AddComponent<ArenaPortal>();
            component.Configure(box, destination, null, null, null);
            return component;
        }

        private static Transform Marker(Transform parent, string name, Vector3 position, float yaw)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return marker.transform;
        }

        /// <summary>A root-level child with a <c>UIDocument</c> on the shared panel settings and no tree, drawn at <paramref name="sortingOrder"/>.</summary>
        private static UIDocument Overlay(Transform parent, string name, int sortingOrder)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GoldenPanelSettings.asset");
            document.sortingOrder = sortingOrder;
            return document;
        }

        /// <summary><c>DogCoat.mat</c>, the house dog's coat, created when missing.</summary>
        private static Material DogCoat()
        {
            var path = PlaygroundBuilder.ArtFolder + "/DogCoat.mat";
            var coat = AssetDatabase.LoadAssetAtPath<Material>(path);
            return coat != null ? coat : PlaygroundBuilder.LitMaterial("DogCoat", PlaygroundBuilder.Hex(0xC8914A));
        }

        /// <summary><c>BossHole.mat</c>: the dark ring of a hole.</summary>
        private static Material HoleMaterial() => PlaygroundBuilder.LitMaterial("BossHole", PlaygroundBuilder.Hex(0x2A1E14));

        /// <summary><c>StormCloud.mat</c>: URP Lit, transparent purple, for the cloud's column; the view sets its alpha.</summary>
        private static Material CloudColumnMaterial()
        {
            var color = PlaygroundBuilder.Hex(0x7A3CC8);
            color.a = 0.35f;
            return PlaygroundBuilder.TransparentMaterial("StormCloud", color);
        }

        /// <summary><c>StormParticles.mat</c>: URP unlit particles, transparent purple, for the cloud's swirl.</summary>
        private static Material CloudParticleMaterial()
        {
            var path = PlaygroundBuilder.ArtFolder + "/StormParticles.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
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

            var color = PlaygroundBuilder.Hex(0xFFFFFF);
            color.a = 1f;
            material.SetColor("_BaseColor", color);
            // Soft puffs, tinted by each particle's color (docs/specs/29-goldie-art.md rule 3.4.3).
            material.SetTexture("_BaseMap", BossArenaSkins.SoftPuff());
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

        private static void Shadowed(GameObject box) => PlaygroundBuilder.Shell(box);

        private static Vector3 Along(Vector3 side) => Mathf.Abs(side.z) > 0.5f ? Vector3.right : Vector3.forward;

        /// <summary>A box size with <paramref name="length"/> along the wall of <paramref name="side"/> and <paramref name="thickness"/> across it.</summary>
        private static Vector3 Size(Vector3 side, float length, float height, float thickness) =>
            Mathf.Abs(side.z) > 0.5f ? new Vector3(length, height, thickness) : new Vector3(thickness, height, length);

        private static float Yaw(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private static string SideName(Vector3 side)
        {
            if (side.z > 0.5f)
            {
                return "North";
            }

            if (side.z < -0.5f)
            {
                return "South";
            }

            return side.x > 0.5f ? "East" : "West";
        }
    }
}
