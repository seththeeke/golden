using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the contents of the master bathroom under the root <c>MasterBathFurniture</c> and of the walk-in closet under the root
    /// <c>MasterClosetFurniture</c> (docs/specs/23-house-graybox.md rules 3.19.5 and 3.19.6). Every piece is a root holding
    /// <see cref="DecorAuthoring"/> of its room, built of primitives a Blender skin replaces later. Pieces the player could walk into
    /// hold a <c>BoxCollider</c> on layer <c>Environment</c>: on the root for the tub, the vanities, the toilet, the island and the
    /// closet bays, and on each wall for the showers' glass and the toilet nook. Every other part is collider-less.
    /// </summary>
    internal static class HouseMasterBathCloset
    {
        /// <summary>The root that holds the bathroom's pieces.</summary>
        internal const string BathRootName = "MasterBathFurniture";

        /// <summary>The root that holds the closet's pieces.</summary>
        internal const string ClosetRootName = "MasterClosetFurniture";

        /// <summary>The bathroom's room id (rule 3.19.2).</summary>
        internal const string BathRoom = "house-master-bath";

        /// <summary>The closet's room id (rule 3.19.2).</summary>
        internal const string ClosetRoom = "house-master-closet";

        // Rule 3.19.2: the interiors of the bathroom and the closet.
        private const float SuiteWest = 23.2f;
        private const float SuiteEast = 32.3f;
        private const float BathSouth = -4.4f;
        private const float BathNorth = 0.7f;
        private const float ClosetSouth = -9.144f;
        private const float ClosetNorth = -5.2f;

        // The freestanding tub, centered in the bathroom, its length along x.
        private const float TubLength = 1.8f;
        private const float TubWidth = 0.9f;
        private const float TubHeight = 0.6f;
        private const float TubRim = 0.08f;
        private const float FillerHeight = 0.95f;

        // The two walk-in showers at the east end, split at the bathroom's middle z.
        private const float ShowerWest = 30.6f;
        private const float ShowerGap = 0.05f;
        private const float TrayHeight = 0.05f;
        private const float GlassHeight = 2.0f;
        private const float GlassThickness = 0.01f;
        private const float GlassFrontLength = 1.0f;
        private const float RainHeight = 2.25f;
        private const float RainArm = 0.4f;
        private const float RainHeadDiameter = 0.3f;
        private const float ValveHeight = 1.1f;
        private const float Cladding = 0.01f;

        // The vanities: the double on the north wall, the single on the south wall.
        private const float DoubleVanityX = 27.0f;
        private const float DoubleVanityWidth = 2.4f;
        private const float SingleVanityWidth = 1.2f;
        private const float VanityDepth = 0.56f;
        private const float CabinetHeight = 0.82f;
        private const float CounterThickness = 0.04f;
        private const float FrontThickness = 0.02f;
        private const float MirrorCenterY = 1.6f;
        private const float MirrorThickness = 0.02f;

        // The toilet nook in the south-west corner, south of the bathroom door's clear zone (door at z -2.6, its jamb at z -3.0572).
        private const float NookEast = 24.9f;
        private const float NookNorth = -3.3f;
        private const float NookWall = 0.1f;
        private const float NookWallHeight = 2.4f;
        private const float NookDoorSouth = -4.25f;
        private const float NookDoorNorth = -3.55f;
        private const float NookDoorHeight = 2.1f;
        private const float NookDoorThickness = 0.04f;
        private const float ToiletZ = -3.9f;

        // The towel bars, wall-hung at this height.
        private const float TowelBarX = 29.5f;
        private const float TowelBarY = 1.2f;
        private const float TowelBarLength = 0.66f;
        private const float TowelBarStandoff = 0.07f;

        // The closet's island, centered in the closet, its length along x.
        private const float IslandLength = 1.8f;
        private const float IslandWidth = 0.9f;
        private const float IslandHeight = 0.9f;
        private const float IslandInset = 0.02f;
        private const int DrawerColumns = 3;
        private const int DrawerRows = 3;

        // The closet's bays: boxes against the north, east and south walls.
        private const float BayHeight = 2.4f;
        private const float BayDepth = 0.6f;
        private const float Panel = 0.02f;
        private const float Plinth = 0.1f;
        private const float RodDiameter = 0.03f;
        private const float SingleRodY = 1.95f;
        private const float HatShelfY = 2.1f;
        private const float UpperRodY = 2.0f;
        private const float LowerRodY = 1.0f;
        private const float HangerDrop = 0.03f;
        private const float GarmentThickness = 0.05f;
        private const float GarmentDepth = 0.46f;
        private const float GarmentPitch = 0.08f;
        private const float ShoeSpacing = 0.25f;
        private const float ShoePairPitch = 0.26f;
        private const float ShoeWidth = 0.09f;
        private const float ShoeHeight = 0.09f;
        private const float ShoeLength = 0.26f;
        private const float StackWidth = 0.3f;
        private const float StackDepth = 0.32f;
        private const float StackPitch = 0.4f;
        private const float StackHeight = 0.15f;

        /// <summary>The closet's yaw on each wall, so a bay's local +z points into the room.</summary>
        private const float FacingSouth = 180f;
        private const float FacingNorth = 0f;
        private const float FacingWest = -90f;

        /// <summary>Each bay's kind, width along its wall, shelf spacing (shelves and shoes) and rod count (hanging), west to east.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (DecorKind Kind, float Width, float Spacing, int Rods)[] NorthBays =
        {
            (DecorKind.CLOSET_HANGING, 1.6f, 0f, 1),
            (DecorKind.CLOSET_SHELVES, 1.0f, 0.3f, 0),
            (DecorKind.CLOSET_HANGING, 2.0f, 0f, 1),
            (DecorKind.CLOSET_SHOES, 1.2f, ShoeSpacing, 0),
            (DecorKind.CLOSET_SHELVES, 0.9f, 0.4f, 0),
            (DecorKind.CLOSET_HANGING, 1.4f, 0f, 2),
            (DecorKind.CLOSET_SHELVES, 1.0f, 0.35f, 0),
        };

        /// <summary>The south wall's bays, west to east; the widths fill the wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (DecorKind Kind, float Width, float Spacing, int Rods)[] SouthBays =
        {
            (DecorKind.CLOSET_SHELVES, 1.1f, 0.35f, 0),
            (DecorKind.CLOSET_HANGING, 1.8f, 0f, 1),
            (DecorKind.CLOSET_SHELVES, 0.8f, 0.45f, 0),
            (DecorKind.CLOSET_HANGING, 1.5f, 0f, 2),
            (DecorKind.CLOSET_SHELVES, 1.2f, 0.3f, 0),
            (DecorKind.CLOSET_HANGING, 1.6f, 0f, 1),
            (DecorKind.CLOSET_SHELVES, 1.1f, 0.4f, 0),
        };

        /// <summary>The east wall's bays, south to north, between the north and south runs.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (DecorKind Kind, float Width, float Spacing, int Rods)[] EastBays =
        {
            (DecorKind.CLOSET_SHELVES, 0.844f, 0.3f, 0),
            (DecorKind.CLOSET_HANGING, 1.2f, 0f, 2),
            (DecorKind.CLOSET_SHELVES, 0.7f, 0.4f, 0),
        };

        /// <summary>The lengths a single rod's garments cycle through: coats, dresses and trousers.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LongGarments = { 1.05f, 1.15f, 0.95f, 1.2f, 1.0f, 1.1f, 0.9f };

        /// <summary>The lengths a double rod's garments cycle through: shirts and jackets.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] ShortGarments = { 0.7f, 0.75f, 0.65f, 0.8f, 0.72f, 0.68f };

        /// <summary>The closet's cloth materials, each created in its color only when its asset is missing.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, int Rgb)[] Fabrics =
        {
            ("ClosetFabricNavy", 0x2E3A59),
            ("ClosetFabricCream", 0xE6DCC8),
            ("ClosetFabricRust", 0xA0522D),
            ("ClosetFabricOlive", 0x6B7040),
            ("ClosetFabricCharcoal", 0x3C3C3C),
        };

        /// <summary>Replaces the scene's roots <c>MasterBathFurniture</c> and <c>MasterClosetFurniture</c> with rule 3.19.5 and 3.19.6's pieces.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == BathRootName || go.name == ClosetRootName))
            {
                Object.DestroyImmediate(old);
            }

            var bath = NewRoot(scene, BathRootName);
            BuildBath(bath);
            MarkStatic(bath);

            var closet = NewRoot(scene, ClosetRootName);
            BuildCloset(closet);
            MarkStatic(closet);
        }

        private static Transform NewRoot(Scene scene, string name)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            return root.transform;
        }

        private static void MarkStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }
        }

        /// <summary>Rule 3.19.5: the tub, two showers, two vanities with mirrors, the toilet in its nook and two towel bars.</summary>
        private static void BuildBath(Transform bath)
        {
            var porcelain = Load("Frame");
            var tile = Load("Tile");
            var stone = Load("Stone");
            var glass = Load("Glass");
            var darkWood = Load("DarkWood");
            var mirror = Load("Mirror");
            var wall = Load("Wall");
            var door = Load("Door");
            var towel = Load("Fabric");

            var centerX = (SuiteWest + SuiteEast) / 2f;
            var centerZ = (BathSouth + BathNorth) / 2f;
            Tub(bath, new Vector3(centerX, 0f, centerZ), porcelain, tile, stone);

            Shower(bath, "ShowerNorth", centerZ + ShowerGap, BathNorth, true, tile, stone, glass);
            Shower(bath, "ShowerSouth", BathSouth, centerZ - ShowerGap, false, tile, stone, glass);

            Vanity(bath, "DoubleVanity", new Vector3(DoubleVanityX, 0f, BathNorth), FacingSouth, DoubleVanityWidth, 2, darkWood, stone, porcelain);
            Mirror(bath, "DoubleVanityMirror", new Vector3(DoubleVanityX, MirrorCenterY, BathNorth), FacingSouth, DoubleVanityWidth - 0.2f, 1.0f, mirror);
            Vanity(bath, "SingleVanity", new Vector3(centerX, 0f, BathSouth), FacingNorth, SingleVanityWidth, 1, darkWood, stone, porcelain);
            Mirror(bath, "SingleVanityMirror", new Vector3(centerX, MirrorCenterY, BathSouth), FacingNorth, 0.9f, 0.9f, mirror);

            ToiletNook(bath, wall, door, stone);
            Toilet(bath, porcelain);

            TowelBar(bath, "TowelBarNorth", new Vector3(TowelBarX, TowelBarY, BathNorth), FacingSouth, stone, towel);
            TowelBar(bath, "TowelBarSouth", new Vector3(TowelBarX, TowelBarY, BathSouth), FacingNorth, stone, towel);
        }

        /// <summary>The tub: a straight middle with round ends, an inner basin inset from the rim and a floor-mounted filler on its north side.</summary>
        private static void Tub(Transform bath, Vector3 center, Material porcelain, Material tile, Material stone)
        {
            var tub = Piece(bath, "FreestandingTub", DecorKind.BATH_TUB, BathRoom, center, 0f);
            var straight = TubLength - TubWidth;
            var inner = TubWidth - (2f * TubRim);
            Cube(tub, "TubBody", new Vector3(0f, TubHeight / 2f, 0f), new Vector3(straight, TubHeight, TubWidth), porcelain);
            Cube(tub, "TubBasin", new Vector3(0f, TubHeight + 0.001f, 0f), new Vector3(straight, 0.002f, inner), tile);
            foreach (var (end, x) in new[] { ("West", -straight / 2f), ("East", straight / 2f) })
            {
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "TubEnd" + end, tub, new Vector3(x, TubHeight / 2f, 0f), new Vector3(TubWidth, TubHeight / 2f, TubWidth), porcelain);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "TubBasin" + end, tub, new Vector3(x, TubHeight + 0.001f, 0f), new Vector3(inner, 0.001f, inner), tile);
            }

            var fillerZ = (TubWidth / 2f) + 0.08f;
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "FillerPost", tub, new Vector3(0f, FillerHeight / 2f, fillerZ), new Vector3(0.04f, FillerHeight / 2f, 0.04f), stone);
            Cube(tub, "FillerSpout", new Vector3(0f, FillerHeight - 0.02f, fillerZ - 0.1f), new Vector3(0.03f, 0.03f, 0.2f), stone);
            Enclose(tub);
        }

        /// <summary>
        /// A walk-in shower from the east wall to x <see cref="ShowerWest"/> between <paramref name="south"/> and <paramref name="north"/>:
        /// a tiled tray, tile cladding on the east wall, a glass wall on the side facing the other shower and a glass front panel at the
        /// outer wall's end that leaves the rest of the west side open, a rain head on an arm from the east wall and a valve.
        /// </summary>
        private static void Shower(Transform bath, string name, float south, float north, bool frontAtNorth, Material tile, Material stone, Material glass)
        {
            var depth = SuiteEast - ShowerWest;
            var length = north - south;
            var shower = Piece(bath, name, DecorKind.BATH_SHOWER, BathRoom, new Vector3((ShowerWest + SuiteEast) / 2f, 0f, (south + north) / 2f), 0f);
            var east = depth / 2f;
            var glassY = TrayHeight + (GlassHeight / 2f);
            Cube(shower, "Tray", new Vector3(0f, TrayHeight / 2f, 0f), new Vector3(depth, TrayHeight, length), tile);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Drain", shower, new Vector3(0f, TrayHeight + 0.001f, 0f), new Vector3(0.1f, 0.001f, 0.1f), stone);
            Cube(shower, "TileWall", new Vector3(east - (Cladding / 2f), TrayHeight + (GlassHeight / 2f), 0f), new Vector3(Cladding, GlassHeight, length), tile);

            var sideZ = frontAtNorth ? (-length / 2f) + (GlassThickness / 2f) : (length / 2f) - (GlassThickness / 2f);
            Glass(Cube(shower, "GlassSide", new Vector3(0f, glassY, sideZ), new Vector3(depth, GlassHeight, GlassThickness), glass));
            var frontZ = frontAtNorth ? (length - GlassFrontLength) / 2f : (GlassFrontLength - length) / 2f;
            Glass(Cube(shower, "GlassFront", new Vector3((-depth / 2f) + (GlassThickness / 2f), glassY, frontZ), new Vector3(GlassThickness, GlassHeight, GlassFrontLength), glass));

            Cube(shower, "RainArm", new Vector3(east - (RainArm / 2f), RainHeight, 0f), new Vector3(RainArm, 0.02f, 0.02f), stone);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "RainHead", shower, new Vector3(east - RainArm, RainHeight - 0.02f, 0f), new Vector3(RainHeadDiameter, 0.01f, RainHeadDiameter), stone);
            Cube(shower, "ValvePlate", new Vector3(east - Cladding - 0.005f, ValveHeight, 0f), new Vector3(0.01f, 0.16f, 0.16f), stone);
            Cube(shower, "ValveHandle", new Vector3(east - Cladding - 0.04f, ValveHeight, 0f), new Vector3(0.06f, 0.025f, 0.12f), stone);
        }

        /// <summary>
        /// A vanity against a wall: its origin on the wall at the floor, local +z into the room. A cabinet with door fronts, a stone
        /// counter, and per sink an oval basin in the counter and a faucet behind it.
        /// </summary>
        private static void Vanity(Transform bath, string name, Vector3 wallPoint, float yaw, float width, int sinks, Material darkWood, Material stone, Material porcelain)
        {
            var vanity = Piece(bath, name, DecorKind.BATH_VANITY, BathRoom, wallPoint, yaw);
            var body = VanityDepth - FrontThickness;
            Cube(vanity, "Cabinet", new Vector3(0f, CabinetHeight / 2f, body / 2f), new Vector3(width, CabinetHeight, body), darkWood);
            Cube(vanity, "Countertop", new Vector3(0f, CabinetHeight + (CounterThickness / 2f), VanityDepth / 2f), new Vector3(width, CounterThickness, VanityDepth), stone);
            var top = CabinetHeight + CounterThickness;
            var bay = width / sinks;
            for (var i = 0; i < sinks; i++)
            {
                var x = (-width / 2f) + (bay * (i + 0.5f));
                var label = $"Sink{i + 1}";
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, label + "Basin", vanity, new Vector3(x, top + 0.001f, (VanityDepth / 2f) + 0.03f), new Vector3(0.42f, 0.001f, 0.34f), porcelain);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, label + "Faucet", vanity, new Vector3(x, top + 0.08f, 0.08f), new Vector3(0.03f, 0.08f, 0.03f), stone);
                Cube(vanity, label + "Spout", new Vector3(x, top + 0.15f, 0.14f), new Vector3(0.025f, 0.025f, 0.14f), stone);
                foreach (var (side, offset) in new[] { ("Left", -bay / 4f), ("Right", bay / 4f) })
                {
                    Cube(vanity, label + "Door" + side, new Vector3(x + offset, (CabinetHeight / 2f) + 0.03f, VanityDepth - (FrontThickness / 2f)), new Vector3((bay / 2f) - 0.02f, CabinetHeight - 0.14f, FrontThickness), darkWood);
                }
            }

            Enclose(vanity);
        }

        /// <summary>A collider-less mirror on a wall: its origin on the wall face at its center, local +z into the room.</summary>
        private static void Mirror(Transform bath, string name, Vector3 wallPoint, float yaw, float width, float height, Material mirror)
        {
            var piece = Piece(bath, name, DecorKind.BATH_MIRROR, BathRoom, wallPoint, yaw);
            Cube(piece, "Glass", new Vector3(0f, 0f, MirrorThickness / 2f), new Vector3(width, height, MirrorThickness), mirror);
        }

        /// <summary>
        /// The toilet's nook in the bathroom's south-west corner: a north wall and an east wall, each solid, with a fixed placeholder
        /// door in the east wall under a header. The walls stop short of the ceiling.
        /// </summary>
        private static void ToiletNook(Transform bath, Material wall, Material door, Material stone)
        {
            var nook = Piece(bath, "ToiletNook", DecorKind.BATH_TOILET_NOOK, BathRoom, new Vector3((SuiteWest + NookEast) / 2f, 0f, (BathSouth + NookNorth) / 2f), 0f);
            var eastInner = NookEast - NookWall;
            var northInner = NookNorth - NookWall;
            Solid(Span(nook, "NookNorthWall", new Vector3(SuiteWest, 0f, northInner), new Vector3(NookEast, NookWallHeight, NookNorth), wall));
            Solid(Span(nook, "NookEastWallSouth", new Vector3(eastInner, 0f, BathSouth), new Vector3(NookEast, NookWallHeight, NookDoorSouth), wall));
            Solid(Span(nook, "NookEastWallNorth", new Vector3(eastInner, 0f, NookDoorNorth), new Vector3(NookEast, NookWallHeight, northInner), wall));
            Span(nook, "NookHeader", new Vector3(eastInner, NookDoorHeight, NookDoorSouth), new Vector3(NookEast, NookWallHeight, NookDoorNorth), wall);
            var doorX = NookEast - (NookWall / 2f);
            Solid(Span(
                nook, "NookDoor", new Vector3(doorX - (NookDoorThickness / 2f), 0.01f, NookDoorSouth),
                new Vector3(doorX + (NookDoorThickness / 2f), NookDoorHeight, NookDoorNorth), door));
            Span(nook, "NookDoorHandle", new Vector3(NookEast, 1.0f, NookDoorNorth - 0.12f), new Vector3(NookEast + 0.04f, 1.03f, NookDoorNorth - 0.06f), stone);
        }

        /// <summary>The toilet against the west wall inside its nook, facing east: a tank with a lid, a round bowl and a seat.</summary>
        private static void Toilet(Transform bath, Material porcelain)
        {
            // Local +z maps to world +x (east) at yaw 90.
            var toilet = Piece(bath, "Toilet", DecorKind.BATH_TOILET, BathRoom, new Vector3(SuiteWest, 0f, ToiletZ), 90f);
            Cube(toilet, "Tank", new Vector3(0f, 0.6f, 0.1f), new Vector3(0.48f, 0.38f, 0.2f), porcelain);
            Cube(toilet, "TankLid", new Vector3(0f, 0.805f, 0.11f), new Vector3(0.5f, 0.03f, 0.22f), porcelain);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Bowl", toilet, new Vector3(0f, 0.2f, 0.44f), new Vector3(0.38f, 0.2f, 0.5f), porcelain);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Seat", toilet, new Vector3(0f, 0.41f, 0.44f), new Vector3(0.4f, 0.01f, 0.52f), porcelain);
            Enclose(toilet);
        }

        /// <summary>A collider-less towel bar on two posts with a towel over it; its origin on the wall at the bar's height.</summary>
        private static void TowelBar(Transform bath, string name, Vector3 wallPoint, float yaw, Material metal, Material towel)
        {
            var bar = Piece(bath, name, DecorKind.BATH_TOWEL_BAR, BathRoom, wallPoint, yaw);
            var postX = (TowelBarLength / 2f) - 0.03f;
            Cube(bar, "PostLeft", new Vector3(-postX, 0f, TowelBarStandoff / 2f), new Vector3(0.03f, 0.03f, TowelBarStandoff), metal);
            Cube(bar, "PostRight", new Vector3(postX, 0f, TowelBarStandoff / 2f), new Vector3(0.03f, 0.03f, TowelBarStandoff), metal);
            RodX(bar, "Bar", new Vector3(0f, 0f, TowelBarStandoff - 0.01f), TowelBarLength, 0.02f, metal);
            Cube(bar, "Towel", new Vector3(0f, -0.29f, TowelBarStandoff - 0.01f), new Vector3(0.5f, 0.6f, 0.02f), towel);
        }

        /// <summary>Rule 3.19.6: the island in the middle and the bays along the north, east and south walls.</summary>
        private static void BuildCloset(Transform closet)
        {
            var wood = Load("Wood");
            var darkWood = Load("DarkWood");
            var stone = Load("Stone");
            var fabrics = Fabrics.Select(f => EnsureMaterial(f.Name, f.Rgb)).Append(Load("Fabric")).ToArray();

            Island(closet, new Vector3((SuiteWest + SuiteEast) / 2f, 0f, (ClosetSouth + ClosetNorth) / 2f), wood, darkWood, stone);

            var index = 0;
            var x = SuiteWest;
            for (var i = 0; i < NorthBays.Length; i++)
            {
                var bay = NorthBays[i];
                Bay(closet, $"ClosetNorthBay{i + 1}", bay, new Vector3(x + (bay.Width / 2f), 0f, ClosetNorth), FacingSouth, index++, wood, darkWood, stone, fabrics);
                x += bay.Width;
            }

            var z = ClosetSouth + BayDepth;
            for (var i = 0; i < EastBays.Length; i++)
            {
                var bay = EastBays[i];
                Bay(closet, $"ClosetEastBay{i + 1}", bay, new Vector3(SuiteEast, 0f, z + (bay.Width / 2f)), FacingWest, index++, wood, darkWood, stone, fabrics);
                z += bay.Width;
            }

            x = SuiteWest;
            for (var i = 0; i < SouthBays.Length; i++)
            {
                var bay = SouthBays[i];
                Bay(closet, $"ClosetSouthBay{i + 1}", bay, new Vector3(x + (bay.Width / 2f), 0f, ClosetSouth), FacingNorth, index++, wood, darkWood, stone, fabrics);
                x += bay.Width;
            }
        }

        /// <summary>The island: a wooden body under a stone top, with three rows of three drawer fronts and pulls on each long side.</summary>
        private static void Island(Transform closet, Vector3 center, Material wood, Material darkWood, Material stone)
        {
            var island = Piece(closet, "ClosetIsland", DecorKind.CLOSET_ISLAND, ClosetRoom, center, 0f);
            var bodyHeight = IslandHeight - CounterThickness;
            Cube(island, "IslandBody", new Vector3(0f, bodyHeight / 2f, 0f), new Vector3(IslandLength - (2f * IslandInset), bodyHeight, IslandWidth - (2f * IslandInset)), wood);
            Cube(island, "IslandTop", new Vector3(0f, bodyHeight + (CounterThickness / 2f), 0f), new Vector3(IslandLength, CounterThickness, IslandWidth), stone);
            var columnWidth = (IslandLength - (2f * IslandInset)) / DrawerColumns;
            var rowHeight = (bodyHeight - 0.04f) / DrawerRows;
            foreach (var (side, sign) in new[] { ("North", 1f), ("South", -1f) })
            {
                var frontZ = sign * ((IslandWidth / 2f) - IslandInset + (FrontThickness / 2f) - 0.001f);
                for (var c = 0; c < DrawerColumns; c++)
                {
                    for (var r = 0; r < DrawerRows; r++)
                    {
                        var dx = (-IslandLength / 2f) + IslandInset + (columnWidth * (c + 0.5f));
                        var dy = 0.04f + (rowHeight * (r + 0.5f));
                        var label = $"Drawer{side}{c + 1}{r + 1}";
                        Cube(island, label, new Vector3(dx, dy, frontZ), new Vector3(columnWidth - 0.03f, rowHeight - 0.03f, FrontThickness), darkWood);
                        Cube(island, label + "Pull", new Vector3(dx, dy + 0.05f, frontZ + (sign * 0.015f)), new Vector3(0.1f, 0.015f, 0.012f), stone);
                    }
                }
            }

            Enclose(island);
        }

        /// <summary>
        /// One closet bay: its origin on the wall at the floor, local +z into the room, one <c>BoxCollider</c> on its root around its
        /// whole box. A back, two sides, a top and a plinth frame its contents: shelves with folded stacks, one or two rods of hanging
        /// garments under a hat shelf, or shoe shelves with pairs of shoes.
        /// </summary>
        private static void Bay(
            Transform closet, string name, (DecorKind Kind, float Width, float Spacing, int Rods) bay, Vector3 wallPoint, float yaw, int index,
            Material wood, Material darkWood, Material metal, Material[] fabrics)
        {
            var suffix = bay.Kind switch
            {
                DecorKind.CLOSET_HANGING => "Hanging",
                DecorKind.CLOSET_SHOES => "Shoes",
                _ => "Shelves",
            };
            var root = Piece(closet, name + suffix, bay.Kind, ClosetRoom, wallPoint, yaw);
            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, BayHeight / 2f, BayDepth / 2f);
            collider.size = new Vector3(bay.Width, BayHeight, BayDepth);

            var w = bay.Width;
            var inner = w - (2f * Panel);
            var shelfDepth = BayDepth - Panel;
            var shelfZ = Panel + (shelfDepth / 2f);
            Cube(root, "Back", new Vector3(0f, BayHeight / 2f, Panel / 2f), new Vector3(w, BayHeight, Panel), wood);
            Cube(root, "SideLeft", new Vector3((-w / 2f) + (Panel / 2f), BayHeight / 2f, BayDepth / 2f), new Vector3(Panel, BayHeight, BayDepth), wood);
            Cube(root, "SideRight", new Vector3((w / 2f) - (Panel / 2f), BayHeight / 2f, BayDepth / 2f), new Vector3(Panel, BayHeight, BayDepth), wood);
            Cube(root, "Top", new Vector3(0f, BayHeight - (Panel / 2f), shelfZ), new Vector3(inner, Panel, shelfDepth), wood);
            Cube(root, "Plinth", new Vector3(0f, Plinth / 2f, shelfZ), new Vector3(inner, Plinth, shelfDepth), darkWood);

            if (bay.Kind == DecorKind.CLOSET_HANGING)
            {
                Cube(root, "HatShelf", new Vector3(0f, HatShelfY, shelfZ), new Vector3(inner, Panel, shelfDepth), wood);
                var rods = bay.Rods == 2 ? new[] { UpperRodY, LowerRodY } : new[] { SingleRodY };
                var lengths = bay.Rods == 2 ? ShortGarments : LongGarments;
                var count = Mathf.FloorToInt((inner - 0.06f) / GarmentPitch);
                for (var r = 0; r < rods.Length; r++)
                {
                    RodX(root, $"Rod{r + 1}", new Vector3(0f, rods[r], BayDepth / 2f), inner, RodDiameter, metal);
                    for (var i = 0; i < count; i++)
                    {
                        var length = lengths[(i + (index * 3) + r) % lengths.Length];
                        var gx = (-(count - 1) * GarmentPitch / 2f) + (i * GarmentPitch);
                        Cube(
                            root, $"Garment{r + 1}_{i + 1:00}", new Vector3(gx, rods[r] - HangerDrop - (length / 2f), BayDepth / 2f),
                            new Vector3(GarmentThickness, length, GarmentDepth), fabrics[((i * 5) + index + r) % fabrics.Length]);
                    }
                }

                return;
            }

            // Shelves and shoe shelves: a surface on the plinth and one every spacing while a shelf fits below the top.
            var surfaces = new System.Collections.Generic.List<float> { Plinth };
            for (var y = Plinth + bay.Spacing; y < BayHeight - Panel - 0.15f; y += bay.Spacing)
            {
                Cube(root, $"Shelf{surfaces.Count}", new Vector3(0f, y, shelfZ), new Vector3(inner, Panel, shelfDepth), wood);
                surfaces.Add(y + (Panel / 2f));
            }

            for (var s = 0; s < surfaces.Count; s++)
            {
                if (bay.Kind == DecorKind.CLOSET_SHOES)
                {
                    var pairs = Mathf.FloorToInt(inner / ShoePairPitch);
                    for (var p = 0; p < pairs; p++)
                    {
                        var px = (-(pairs - 1) * ShoePairPitch / 2f) + (p * ShoePairPitch);
                        var material = fabrics[((p * 2) + s + index) % fabrics.Length];
                        foreach (var (foot, dx) in new[] { ("L", -0.055f), ("R", 0.055f) })
                        {
                            Cube(root, $"Shoe{s + 1}_{p + 1}{foot}", new Vector3(px + dx, surfaces[s] + (ShoeHeight / 2f), shelfZ + 0.05f), new Vector3(ShoeWidth, ShoeHeight, ShoeLength), material);
                        }
                    }
                }
                else if (s % 2 == 1)
                {
                    // Folded stacks on every second shelf, low enough to clear the shelf above.
                    var height = Mathf.Min(StackHeight, bay.Spacing - 0.1f);
                    var stacks = Mathf.FloorToInt(inner / StackPitch);
                    for (var k = 0; k < stacks; k++)
                    {
                        var kx = (-(stacks - 1) * StackPitch / 2f) + (k * StackPitch);
                        Cube(root, $"Folded{s + 1}_{k + 1}", new Vector3(kx, surfaces[s] + (height / 2f), shelfZ), new Vector3(StackWidth, height, StackDepth), fabrics[(k + s + index) % fabrics.Length]);
                    }
                }
            }
        }

        /// <summary>A piece root on layer <c>Environment</c> holding <see cref="DecorAuthoring"/> of its kind and room.</summary>
        private static Transform Piece(Transform parent, string name, DecorKind kind, string roomId, Vector3 position, float yaw)
        {
            var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            piece.transform.SetParent(parent, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)kind;
            authoring.FindProperty("roomId").stringValue = roomId;
            authoring.ApplyModifiedPropertiesWithoutUndo();
            return piece.transform;
        }

        /// <summary>A collider-less cube part.</summary>
        private static Renderer Cube(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);

        /// <summary>A collider-less cube part between two world corners, under a root that has no rotation.</summary>
        private static Renderer Span(Transform parent, string name, Vector3 min, Vector3 max, Material material) =>
            Cube(parent, name, ((min + max) / 2f) - parent.position, max - min, material);

        /// <summary>A collider-less round rod along local x.</summary>
        private static void RodX(Transform parent, string name, Vector3 center, float length, float diameter, Material material)
        {
            var rod = PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, parent, center, new Vector3(diameter, length / 2f, diameter), material);
            rod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        /// <summary>Gives a cube part a <c>BoxCollider</c> over its whole mesh, for a wall the player could walk into.</summary>
        private static Renderer Solid(Renderer part)
        {
            var box = part.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = Vector3.one;
            return part;
        }

        /// <summary>A shower's glass wall: solid, and casting no shadow.</summary>
        private static void Glass(Renderer part)
        {
            part.shadowCastingMode = ShadowCastingMode.Off;
            Solid(part);
        }

        /// <summary>Adds one <c>BoxCollider</c> to <paramref name="piece"/>, in its local space, around every part's mesh.</summary>
        private static void Enclose(Transform piece)
        {
            var bounds = new Bounds();
            var first = true;
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    var corner = piece.InverseTransformPoint(filter.transform.TransformPoint(mesh.center + Vector3.Scale(mesh.extents, sign)));
                    if (first)
                    {
                        bounds = new Bounds(corner, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(corner);
                    }
                }
            }

            var collider = piece.gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        /// <summary>A material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c> that must already exist; the house never rewrites it.</summary>
        private static Material Load(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            return material;
        }

        /// <summary>The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, loaded as it is, or created in <paramref name="rgb"/> when missing.</summary>
        private static Material EnsureMaterial(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }
    }
}
