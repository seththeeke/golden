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
    /// Builds the house's baseboards and crown molding under the root <c>Trim</c> in every room, and each room shell's
    /// <see cref="RoomAuthoring"/> (docs/specs/23-house-graybox.md rules 3.9, 3.11.3, 3.22 and 3.23.4), the indoor rooms of
    /// <see cref="HouseRooms.All"/> included. Every run is straight, lies on the room side of its wall, casts shadows and has no collider;
    /// each crown's top sits at its room's ceiling.
    /// </summary>
    /// <remarks>
    /// Runs after every room's shell is built: <see cref="HouseKitchen.Build"/>, <see cref="HouseMasterSuite.Build"/>,
    /// <see cref="HouseMasterBathCloset.Build"/> and the builders of every plan in <see cref="HouseRooms.All"/>.
    /// </remarks>
    internal static class HouseTrim
    {
        private const string RootName = "Trim";
        private const string HouseName = "House";
        private const string CrownName = "Crown";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";

        // Rule 3.9.2: the baseboard, 5.25 in high and 0.75 in deep.
        private const float BaseboardHeight = 0.1334f;
        private const float BaseboardDepth = 0.019f;

        // Rule 3.9.3: the crown's legs down the wall and along the ceiling.
        private const float CrownLeg = 0.1f;

        // Rule 3.2: the Great Room's and the entry's interior bounds and their shared ceiling height.
        private const float Ceiling = 6.096f;
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;
        private const float GreatNorthZ = 5.4864f;
        private const float EntryHalfX = 1.9812f;
        private const float EntryNorthZ = -9.144f;
        private const float EntrySouthZ = -12.4968f;

        // Rules 3.18.1 and 3.19: the 12 ft rooms' ceiling and interior bounds.
        private const float LowCeiling = 3.6576f;
        private const float KitchenWestX = -30.48f;
        private const float KitchenEastX = -10.868f;
        private const float KitchenSouthZ = -9.144f;
        private const float KitchenNorthZ = -0.6096f;
        private const float BedroomWestX = 10.868f;
        private const float BedroomEastX = 23.0f;
        private const float BedroomSouthZ = -9.144f;
        private const float BedroomNorthZ = -1.8288f;
        private const float SuiteWestX = 23.2f;
        private const float SuiteEastX = 32.3f;
        private const float BathSouthZ = -4.4f;
        private const float BathNorthZ = 0.7f;
        private const float ClosetSouthZ = -9.144f;
        private const float ClosetNorthZ = -5.2f;

        // Rules 3.18.3, 3.19.7 and 3.20.1: the doors' centers along z in the 12 ft rooms' walls.
        private const float GarageDoorZ = -6.0f;
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;

        // Rule 3.3.1: the front doorway's half width.
        private const float FrontHalfWidth = 1.2192f;

        /// <summary>The shortest run built from a plan; a piece left shorter between a door and a corner is dropped.</summary>
        private const float MinimumRun = 0.01f;

        /// <summary>The four walls of a plan, in the order their runs are built.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly WallSide[] Sides = { WallSide.SOUTH, WallSide.NORTH, WallSide.WEST, WallSide.EAST };

        /// <summary>
        /// Rule 3.22.2: each room's shell under <c>House</c> (also the prefix of its runs' names), id, interior bounds from the floor
        /// corner to the ceiling corner, and the length of its outline open to another room: the entry and the Great Room meet over the
        /// entry's full width.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Shell, string RoomId, Vector3 Min, Vector3 Max, float Open)[] Rooms =
        {
            ("Entry", HouseBuilder.EntryRoom, new Vector3(-EntryHalfX, 0f, EntrySouthZ), new Vector3(EntryHalfX, Ceiling, EntryNorthZ), EntryHalfX * 2f),
            ("GreatRoom", HouseBuilder.GreatRoom, new Vector3(-GreatHalfX, 0f, GreatSouthZ), new Vector3(GreatHalfX, Ceiling, GreatNorthZ), EntryHalfX * 2f),
            ("Kitchen", HouseKitchen.Room, new Vector3(KitchenWestX, 0f, KitchenSouthZ), new Vector3(KitchenEastX, LowCeiling, KitchenNorthZ), 0f),
            ("MasterBedroom", HouseMasterSuite.BedroomRoom, new Vector3(BedroomWestX, 0f, BedroomSouthZ), new Vector3(BedroomEastX, LowCeiling, BedroomNorthZ), 0f),
            ("MasterBath", HouseMasterBathCloset.BathRoom, new Vector3(SuiteWestX, 0f, BathSouthZ), new Vector3(SuiteEastX, LowCeiling, BathNorthZ), 0f),
            ("MasterCloset", HouseMasterBathCloset.ClosetRoom, new Vector3(SuiteWestX, 0f, ClosetSouthZ), new Vector3(SuiteEastX, LowCeiling, ClosetNorthZ), 0f),
        };

        /// <summary>One straight stretch of wall face that carries trim, from <c>From</c> to <c>To</c> at floor level, under a ceiling at <c>Ceiling</c>.</summary>
        private readonly struct Span
        {
            public Span(string room, string roomId, string wall, float x0, float z0, float x1, float z1, Vector3 inward, float ceiling, params TrimKind[] kinds)
            {
                Room = room;
                RoomId = roomId;
                Wall = wall;
                From = new Vector3(x0, 0f, z0);
                To = new Vector3(x1, 0f, z1);
                Inward = inward;
                Ceiling = ceiling;
                Kinds = kinds;
            }

            public string Room { get; }
            public string RoomId { get; }
            public string Wall { get; }
            public Vector3 From { get; }
            public Vector3 To { get; }

            /// <summary>The wall's normal into the room.</summary>
            public Vector3 Inward { get; }

            /// <summary>The height of the room's ceiling, where the crown's top sits.</summary>
            public float Ceiling { get; }

            public TrimKind[] Kinds { get; }
        }

        // Rule 3.4.5: the fireplace base's and the chimney's half widths on the north wall.
        private const float FireplaceBaseHalfWidth = 2.3774f;
        private const float ChimneyHalfWidth = 1.1887f;

        /// <summary>
        /// Rules 3.9.4, 3.11.3 and 3.22: the runs of every wall of every room. Baseboards stop at each door's casing, at the fireplace
        /// base and at the openings; crowns run over the doors and the windows and stop at the chimney and the opening between the rooms.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Span[] Spans = new[]
        {
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North1", -GreatHalfX, GreatNorthZ, -FireplaceBaseHalfWidth, GreatNorthZ, Vector3.back, Ceiling, TrimKind.BASEBOARD),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North2", FireplaceBaseHalfWidth, GreatNorthZ, GreatHalfX, GreatNorthZ, Vector3.back, Ceiling, TrimKind.BASEBOARD),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North1", -GreatHalfX, GreatNorthZ, -ChimneyHalfWidth, GreatNorthZ, Vector3.back, Ceiling, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "North2", ChimneyHalfWidth, GreatNorthZ, GreatHalfX, GreatNorthZ, Vector3.back, Ceiling, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "South1", -GreatHalfX, GreatSouthZ, -EntryHalfX, GreatSouthZ, Vector3.forward, Ceiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("GreatRoom", HouseBuilder.GreatRoom, "South2", EntryHalfX, GreatSouthZ, GreatHalfX, GreatSouthZ, Vector3.forward, Ceiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "West", -EntryHalfX, EntrySouthZ, -EntryHalfX, EntryNorthZ, Vector3.right, Ceiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "East", EntryHalfX, EntrySouthZ, EntryHalfX, EntryNorthZ, Vector3.left, Ceiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Entry", HouseBuilder.EntryRoom, "Front1", -EntryHalfX, EntrySouthZ, -FrontHalfWidth, EntrySouthZ, Vector3.forward, Ceiling, TrimKind.BASEBOARD),
            new Span("Entry", HouseBuilder.EntryRoom, "Front2", FrontHalfWidth, EntrySouthZ, EntryHalfX, EntrySouthZ, Vector3.forward, Ceiling, TrimKind.BASEBOARD),
            new Span("Entry", HouseBuilder.EntryRoom, "Front", -EntryHalfX, EntrySouthZ, EntryHalfX, EntrySouthZ, Vector3.forward, Ceiling, TrimKind.CROWN),

            // Rule 3.18: the kitchen's north and south walls are unbroken; its windows lie between the baseboard and the crown.
            new Span("Kitchen", HouseKitchen.Room, "North", KitchenWestX, KitchenNorthZ, KitchenEastX, KitchenNorthZ, Vector3.back, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("Kitchen", HouseKitchen.Room, "South", KitchenWestX, KitchenSouthZ, KitchenEastX, KitchenSouthZ, Vector3.forward, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),

            // Rule 3.19: the bedroom's and the suite rooms' north and south walls are unbroken.
            new Span("MasterBedroom", HouseMasterSuite.BedroomRoom, "North", BedroomWestX, BedroomNorthZ, BedroomEastX, BedroomNorthZ, Vector3.back, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterBedroom", HouseMasterSuite.BedroomRoom, "South", BedroomWestX, BedroomSouthZ, BedroomEastX, BedroomSouthZ, Vector3.forward, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterBath", HouseMasterBathCloset.BathRoom, "North", SuiteWestX, BathNorthZ, SuiteEastX, BathNorthZ, Vector3.back, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterBath", HouseMasterBathCloset.BathRoom, "South", SuiteWestX, BathSouthZ, SuiteEastX, BathSouthZ, Vector3.forward, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterBath", HouseMasterBathCloset.BathRoom, "East", SuiteEastX, BathSouthZ, SuiteEastX, BathNorthZ, Vector3.left, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterCloset", HouseMasterBathCloset.ClosetRoom, "North", SuiteWestX, ClosetNorthZ, SuiteEastX, ClosetNorthZ, Vector3.back, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterCloset", HouseMasterBathCloset.ClosetRoom, "South", SuiteWestX, ClosetSouthZ, SuiteEastX, ClosetSouthZ, Vector3.forward, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
            new Span("MasterCloset", HouseMasterBathCloset.ClosetRoom, "East", SuiteEastX, ClosetSouthZ, SuiteEastX, ClosetNorthZ, Vector3.left, LowCeiling, TrimKind.BASEBOARD, TrimKind.CROWN),
        }
            .Concat(WallAlongZ("GreatRoom", HouseBuilder.GreatRoom, "West", -GreatHalfX, GreatSouthZ, GreatNorthZ, Vector3.right, Ceiling, SideDoors(-1f)))
            .Concat(WallAlongZ("GreatRoom", HouseBuilder.GreatRoom, "East", GreatHalfX, GreatSouthZ, GreatNorthZ, Vector3.left, Ceiling, SideDoors(1f)))
            .Concat(WallAlongZ("Kitchen", HouseKitchen.Room, "West", KitchenWestX, KitchenSouthZ, KitchenNorthZ, Vector3.right, LowCeiling, GarageDoorZ))
            .Concat(WallAlongZ("Kitchen", HouseKitchen.Room, "East", KitchenEastX, KitchenSouthZ, KitchenNorthZ, Vector3.left, LowCeiling, SideDoors(-1f)))
            .Concat(WallAlongZ("MasterBedroom", HouseMasterSuite.BedroomRoom, "West", BedroomWestX, BedroomSouthZ, BedroomNorthZ, Vector3.right, LowCeiling, SideDoors(1f)))
            .Concat(WallAlongZ("MasterBedroom", HouseMasterSuite.BedroomRoom, "East", BedroomEastX, BedroomSouthZ, BedroomNorthZ, Vector3.left, LowCeiling, ClosetDoorZ, BathDoorZ))
            .Concat(WallAlongZ("MasterBath", HouseMasterBathCloset.BathRoom, "West", SuiteWestX, BathSouthZ, BathNorthZ, Vector3.right, LowCeiling, BathDoorZ))
            .Concat(WallAlongZ("MasterCloset", HouseMasterBathCloset.ClosetRoom, "West", SuiteWestX, ClosetSouthZ, ClosetNorthZ, Vector3.right, LowCeiling, ClosetDoorZ))
            .ToArray();

        /// <summary>The centers along z of the Great Room's side-wall doors on one side (-1 west, +1 east).</summary>
        private static float[] SideDoors(float side) => HouseSideWalls.Doors.Where(d => d.Side * side > 0f).Select(d => d.Z).ToArray();

        /// <summary>
        /// One wall along z at <paramref name="x"/> from <paramref name="south"/> to <paramref name="north"/>: a crown over its full length
        /// named <paramref name="wall"/>, and baseboards broken at each door's casing edges (rule 3.11.3), numbered south to north when
        /// the wall has a door. Doors outside the wall's length are ignored, so a Great Room door list serves the room beside it.
        /// </summary>
        private static IEnumerable<Span> WallAlongZ(string room, string roomId, string wall, float x, float south, float north, Vector3 inward, float ceiling, params float[] doors)
        {
            var inside = doors.Where(z => z > south && z < north).OrderBy(z => z).ToArray();
            var from = south;
            for (var i = 0; i < inside.Length; i++)
            {
                yield return new Span(room, roomId, $"{wall}{i + 1}", x, from, x, inside[i] - HouseSideWalls.CasingHalfWidth, inward, ceiling, TrimKind.BASEBOARD);
                from = inside[i] + HouseSideWalls.CasingHalfWidth;
            }

            var last = inside.Length == 0 ? wall : $"{wall}{inside.Length + 1}";
            yield return new Span(room, roomId, last, x, from, x, north, inward, ceiling, TrimKind.BASEBOARD);
            yield return new Span(room, roomId, wall, x, south, x, north, inward, ceiling, TrimKind.CROWN);
        }

        /// <summary>
        /// Rule 3.23.4: the runs of one indoor plan's four walls, named <c>&lt;Root&gt;Baseboard&lt;Wall&gt;&lt;n&gt;</c> and
        /// <c>&lt;Root&gt;Crown&lt;Wall&gt;&lt;n&gt;</c> and numbered along the wall from its least coordinate. Both trims skip the plan's open
        /// spans; the baseboard also breaks at each door gap; the crown sits at the plan's ceiling.
        /// </summary>
        private static IEnumerable<Span> PlanSpans(RoomPlan plan)
        {
            foreach (var side in Sides)
            {
                var alongX = side == WallSide.SOUTH || side == WallSide.NORTH;
                var start = alongX ? plan.MinX : plan.MinZ;
                var end = alongX ? plan.MaxX : plan.MaxZ;
                var face = side switch
                {
                    WallSide.SOUTH => plan.MinZ,
                    WallSide.NORTH => plan.MaxZ,
                    WallSide.WEST => plan.MinX,
                    _ => plan.MaxX,
                };
                var inward = side switch
                {
                    WallSide.SOUTH => Vector3.forward,
                    WallSide.NORTH => Vector3.back,
                    WallSide.WEST => Vector3.right,
                    _ => Vector3.left,
                };
                var wall = side switch
                {
                    WallSide.SOUTH => "South",
                    WallSide.NORTH => "North",
                    WallSide.WEST => "West",
                    _ => "East",
                };
                var open = plan.Open.Where(o => o.Side == side).Select(o => (From: Mathf.Min(o.From, o.To), To: Mathf.Max(o.From, o.To))).ToArray();
                var doors = plan.Doors.Where(d => d.Side == side).Select(d => (From: d.Center - d.HalfWidth, To: d.Center + d.HalfWidth));
                var pieces = new[]
                {
                    (Kind: TrimKind.BASEBOARD, Pieces: Subtract(start, end, open.Concat(doors))),
                    (Kind: TrimKind.CROWN, Pieces: Subtract(start, end, open)),
                };
                foreach (var (kind, runs) in pieces)
                {
                    for (var i = 0; i < runs.Count; i++)
                    {
                        var (from, to) = runs[i];
                        yield return alongX
                            ? new Span(plan.Root, plan.RoomId, $"{wall}{i + 1}", from, face, to, face, inward, plan.Ceiling, kind)
                            : new Span(plan.Root, plan.RoomId, $"{wall}{i + 1}", face, from, face, to, inward, plan.Ceiling, kind);
                    }
                }
            }
        }

        /// <summary>The pieces of <paramref name="start"/> to <paramref name="end"/> left by removing every cut, in order, each at least <see cref="MinimumRun"/> long.</summary>
        private static List<(float From, float To)> Subtract(float start, float end, IEnumerable<(float From, float To)> cuts)
        {
            var pieces = new List<(float From, float To)>();
            var from = start;
            foreach (var (cutFrom, cutTo) in cuts.OrderBy(cut => cut.From))
            {
                if (Mathf.Min(cutFrom, end) - from >= MinimumRun)
                {
                    pieces.Add((from, Mathf.Min(cutFrom, end)));
                }

                from = Mathf.Max(from, cutTo);
            }

            if (end - from >= MinimumRun)
            {
                pieces.Add((from, end));
            }

            return pieces;
        }

        /// <summary>The runs of every indoor plan of <see cref="HouseRooms.All"/>.</summary>
        private static IEnumerable<Span> AllPlanSpans() => HouseRooms.All.Where(plan => !plan.Outdoors).SelectMany(plan => PlanSpans(plan));

        /// <summary>
        /// Gives each room shell of <see cref="Rooms"/> and of every indoor plan its <see cref="RoomAuthoring"/> and replaces the scene's
        /// root <c>Trim</c> with every run of <see cref="Spans"/> and of the plans.
        /// </summary>
        internal static void Build(Scene scene)
        {
            ConfigureRooms(scene);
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
            foreach (var span in Spans.Concat(AllPlanSpans()))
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

        /// <summary>
        /// Rules 3.22.2 and 3.23.4: adds or updates the <see cref="RoomAuthoring"/> on each shell of <see cref="Rooms"/> and of every indoor
        /// plan of <see cref="HouseRooms.All"/> under the root <c>House</c>; a plan's open length is the sum of its open spans.
        /// </summary>
        private static void ConfigureRooms(Scene scene)
        {
            var house = scene.GetRootGameObjects().FirstOrDefault(go => go.name == HouseName);
            if (house == null)
            {
                throw new System.InvalidOperationException("The house has no root House; HouseBuilder.Rebuild builds it.");
            }

            foreach (var (shellName, roomId, min, max, open) in Rooms)
            {
                ConfigureRoom(house.transform, shellName, roomId, min, max, open);
            }

            foreach (var plan in HouseRooms.All.Where(p => !p.Outdoors))
            {
                var open = plan.Open.Sum(span => Mathf.Abs(span.To - span.From));
                ConfigureRoom(house.transform, plan.Root, plan.RoomId, new Vector3(plan.MinX, 0f, plan.MinZ), new Vector3(plan.MaxX, plan.Ceiling, plan.MaxZ), open);
            }
        }

        /// <summary>Adds or updates the <see cref="RoomAuthoring"/> on <c>House/<paramref name="shellName"/></c>, throwing when the shell is missing.</summary>
        private static void ConfigureRoom(Transform house, string shellName, string roomId, Vector3 min, Vector3 max, float open)
        {
            var shell = house.Find(shellName);
            if (shell == null)
            {
                throw new System.InvalidOperationException($"The house has no {HouseName}/{shellName}; build every room before HouseTrim.");
            }

            var room = shell.GetComponent<RoomAuthoring>();
            if (room == null)
            {
                room = shell.gameObject.AddComponent<RoomAuthoring>();
            }

            // The hair's room reveal reads the same interior (docs/specs/28-hair-at-scale.md rule 3.1.4).
            var volume = shell.GetComponent<Golden.Presentation.Hair.HairRoomVolume>();
            if (volume == null)
            {
                volume = shell.gameObject.AddComponent<Golden.Presentation.Hair.HairRoomVolume>();
            }

            volume.Configure(roomId, min, max);
            EditorUtility.SetDirty(volume);
            var authoring = new SerializedObject(room);
            authoring.FindProperty("roomId").stringValue = roomId;
            authoring.FindProperty("interiorMin").vector3Value = min;
            authoring.FindProperty("interiorMax").vector3Value = max;
            authoring.FindProperty("openLength").floatValue = open;
            authoring.ApplyModifiedPropertiesWithoutUndo();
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
            run.transform.localPosition = ((span.From + span.To) / 2f) + (Vector3.up * span.Ceiling);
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
