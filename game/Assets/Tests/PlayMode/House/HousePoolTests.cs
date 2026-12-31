using System.Collections;
using System.Linq;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8 and legs HOUSE-18 and HOUSE-19: the indoor pool room of rule 3.26.</summary>
    public sealed class HousePoolTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string ShellPath = "/House/Pool";
        private const string FurniturePath = "/PoolFurniture";
        private const string LightsPath = "/Lighting/Pool";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -35.0f;
        private const float East = -19.0f;
        private const float South = 13.8f;
        private const float North = 29.7f;
        private const float Height = 3.6576f;
        private const float Wall = 0.2f;

        // Rule 3.22.4: the windows run from 0.15 to 3.45 m, clear of the baseboard and the crown.
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;

        // Rule 3.26.2: the pool, its surface and the stop over it.
        private const float PoolWest = -31.0f;
        private const float PoolEast = -23.0f;
        private const float PoolSouth = 19.5f;
        private const float PoolNorth = 24.0f;
        private const float SurfaceY = -0.15f;
        private const float StopTop = 2.5f;

        // Rule 3.26.2: at least 4 m of deck between the water and every wall.
        private const float LeastDeck = 4.0f;

        // Rule 3.26.3: the slide's chute pieces turn one way, each less than this from the last.
        private const float MostChuteTurn = 25f;
        private const int LeastChuteSegments = 16;
        private const float ChuteJoinGap = 0.05f;

        // The player's capsule (Player.prefab's CharacterController).
        private const float PlayerRadius = 0.35f;
        private const float PlayerHeight = 1.8f;

        // Rule 3.23.5: 1.2 m clear in front of the pool door (x -22.2 in the south wall) and the garden door (z 24.0 in the west wall).
        private const float PoolDoorX = -22.2f;
        private const float GardenDoorZ = 24.0f;
        private const float DoorCasingHalfWidth = 0.5372f;
        private const float DoorClearance = 1.2f;

        private const int LeastBottles = 12;
        private const int LeastBottleColors = 3;
        private const int DownlightCount = 32;
        private const float WallClearance = 0.6f;

        /// <summary>A point over the south deck, under the ceiling, between the loungers and the pool, with a window on every side.</summary>
        private static Vector3 Middle => new Vector3(-26.0f, 3.0f, 18.2f);

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.26.3: every furniture piece, each with one collider on its root.</summary>
        private static (string Name, FurnitureKind Kind)[] FurniturePieces() => new[]
        {
            ("PoolDivingBoard", FurnitureKind.POOL_DIVING_BOARD),
            ("PoolSlide", FurnitureKind.POOL_SLIDE),
            ("PoolLounger1", FurnitureKind.POOL_LOUNGER),
            ("PoolLounger2", FurnitureKind.POOL_LOUNGER),
            ("PoolLounger3", FurnitureKind.POOL_LOUNGER),
            ("PoolLounger4", FurnitureKind.POOL_LOUNGER),
            ("PoolChair1", FurnitureKind.POOL_CHAIR),
            ("PoolChair2", FurnitureKind.POOL_CHAIR),
            ("PoolChair3", FurnitureKind.POOL_CHAIR),
            ("PoolChair4", FurnitureKind.POOL_CHAIR),
            ("PoolSideTable1", FurnitureKind.POOL_SIDE_TABLE),
            ("PoolSideTable2", FurnitureKind.POOL_SIDE_TABLE),
            ("PoolStorageBin1", FurnitureKind.POOL_STORAGE_BIN),
            ("PoolStorageBin2", FurnitureKind.POOL_STORAGE_BIN),
            ("PoolStorageBin3", FurnitureKind.POOL_STORAGE_BIN),
            ("PoolBarCounter", FurnitureKind.POOL_BAR_COUNTER),
            ("PoolBarStool1", FurnitureKind.POOL_BAR_STOOL),
            ("PoolBarStool2", FurnitureKind.POOL_BAR_STOOL),
            ("PoolBarStool3", FurnitureKind.POOL_BAR_STOOL),
            ("PoolBarShelves", FurnitureKind.POOL_BAR_SHELVES),
        };

        /// <summary>Rule 3.26.1: each exterior wall's name, the plane its windows stand in, and whether that plane is a z (the north and south walls).</summary>
        private static (string Wall, float Plane, bool AtZ)[] ExteriorWalls() => new[]
        {
            ("North", North + (Wall / 2f), true),
            ("South", South - (Wall / 2f), true),
            ("West", West - (Wall / 2f), false),
            ("East", East + (Wall / 2f), false),
        };

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private static GameObject Find(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"the house has no {path}");
            return found;
        }

        /// <summary>The nearest Environment hit from <paramref name="origin"/> along <paramref name="direction"/>.</summary>
        private static RaycastHit Nearest(Vector3 origin, Vector3 direction)
        {
            Assert.IsTrue(
                Physics.Raycast(origin, direction, out var hit, RayLength, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                $"a ray from {origin} along {direction} meets nothing");
            return hit;
        }

        private static void AssertInsideRoom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{name} reaches past the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, East + Tolerance, $"{name} reaches past the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, South - Tolerance, $"{name} reaches past the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, North + Tolerance, $"{name} reaches past the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the deck: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height + Tolerance, $"{name} reaches over the ceiling: {bounds}");
        }

        private static bool Overlaps(Bounds bounds, float minX, float maxX, float minZ, float maxZ) =>
            bounds.max.x > minX && bounds.min.x < maxX && bounds.max.z > minZ && bounds.min.z < maxZ;

        [UnityTest]
        public IEnumerator RaysFromTheRoomMeetTheShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "Floor", "Ceiling", "WallNorth1", "WallSouth1", "WallWest1", "WallEast1", "WallWestHeader", "OpeningPoolGarden" })
            {
                Find($"{ShellPath}/{part}");
            }

            Assert.AreEqual(West, Nearest(Middle, Vector3.left).point.x, Tolerance, "the west wall's face");
            Assert.AreEqual(East, Nearest(Middle, Vector3.right).point.x, Tolerance, "the east wall's face");
            Assert.AreEqual(South, Nearest(Middle, Vector3.back).point.z, Tolerance, "the south wall's face");
            Assert.AreEqual(North, Nearest(Middle, Vector3.forward).point.z, Tolerance, "the north wall's face");
            Assert.AreEqual(Height, Nearest(Middle, Vector3.up).point.y, Tolerance, "the ceiling");
            Assert.AreEqual(0f, Nearest(Middle, Vector3.down).point.y, Tolerance, "the deck");

            // Under the water the basin's floor falls from the shallow end to the deep end.
            var shallow = Nearest(new Vector3(-24.5f, -0.5f, 21.75f), Vector3.down).point.y;
            var deep = Nearest(new Vector3(-30.0f, -0.5f, 21.75f), Vector3.down).point.y;
            Assert.AreEqual(SurfaceY - 1.2f, shallow, Tolerance, "the shallow end's floor");
            Assert.AreEqual(SurfaceY - 2.7f, deep, Tolerance, "the deep end's floor");
        }

        [UnityTest]
        public IEnumerator EveryExteriorWallHoldsFloorToCeilingWindowsWithTheirStops()
        {
            yield return _player.Load(Scene, false);
            var shell = Find(ShellPath).transform;
            foreach (var (wall, plane, atZ) in ExteriorWalls())
            {
                var windows = shell.Cast<Transform>().Where(t => t.name.StartsWith($"PoolWindow{wall}", System.StringComparison.Ordinal)).ToArray();
                Assert.IsNotEmpty(windows, $"the {wall} wall has no window");
                foreach (var window in windows)
                {
                    var glass = window.Find("Glass");
                    Assert.IsNotNull(glass, $"{window.name} has no Glass");
                    var bounds = glass.GetComponent<Renderer>().bounds;
                    Assert.AreEqual(WindowSill, bounds.min.y, Tolerance, $"{window.name}'s sill: {bounds}");
                    Assert.AreEqual(WindowHead, bounds.max.y, Tolerance, $"{window.name}'s head: {bounds}");
                    Assert.AreEqual(plane, atZ ? bounds.center.z : bounds.center.x, Tolerance, $"{window.name}'s plane: {bounds}");
                    Assert.Greater(atZ ? bounds.size.x : bounds.size.z, 0.9f, $"{window.name}'s width: {bounds}");
                    HouseWindowStops.AssertStop(window.gameObject, bounds);
                }
            }

            // The south wall's windows stand west of the pool hall; its piece east of the hall backs onto the game room.
            foreach (Transform window in shell)
            {
                if (window.name.StartsWith("PoolWindowSouth", System.StringComparison.Ordinal))
                {
                    Assert.Less(window.Find("Glass").GetComponent<Renderer>().bounds.max.x, -23.4f, $"{window.name} reaches the pool hall");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheWaterLiesBelowTheDeckOverThePool()
        {
            yield return _player.Load(Scene, false);
            var water = Find($"{ShellPath}/PoolWater");
            Assert.AreEqual(SurfaceY, water.transform.position.y, Tolerance, "the water's surface");
            Assert.IsEmpty(water.GetComponentsInChildren<Collider>(), "the water holds a collider");
            var bounds = water.GetComponent<Renderer>().bounds;
            Assert.AreEqual(PoolWest, bounds.min.x, 0.01f, $"the water's west edge: {bounds}");
            Assert.AreEqual(PoolEast, bounds.max.x, 0.01f, $"the water's east edge: {bounds}");
            Assert.AreEqual(PoolSouth, bounds.min.z, 0.01f, $"the water's south edge: {bounds}");
            Assert.AreEqual(PoolNorth, bounds.max.z, 0.01f, $"the water's north edge: {bounds}");
            Assert.IsTrue(water.GetComponent<Renderer>().sharedMaterial.renderQueue >= 3000, "the water's material is not transparent");
            Assert.GreaterOrEqual(bounds.min.x - West, LeastDeck - 0.01f, "the west deck");
            Assert.GreaterOrEqual(East - bounds.max.x, LeastDeck - 0.01f, "the east deck");
            Assert.GreaterOrEqual(bounds.min.z - South, LeastDeck - 0.01f, "the south deck");
            Assert.GreaterOrEqual(North - bounds.max.z, LeastDeck - 0.01f, "the north deck");
        }

        [UnityTest]
        public IEnumerator AnInvisibleStopOverTheWaterKeepsThePlayerOnTheDeck()
        {
            yield return _player.Load(Scene, false);
            var stop = Find($"{ShellPath}/WaterStop");
            Assert.IsNull(stop.GetComponent<Renderer>(), "the water's stop has a renderer");
            Assert.AreEqual(EnvironmentLayer, stop.layer, "the water's stop layer");
            var collider = stop.GetComponent<BoxCollider>();
            Assert.IsNotNull(collider, "the water's stop has no BoxCollider");
            Assert.IsFalse(collider.isTrigger, "the water's stop is a trigger");
            var bounds = collider.bounds;
            Assert.AreEqual(SurfaceY, bounds.min.y, Tolerance, $"the stop's bottom: {bounds}");
            Assert.AreEqual(StopTop, bounds.max.y, Tolerance, $"the stop's top: {bounds}");
            Assert.AreEqual(PoolWest, bounds.min.x, Tolerance, $"the stop's west edge: {bounds}");
            Assert.AreEqual(PoolEast, bounds.max.x, Tolerance, $"the stop's east edge: {bounds}");
            Assert.AreEqual(PoolSouth, bounds.min.z, Tolerance, $"the stop's south edge: {bounds}");
            Assert.AreEqual(PoolNorth, bounds.max.z, Tolerance, $"the stop's north edge: {bounds}");

            // The player's capsule, standing on the south deck, swept toward the pool's center meets the stop at the edge.
            var feet = new Vector3(-23.0f, 0.05f, 17.4f);
            var center = new Vector3((PoolWest + PoolEast) / 2f, feet.y, (PoolSouth + PoolNorth) / 2f);
            var bottom = feet + (Vector3.up * PlayerRadius);
            var top = feet + (Vector3.up * (PlayerHeight - PlayerRadius));
            Assert.IsTrue(
                Physics.CapsuleCast(bottom, top, PlayerRadius, (center - feet).normalized, out var hit, RayLength, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                "the player's capsule meets nothing on its way to the pool's center");
            Assert.AreSame(collider, hit.collider, $"the player's capsule meets {hit.collider.name} before the water");
        }

        [UnityTest]
        public IEnumerator EveryPieceStandsInThePoolRoomWithOneColliderOnItsRootAndClearOfTheDoors()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind) in FurniturePieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
                var authoring = piece.GetComponent<FurnitureAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(name, authoring.Label, name);
                Assert.IsTrue(piece.isStatic, $"{name} is not static");

                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, piece.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);
                var bounds = colliders[0].bounds;
                AssertInsideRoom(bounds, name);

                Assert.IsFalse(
                    Overlaps(bounds, PoolDoorX - DoorCasingHalfWidth, PoolDoorX + DoorCasingHalfWidth, South, South + DoorClearance),
                    $"{name} stands in front of the pool door: {bounds}");
                Assert.IsFalse(
                    Overlaps(bounds, West, West + DoorClearance, GardenDoorZ - DoorCasingHalfWidth, GardenDoorZ + DoorCasingHalfWidth),
                    $"{name} stands in front of the garden door: {bounds}");
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
                {
                    AssertInsideRoom(renderer.bounds, $"{name}/{renderer.name}");
                }
            }

            Assert.AreEqual(FurniturePieces().Length, Find(FurniturePath).transform.childCount, "PoolFurniture holds pieces rule 3.26.3 does not list");
        }

        [UnityTest]
        public IEnumerator TheSlidesChuteIsOneSmoothCurveThatFallsIntoTheShallowEndWithoutDippingBelowTheDeck()
        {
            yield return _player.Load(Scene, false);
            var slide = Find($"{FurniturePath}/PoolSlide").transform;
            var segments = slide.Cast<Transform>()
                .Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, "^Chute[0-9]+$"))
                .OrderBy(t => int.Parse(t.name.Substring("Chute".Length), System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
            Assert.GreaterOrEqual(segments.Length, LeastChuteSegments, "the chute's pieces");

            var turnSign = 0f;
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                var bounds = segment.GetComponent<Renderer>().bounds;
                var overWater = bounds.center.x > PoolWest && bounds.center.x < PoolEast && bounds.center.z > PoolSouth && bounds.center.z < PoolNorth;
                if (!overWater)
                {
                    Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{segment.name} dips below the deck: {bounds}");
                }

                // The bed tilts only along its direction of travel: its width stays level.
                Assert.AreEqual(0f, segment.right.y, 0.001f, $"{segment.name} rolls");
                if (i == 0)
                {
                    continue;
                }

                var previous = segments[i - 1];
                Assert.Less(segment.position.y, previous.position.y, $"{segment.name} does not fall from {previous.name}");

                var from = Vector3.ProjectOnPlane(previous.forward, Vector3.up);
                var to = Vector3.ProjectOnPlane(segment.forward, Vector3.up);
                var turn = Vector3.SignedAngle(from, to, Vector3.up);
                Assert.Less(Mathf.Abs(turn), MostChuteTurn, $"{segment.name} turns {turn} degrees from {previous.name}");
                Assert.Greater(Mathf.Abs(turn), 0.01f, $"{segment.name} runs straight on from {previous.name}");
                if (turnSign == 0f)
                {
                    turnSign = Mathf.Sign(turn);
                }

                Assert.AreEqual(turnSign, Mathf.Sign(turn), $"{segment.name} turns back against the curve");

                // Each piece starts where the last one ends.
                var previousEnd = previous.position + (previous.forward * (previous.lossyScale.z / 2f));
                var start = segment.position - (segment.forward * (segment.lossyScale.z / 2f));
                Assert.Less(Vector3.Distance(previousEnd, start), ChuteJoinGap, $"a gap opens between {previous.name} and {segment.name}");
            }

            // The chute ends over the shallow (east) half of the water, just above its surface.
            var last = segments[segments.Length - 1];
            var end = last.position + (last.forward * (last.lossyScale.z / 2f));
            Assert.Greater(end.x, (PoolWest + PoolEast) / 2f, $"the chute ends at {end}, west of the shallow end");
            Assert.Less(end.x, PoolEast, $"the chute ends at {end}, past the water's east edge");
            Assert.Greater(end.z, PoolSouth, $"the chute ends at {end}, south of the water");
            Assert.Less(end.z, PoolNorth, $"the chute ends at {end}, north of the water");
            Assert.Greater(end.y, SurfaceY, $"the chute ends under the water at {end}");
            Assert.Less(end.y, SurfaceY + 0.6f, $"the chute ends high over the water at {end}");
        }

        [UnityTest]
        public IEnumerator TheBarShelvesHoldBacklitRowsOfCocktailBottlesInSeveralColors()
        {
            yield return _player.Load(Scene, false);
            var shelves = Find($"{FurniturePath}/PoolBarShelves").transform;
            var bottles = shelves.Cast<Transform>().Where(t => t.name.StartsWith("Bottle", System.StringComparison.Ordinal)).ToArray();
            Assert.GreaterOrEqual(bottles.Length, LeastBottles, "bottles on the bar's shelves");
            var colors = bottles.Select(b => b.Find("Body").GetComponent<Renderer>().sharedMaterial).Distinct().Count();
            Assert.GreaterOrEqual(colors, LeastBottleColors, "the bottles' colors");
            var shapes = bottles.Select(b => (b.Find("Body").GetComponent<MeshFilter>().sharedMesh.name, Mathf.Round(b.Find("Body").GetComponent<Renderer>().bounds.size.y * 100f))).Distinct().Count();
            Assert.GreaterOrEqual(shapes, 3, "the bottles' shapes");

            var backlights = shelves.Cast<Transform>().Where(t => t.name.StartsWith("Backlight", System.StringComparison.Ordinal)).ToArray();
            Assert.IsNotEmpty(backlights, "the bar's shelves have no backlight");
            foreach (var strip in backlights)
            {
                Assert.IsTrue(strip.GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{strip.name} does not glow");
            }
        }

        [UnityTest]
        public IEnumerator DownlightsHangOnAGridClearOfTheWalls()
        {
            yield return _player.Load(Scene, false);
            var lights = Find(LightsPath).GetComponentsInChildren<Light>();
            Assert.AreEqual(DownlightCount, lights.Length, "the pool room's downlights");
            foreach (var light in lights)
            {
                var p = light.transform.position;
                Assert.Greater(p.x, West + WallClearance, $"{light.name} is near the west wall");
                Assert.Less(p.x, East - WallClearance, $"{light.name} is near the east wall");
                Assert.Greater(p.z, South + WallClearance, $"{light.name} is near the south wall");
                Assert.Less(p.z, North - WallClearance, $"{light.name} is near the north wall");
                Assert.Less(p.y, Height, $"{light.name} is above the ceiling");
            }
        }
    }
}
