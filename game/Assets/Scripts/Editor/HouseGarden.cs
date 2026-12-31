using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the outdoor walled garden of docs/specs/23-house-graybox.md rule 3.25 under the scene root <c>Garden</c>: the walkable
    /// lawn, the 1.8 m border hedge broken only at the garage and pool doors, the tiered fountain at the center, a maze of 1.2 m
    /// hedges with paths at least 1.6 m wide from both doors to the fountain, benches and large topiary shrubs. Revised 2026-12-31
    /// (leg HOUSE-19): the garden takes the ground the shorter garage gave up and runs from the garage's north wall to the pool's
    /// west wall, so the border also closes the open ground west of the garage and south of the pool. The garden lies
    /// outdoors, so it has no walls, ceiling, trim or lights.
    /// </summary>
    /// <remarks>
    /// The exterior's ground (<see cref="HouseExterior"/>, top at y -0.02, no collider) already reaches under the garden; the lawn
    /// stands 0.02 m above it, its top at y 0, and carries the garden's floor collider.
    /// </remarks>
    internal static class HouseGarden
    {
        /// <summary>Rule 3.23.2: the garden's bounds; its doors are the garage's (z 2.6, x -39.0) and the pool's (x -35.1, z 24.0).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Plan = new RoomPlan(
            "house-garden", "Garden", "Garden", -51.0f, -35.2f, 2.7f, 29.7f, outdoors: true,
            doors: new[]
            {
                new RoomDoorGap(WallSide.SOUTH, -39.0f, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, 24.0f, HouseSideWalls.CasingHalfWidth),
            });

        private const string PrefabFolder = "Assets/Prefabs/House";

        // Rule 3.25.1: the lawn slab under the whole rectangle, its top at y 0, 0.02 m over the exterior ground's top.
        private const float LawnThickness = 0.1f;

        // Rule 3.25.1: the border hedge, inside the rectangle, and the 1.6 m gap it leaves at each door.
        private const float BorderHeight = 1.8f;
        private const float BorderDepth = 1.0f;
        private const float DoorGapHalfWidth = 0.8f;

        // Rule 3.25.2: the maze's clipped hedges.
        private const float MazeHeight = 1.2f;

        // Rule 3.25.2: the fountain: a stone basin with a coping ring and still water, two tiers on pedestals and a finial.
        private const float BasinDiameter = 4.0f;
        private const float BasinHeight = 0.45f;
        private const int CopingSegments = 16;
        private const float CopingRadius = 1.9f;
        private const float CopingHeight = 0.12f;
        private const float CopingWidth = 0.2f;
        private const float CopingLength = 0.78f;
        private const float BasinTop = BasinHeight + CopingHeight;
        private const float WaterDiameter = 3.6f;
        private const float WaterThickness = 0.01f;
        private const float LowerPedestalDiameter = 0.5f;
        private const float LowerTierBottom = 1.3f;
        private const float LowerTierDiameter = 2.0f;
        private const float LowerTierThickness = 0.15f;
        private const float UpperPedestalDiameter = 0.3f;
        private const float UpperTierBottom = 2.0f;
        private const float UpperTierDiameter = 1.1f;
        private const float UpperTierThickness = 0.12f;
        private const float FinialStemDiameter = 0.12f;
        private const float FinialStemHeight = 0.28f;
        private const float FinialDiameter = 0.25f;

        // Rule 3.25.2: a bench 1.8 m long, its seat at 0.46 m and its back to 0.9 m, facing local -z.
        private const float BenchLength = 1.8f;
        private const float BenchDepth = 0.6f;
        private const float BenchHeight = 0.9f;
        private const float SeatTop = 0.46f;
        private const float SeatDepth = 0.5f;
        private const float SeatZ = -0.05f;
        private const float SlatThickness = 0.04f;
        private const int SeatSlats = 4;
        private const float SeatSlatGap = 0.02f;
        private const float PedestalInset = 0.7f;
        private const float PedestalWidth = 0.12f;
        private const float PedestalDepth = 0.5f;
        private const float BackZ = 0.27f;
        private const float BackSlatHeight = 0.1f;
        private const float BackSlatThickness = 0.03f;
        private const int BackSlats = 3;
        private const float BackBottom = 0.55f;
        private const float BackPostWidth = 0.06f;

        // Rule 3.25.2: the large topiaries, 1.6 m across and 3.6 m high, each on a trunk in a stone planter.
        private const float TopiaryWidth = 1.6f;
        private const float TopiaryHeight = 3.6f;
        private const float PlanterSize = 0.8f;
        private const float PlanterHeight = 0.5f;
        private const float TrunkDiameter = 0.14f;
        private const float BallTrunkTop = 1.4f;
        private const float LowerBallCenter = 2.15f;
        private const float UpperBallDiameter = 0.8f;
        private const float UpperBallCenter = 3.2f;
        private const float ConeTrunkTop = 1.0f;
        private const float ConeBottom = 0.9f;
        private const int ConeTiers = 6;
        private const float ConeTierHeight = 0.42f;
        private const float ConeTopDiameter = 0.4f;
        private const float ConeTipDiameter = 0.2f;

        /// <summary>
        /// Rule 3.25.2: the maze's 1.2 m hedges, 0.6 m deep, as offsets from the garden's center (the border's inner faces stand at
        /// dx -6.9 and 6.9, dz -12.5 and 12.5): a ring 10 by 12 m around the fountain's plaza open to the north and the west; cross
        /// hedges that close the east band south of the pool door, the west band north of the ring's west gap, the south ground into
        /// a lane from the garage door that turns west, and the north ground into a lane from the pool door that turns north; and
        /// spurs that make the lanes wind. Every path between them is at least 1.6 m wide.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float Dx0, float Dx1, float Dz0, float Dz1)[] Maze =
        {
            ("MazeRingSouth", -5.0f, 5.0f, -6.0f, -5.4f),
            ("MazeRingNorthWest", -5.0f, -1.0f, 5.4f, 6.0f),
            ("MazeRingNorthEast", 1.0f, 5.0f, 5.4f, 6.0f),
            ("MazeRingEast", 4.4f, 5.0f, -5.4f, 5.4f),
            ("MazeRingWestSouth", -5.0f, -4.4f, -5.4f, -1.0f),
            ("MazeRingWestNorth", -5.0f, -4.4f, 1.0f, 5.4f),
            ("MazeCrossEast", 5.0f, 6.9f, -2.5f, -1.9f),
            ("MazeCrossWest", -6.9f, -5.0f, 3.5f, 4.1f),
            ("MazeCrossSouth", -3.0f, 6.9f, -9.5f, -8.9f),
            ("MazeCrossNorthWest", -5.0f, -1.0f, 8.9f, 9.5f),
            ("MazeCrossNorthEast", 1.0f, 4.8f, 8.9f, 9.5f),
            ("MazeSpurNorthLane", 2.4f, 3.0f, 6.0f, 8.9f),
            ("MazeSpurSouthRing", 2.0f, 2.6f, -7.1f, -6.0f),
            ("MazeSpurSouthCross", -1.0f, -0.4f, -8.9f, -7.8f),
            ("MazeSpurSouthBorder", -1.0f, -0.4f, -12.5f, -11.6f),
            ("MazeSpurNorthBorder", -1.6f, -1.0f, 11.4f, 12.5f),
        };

        /// <summary>Rule 3.25.2: the benches as offsets from the center and their yaw; a bench faces local -z, its back on local +z.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float Dx, float Dz, float Yaw)[] Benches =
        {
            ("BenchPlazaSouth", 0f, -5.05f, 180f),
            ("BenchPlazaEast", 4.05f, 0f, 90f),
            ("BenchSouthNook", -2.0f, -8.55f, 180f),
            ("BenchSouthLane", -3.5f, -12.15f, 180f),
            ("BenchNorthWalk", -3.5f, 12.15f, 0f),
            ("BenchWestNook", -6.55f, 7.45f, -90f),
        };

        /// <summary>Rule 3.25.2: the topiaries as offsets from the center, ball or cone.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float Dx, float Dz, bool Cone)[] Topiaries =
        {
            ("TopiaryPlazaSouthWest", -3.4f, -4.4f, false),
            ("TopiaryPlazaSouthEast", 3.4f, -4.4f, true),
            ("TopiaryPlazaNorthWest", -3.4f, 4.4f, true),
            ("TopiaryPlazaNorthEast", 3.4f, 4.4f, false),
            ("TopiaryEastBand", 5.95f, -4.4f, true),
            ("TopiaryNorthWestCorner", -5.9f, 11.6f, false),
            ("TopiarySouthEastCorner", 5.9f, -11.6f, true),
            ("TopiaryNorthLane", -3.5f, 7.45f, false),
            ("TopiaryPoolDoor", 4.0f, 7.45f, true),
        };

        private static float CenterX => (Plan.MinX + Plan.MaxX) / 2f;

        private static float CenterZ => (Plan.MinZ + Plan.MaxZ) / 2f;

        /// <summary>Replaces the scene's root <c>Garden</c> with every piece of rule 3.25.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == Plan.Root))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(Plan.Root) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var garden = root.transform;
            var m = new Palette();

            BuildLawn(garden, m);
            BuildBorder(Group(garden, "Border"), m);
            var maze = Group(garden, "Maze");
            foreach (var hedge in Maze)
            {
                Hedge(maze, hedge.Name, CenterX + hedge.Dx0, CenterX + hedge.Dx1, CenterZ + hedge.Dz0, CenterZ + hedge.Dz1, MazeHeight, m.Hedge);
            }

            Place(FountainPrefab(m), "Fountain", garden, scene, new Vector3(CenterX, 0f, CenterZ), 0f);
            var bench = BenchPrefab(m);
            foreach (var piece in Benches)
            {
                Place(bench, piece.Name, garden, scene, new Vector3(CenterX + piece.Dx, 0f, CenterZ + piece.Dz), piece.Yaw);
            }

            var ball = BallTopiaryPrefab(m);
            var cone = ConeTopiaryPrefab(m);
            foreach (var piece in Topiaries)
            {
                Place(piece.Cone ? cone : ball, piece.Name, garden, scene, new Vector3(CenterX + piece.Dx, 0f, CenterZ + piece.Dz), 0f);
            }
        }

        /// <summary>Rule 3.25.1: the lawn over the whole rectangle with its <c>Environment</c> collider, its top at y 0.</summary>
        private static void BuildLawn(Transform garden, Palette m)
        {
            var lawn = PlaygroundBuilder.Box(
                garden, "Lawn", new Vector3(CenterX, -LawnThickness / 2f, CenterZ),
                new Vector3(Plan.MaxX - Plan.MinX, LawnThickness, Plan.MaxZ - Plan.MinZ), m.Lawn);
            var renderer = lawn.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            lawn.AddComponent<DecorAuthoring>().Configure(DecorKind.GROUND, Plan.RoomId);
        }

        /// <summary>
        /// Rule 3.25.1: the continuous border hedge inside the rectangle; the south and north runs span the full width and the west and
        /// east runs fit between them, so the corners close. Each run breaks for 1.6 m around every door of the plan on its side.
        /// </summary>
        private static void BuildBorder(Transform border, Palette m)
        {
            foreach (var side in new[] { WallSide.SOUTH, WallSide.NORTH, WallSide.WEST, WallSide.EAST })
            {
                var alongX = side == WallSide.SOUTH || side == WallSide.NORTH;
                var from = alongX ? Plan.MinX : Plan.MinZ + BorderDepth;
                var to = alongX ? Plan.MaxX : Plan.MaxZ - BorderDepth;
                var index = 0;
                foreach (var (s0, s1) in Segments(side, from, to))
                {
                    var name = $"Hedge{SideName(side)}{++index}";
                    switch (side)
                    {
                        case WallSide.SOUTH:
                            Hedge(border, name, s0, s1, Plan.MinZ, Plan.MinZ + BorderDepth, BorderHeight, m.Hedge);
                            break;
                        case WallSide.NORTH:
                            Hedge(border, name, s0, s1, Plan.MaxZ - BorderDepth, Plan.MaxZ, BorderHeight, m.Hedge);
                            break;
                        case WallSide.WEST:
                            Hedge(border, name, Plan.MinX, Plan.MinX + BorderDepth, s0, s1, BorderHeight, m.Hedge);
                            break;
                        default:
                            Hedge(border, name, Plan.MaxX - BorderDepth, Plan.MaxX, s0, s1, BorderHeight, m.Hedge);
                            break;
                    }
                }
            }
        }

        private static string SideName(WallSide side) => side switch
        {
            WallSide.SOUTH => "South",
            WallSide.NORTH => "North",
            WallSide.WEST => "West",
            _ => "East",
        };

        /// <summary>The stretches of a border run from <paramref name="from"/> to <paramref name="to"/> left between the door gaps on <paramref name="side"/>.</summary>
        private static IEnumerable<(float From, float To)> Segments(WallSide side, float from, float to)
        {
            var start = from;
            foreach (var door in Plan.Doors.Where(d => d.Side == side).OrderBy(d => d.Center))
            {
                var gapStart = door.Center - DoorGapHalfWidth;
                if (gapStart > start)
                {
                    yield return (start, gapStart);
                }

                start = Mathf.Max(start, door.Center + DoorGapHalfWidth);
            }

            if (to > start)
            {
                yield return (start, to);
            }
        }

        /// <summary>A clipped hedge from the lawn up to <paramref name="height"/> with its <c>Environment</c> collider and <see cref="DecorAuthoring"/>.</summary>
        private static void Hedge(Transform parent, string name, float x0, float x1, float z0, float z1, float height, Material hedge)
        {
            var box = PlaygroundBuilder.Box(
                parent, name, new Vector3((x0 + x1) / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, height, z1 - z0), hedge);
            box.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            box.AddComponent<DecorAuthoring>().Configure(DecorKind.GARDEN_HEDGE, Plan.RoomId);
        }

        /// <summary>A collider-less group under the garden.</summary>
        private static Transform Group(Transform garden, string name)
        {
            var group = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            group.transform.SetParent(garden, false);
            return group.transform;
        }

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>; a furniture piece's label is set to the same text.</summary>
        private static void Place(GameObject prefab, string name, Transform root, Scene scene, Vector3 position, float yaw)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            piece.name = name;
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var furniture = piece.GetComponent<FurnitureAuthoring>();
            if (furniture != null)
            {
                var authoring = new SerializedObject(furniture);
                authoring.FindProperty("label").stringValue = name;
                authoring.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// Rule 3.25.2: the tiered fountain: a stone basin ringed by coping, holding a still water disc, a pedestal and the lower tier,
        /// a smaller pedestal and the upper tier, and a finial. The root's one collider covers the basin.
        /// </summary>
        private static GameObject FountainPrefab(Palette m) =>
            DecorAsset("GardenFountain", DecorKind.GARDEN_FOUNTAIN, new Vector3(BasinDiameter, BasinTop, BasinDiameter), root =>
            {
                Cylinder(root, "Basin", BasinHeight / 2f, BasinDiameter, BasinHeight, m.Stone);
                for (var i = 0; i < CopingSegments; i++)
                {
                    var angle = 360f * i / CopingSegments;
                    var radians = angle * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(radians) * CopingRadius, BasinHeight + (CopingHeight / 2f), Mathf.Cos(radians) * CopingRadius);
                    var coping = PlaygroundBuilder.Part(PrimitiveType.Cube, $"Coping{i + 1}", root, at, new Vector3(CopingLength, CopingHeight, CopingWidth), m.Stone);
                    coping.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                }

                var water = Cylinder(root, "Water", BasinHeight + (WaterThickness / 2f), WaterDiameter, WaterThickness, m.Water);
                water.shadowCastingMode = ShadowCastingMode.Off;
                Cylinder(root, "PedestalLower", (BasinHeight + LowerTierBottom) / 2f, LowerPedestalDiameter, LowerTierBottom - BasinHeight, m.Stone);
                Cylinder(root, "Tier1", LowerTierBottom + (LowerTierThickness / 2f), LowerTierDiameter, LowerTierThickness, m.Stone);
                var lowerTop = LowerTierBottom + LowerTierThickness;
                Cylinder(root, "PedestalUpper", (lowerTop + UpperTierBottom) / 2f, UpperPedestalDiameter, UpperTierBottom - lowerTop, m.Stone);
                Cylinder(root, "Tier2", UpperTierBottom + (UpperTierThickness / 2f), UpperTierDiameter, UpperTierThickness, m.Stone);
                var upperTop = UpperTierBottom + UpperTierThickness;
                Cylinder(root, "FinialStem", upperTop + (FinialStemHeight / 2f), FinialStemDiameter, FinialStemHeight, m.Stone);
                PlaygroundBuilder.Part(
                    PrimitiveType.Sphere, "Finial", root, new Vector3(0f, upperTop + FinialStemHeight + (FinialDiameter / 2f), 0f),
                    Vector3.one * FinialDiameter, m.Stone);
            });

        /// <summary>Rule 3.25.2: a bench of wooden slats on two stone pedestals with a slatted back on local +z, facing local -z.</summary>
        private static GameObject BenchPrefab(Palette m)
        {
            var collider = (new Vector3(0f, BenchHeight / 2f, 0f), new Vector3(BenchLength, BenchHeight, BenchDepth));
            var top = (new Vector3(0f, SeatTop, SeatZ), new Vector2(BenchLength, SeatDepth));
            return FurnitureAsset("GardenBench", FurnitureKind.GARDEN_BENCH, collider, top, root =>
            {
                var pedestalHeight = SeatTop - SlatThickness;
                foreach (var (side, x) in new[] { ("West", -PedestalInset), ("East", PedestalInset) })
                {
                    PlaygroundBuilder.Part(
                        PrimitiveType.Cube, $"Pedestal{side}", root, new Vector3(x, pedestalHeight / 2f, SeatZ),
                        new Vector3(PedestalWidth, pedestalHeight, PedestalDepth), m.Stone);
                    var postHeight = BenchHeight - pedestalHeight;
                    PlaygroundBuilder.Part(
                        PrimitiveType.Cube, $"BackPost{side}", root, new Vector3(x, pedestalHeight + (postHeight / 2f), BackZ),
                        new Vector3(BackPostWidth, postHeight, BackPostWidth), m.Wood);
                }

                var slatDepth = (SeatDepth - ((SeatSlats - 1) * SeatSlatGap)) / SeatSlats;
                for (var i = 0; i < SeatSlats; i++)
                {
                    var z = SeatZ - (SeatDepth / 2f) + (slatDepth / 2f) + (i * (slatDepth + SeatSlatGap));
                    PlaygroundBuilder.Part(
                        PrimitiveType.Cube, $"SeatSlat{i + 1}", root, new Vector3(0f, SeatTop - (SlatThickness / 2f), z),
                        new Vector3(BenchLength, SlatThickness, slatDepth), m.Wood);
                }

                var step = (BenchHeight - BackBottom - BackSlatHeight) / (BackSlats - 1);
                for (var i = 0; i < BackSlats; i++)
                {
                    PlaygroundBuilder.Part(
                        PrimitiveType.Cube, $"BackSlat{i + 1}", root, new Vector3(0f, BackBottom + (BackSlatHeight / 2f) + (i * step), BackZ),
                        new Vector3(BenchLength, BackSlatHeight, BackSlatThickness), m.Wood);
                }
            });
        }

        /// <summary>Rule 3.25.2: a two-ball topiary: a planter, a trunk, a large clipped ball and a smaller one above it.</summary>
        private static GameObject BallTopiaryPrefab(Palette m) =>
            DecorAsset("GardenTopiaryBall", DecorKind.GARDEN_TOPIARY, new Vector3(TopiaryWidth, TopiaryHeight, TopiaryWidth), root =>
            {
                Planter(root, BallTrunkTop, m);
                Ball(root, "BallLower", LowerBallCenter, TopiaryWidth, m.Hedge);
                Ball(root, "BallUpper", UpperBallCenter, UpperBallDiameter, m.Hedge);
            });

        /// <summary>Rule 3.25.2: a cone topiary: a planter, a trunk, a stepped cone of clipped tiers and a small ball at its tip.</summary>
        private static GameObject ConeTopiaryPrefab(Palette m) =>
            DecorAsset("GardenTopiaryCone", DecorKind.GARDEN_TOPIARY, new Vector3(TopiaryWidth, TopiaryHeight, TopiaryWidth), root =>
            {
                Planter(root, ConeTrunkTop, m);
                for (var i = 0; i < ConeTiers; i++)
                {
                    var diameter = Mathf.Lerp(TopiaryWidth, ConeTopDiameter, i / (float)(ConeTiers - 1));
                    Cylinder(root, $"ConeTier{i + 1}", ConeBottom + ((i + 0.5f) * ConeTierHeight), diameter, ConeTierHeight, m.Hedge);
                }

                Ball(root, "Tip", TopiaryHeight - (ConeTipDiameter / 2f), ConeTipDiameter, m.Hedge);
            });

        /// <summary>A topiary's stone planter and its trunk up to <paramref name="trunkTop"/>.</summary>
        private static void Planter(Transform root, float trunkTop, Palette m)
        {
            PlaygroundBuilder.Part(
                PrimitiveType.Cube, "Planter", root, new Vector3(0f, PlanterHeight / 2f, 0f), new Vector3(PlanterSize, PlanterHeight, PlanterSize), m.Stone);
            Cylinder(root, "Trunk", (PlanterHeight + trunkTop) / 2f, TrunkDiameter, trunkTop - PlanterHeight, m.Trunk);
        }

        private static void Ball(Transform root, string name, float centerY, float diameter, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Sphere, name, root, new Vector3(0f, centerY, 0f), Vector3.one * diameter, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/> centered at <paramref name="centerY"/>; the primitive is 2 units tall.</summary>
        private static Renderer Cylinder(Transform root, string name, float centerY, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, new Vector3(0f, centerY, 0f), new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>
        /// Writes <c>Assets/Prefabs/House/&lt;name&gt;.prefab</c>: a static root on layer Environment with one BoxCollider,
        /// <c>FurnitureAuthoring</c> with its top surface, and collider-less parts (docs/specs/14-furniture.md rule 3.1).
        /// </summary>
        private static GameObject FurnitureAsset(string name, FurnitureKind kind, (Vector3 Center, Vector3 Size) collider, (Vector3 Center, Vector2 Size) top, System.Action<Transform> parts)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = collider.Center;
                box.size = collider.Size;
                root.AddComponent<FurnitureAuthoring>().Configure(kind, name, top.Center, top.Size);
                parts(root.transform);
                return SavePrefab(root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Writes <c>Assets/Prefabs/House/&lt;name&gt;.prefab</c>: a static root on layer Environment holding <c>DecorAuthoring</c> of its
        /// kind in the garden and one BoxCollider of <paramref name="colliderSize"/> standing on the lawn, with collider-less parts.
        /// </summary>
        private static GameObject DecorAsset(string name, DecorKind kind, Vector3 colliderSize, System.Action<Transform> parts)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, colliderSize.y / 2f, 0f);
                box.size = colliderSize;
                root.AddComponent<DecorAuthoring>().Configure(kind, Plan.RoomId);
                parts(root.transform);
                return SavePrefab(root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject SavePrefab(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }

            Directory.CreateDirectory(PrefabFolder);
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
        }

        /// <summary>A material from <c>Assets/Art/Placeholder</c>, loaded as it is; throws when it is missing.</summary>
        private static Material Placeholder(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground and the house first.");
            }

            return material;
        }

        /// <summary>The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, loaded as it is; a missing one is created in <paramref name="rgb"/>.</summary>
        private static Material Ensure(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }

        /// <summary>The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, or <paramref name="fallback"/>'s when it is missing.</summary>
        private static Material PlaceholderOr(string name, string fallback)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : Placeholder(fallback);
        }

        /// <summary>The garden's materials: the placeholder greens and light stone, created when missing, the existing wood, and the pool's water or the mirror.</summary>
        private sealed class Palette
        {
            public readonly Material Hedge = Ensure("Hedge", 0x2F5A2A);
            public readonly Material Lawn = Ensure("Lawn", 0x5E8C3A);
            public readonly Material Stone = Ensure("StoneLight", 0xD8D2C4);
            public readonly Material Wood = Placeholder("Wood");
            public readonly Material Trunk = Placeholder("DarkWood");

            /// <summary>The fountain's still water: the pool's water material when the pool builder has made it, else the mirror's reflective surface.</summary>
            public readonly Material Water = PlaceholderOr("PoolWater", "Mirror");
        }
    }
}
