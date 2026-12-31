using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md legs HOUSE-18 and HOUSE-19: the outdoor walled garden of rule 3.25, grown over the garage's old ground.</summary>
    public sealed class HouseGardenTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-garden";
        private const string RootPath = "/Garden";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.01f;

        // Rule 3.23.2: the garden's bounds.
        private const float West = -51.0f;
        private const float East = -35.2f;
        private const float South = 2.7f;
        private const float North = 29.7f;
        private const float CenterX = (West + East) / 2f;
        private const float CenterZ = (South + North) / 2f;

        // Rule 3.23.5: the garage door's center along the south side and the pool door's along the east side.
        private const float GarageDoorX = -39.0f;
        private const float PoolDoorZ = 24.0f;

        // Rule 3.25.1: the border hedge and its 1.6 m door gaps.
        private const float BorderHeight = 1.8f;
        private const float BorderDepth = 1.0f;
        private const float GapHalfWidth = 0.8f;
        private const float MazeHeight = 1.2f;
        private const float GapMargin = 0.05f;
        private const float SampleStep = 0.2f;
        private const float RayTop = 2.5f;

        /// <summary>The exterior ground's top (rule 3.17.2), which the lawn's top at y 0 stands above.</summary>
        private const float GroundTop = -0.02f;

        // Rule 3.25.2: the paths at least 1.6 m wide, walked by the player's capsule.
        private const float PlayerRadius = 0.35f;
        private const float WideRadius = 0.78f;
        private const float CapsuleLow = 0.4f;
        private const float WideLow = 0.85f;
        private const float CapsuleHigh = 1.4f;
        private const float ReachFountain = 1.0f;

        // Rule 3.25.2: the fountain, the benches and the topiaries.
        private const float BasinDiameter = 4.0f;
        private const int LeastBenches = 5;
        private const int MostBenches = 8;
        private const int LeastTopiaries = 6;
        private const int MostTopiaries = 10;
        private const float LeastTopiaryHeight = 2.5f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>The walk from the garage door: north through the gap, west along the south lane, north up the west band and in at the ring's west gap.</summary>
        private static Vector3[] GaragePath() => new[]
        {
            new Vector3(GarageDoorX, 0f, 3.2f),
            new Vector3(GarageDoorX, 0f, 5.65f),
            new Vector3(-49.05f, 0f, 5.65f),
            new Vector3(-49.05f, 0f, CenterZ),
            new Vector3(-46.0f, 0f, CenterZ),
        };

        /// <summary>The walk from the pool door: west through the gap, north past the cross hedge's east end, west along the north lane and south through the cross's and the ring's north gaps.</summary>
        private static Vector3[] PoolPath() => new[]
        {
            new Vector3(-35.8f, 0f, PoolDoorZ),
            new Vector3(-37.25f, 0f, PoolDoorZ),
            new Vector3(-37.25f, 0f, 27.1f),
            new Vector3(CenterX, 0f, 27.1f),
            new Vector3(CenterX, 0f, 19.1f),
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

        /// <summary>The height a ray straight down from <see cref="RayTop"/> at (x, z) first meets on Environment.</summary>
        private static float TopAt(float x, float z)
        {
            Assert.IsTrue(
                Physics.Raycast(new Vector3(x, RayTop, z), Vector3.down, out var hit, RayTop + 1f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                $"a ray down at ({x}, {z}) meets nothing");
            return hit.point.y;
        }

        private static void AssertInsideGarden(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{name} reaches past the garden's west side: {bounds}");
            Assert.LessOrEqual(bounds.max.x, East + Tolerance, $"{name} reaches past the garden's east side: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, South - Tolerance, $"{name} reaches past the garden's south side: {bounds}");
            Assert.LessOrEqual(bounds.max.z, North + Tolerance, $"{name} reaches past the garden's north side: {bounds}");
        }

        [UnityTest]
        public IEnumerator TheLawnHasAColliderOverTheWholeRectangleAboveTheGround()
        {
            yield return _player.Load(Scene, false);
            var lawn = Find($"{RootPath}/Lawn");
            Assert.AreEqual(EnvironmentLayer, lawn.layer, "the lawn's layer");
            var collider = lawn.GetComponent<BoxCollider>();
            Assert.IsNotNull(collider, "the lawn has no collider");
            var bounds = collider.bounds;
            Assert.AreEqual(West, bounds.min.x, Tolerance, "the lawn's west edge");
            Assert.AreEqual(East, bounds.max.x, Tolerance, "the lawn's east edge");
            Assert.AreEqual(South, bounds.min.z, Tolerance, "the lawn's south edge");
            Assert.AreEqual(North, bounds.max.z, Tolerance, "the lawn's north edge");
            Assert.AreEqual(0f, bounds.max.y, Tolerance, "the lawn's top");
            Assert.Greater(bounds.max.y, GroundTop + Tolerance, "the lawn's top stands above the exterior ground");
            Assert.AreEqual(DecorKind.GROUND, lawn.GetComponent<DecorAuthoring>().Kind, "the lawn's kind");
            Assert.AreEqual(Room, lawn.GetComponent<DecorAuthoring>().RoomId, "the lawn's room");
            Assert.AreEqual(0f, TopAt(-49.05f, 5.65f), Tolerance, "the lawn in the south-west corner of the walk");
            Assert.AreEqual(0f, TopAt(-37.25f, 27.1f), Tolerance, "the lawn in the north-east corner of the walk");
        }

        [UnityTest]
        public IEnumerator TheBorderHedgeEnclosesTheRectangleWithGapsOnlyAtTheTwoDoors()
        {
            yield return _player.Load(Scene, false);
            var mid = BorderDepth / 2f;
            for (var x = West + SampleStep / 2f; x < East; x += SampleStep)
            {
                AssertBorder(x, South + mid, Mathf.Abs(x - GarageDoorX), $"the south hedge at x {x}");
                AssertBorder(x, North - mid, float.MaxValue, $"the north hedge at x {x}");
            }

            for (var z = South + SampleStep / 2f; z < North; z += SampleStep)
            {
                AssertBorder(West + mid, z, float.MaxValue, $"the west hedge at z {z}");
                AssertBorder(East - mid, z, Mathf.Abs(z - PoolDoorZ), $"the east hedge at z {z}");
            }

            // The hedge is 1.0 m deep: just inside its inner face the ray meets something lower than the border.
            Assert.AreEqual(BorderHeight, TopAt(CenterX, South + BorderDepth - GapMargin), Tolerance, "the south hedge's inner edge");
            Assert.Less(TopAt(CenterX, South + BorderDepth + GapMargin), BorderHeight - Tolerance, "inside the south hedge's inner face");
            Assert.AreEqual(BorderHeight, TopAt(West + BorderDepth - GapMargin, CenterZ), Tolerance, "the west hedge's inner edge");
            Assert.Less(TopAt(West + BorderDepth + GapMargin, CenterZ), BorderHeight - Tolerance, "inside the west hedge's inner face");

            foreach (var hedge in Find($"{RootPath}/Border").GetComponentsInChildren<DecorAuthoring>())
            {
                Assert.AreEqual(DecorKind.GARDEN_HEDGE, hedge.Kind, $"{hedge.name}'s kind");
                Assert.IsNotNull(hedge.GetComponent<BoxCollider>(), $"{hedge.name} has no collider");
                Assert.AreEqual(EnvironmentLayer, hedge.gameObject.layer, $"{hedge.name}'s layer");
            }
        }

        /// <summary>At a point on the hedge's center line, <paramref name="fromDoor"/> from a door's center: the lawn in the gap, the hedge's top elsewhere.</summary>
        private static void AssertBorder(float x, float z, float fromDoor, string what)
        {
            if (fromDoor < GapHalfWidth - GapMargin)
            {
                Assert.AreEqual(0f, TopAt(x, z), Tolerance, $"{what} lies in a door's gap and meets more than the lawn");
            }
            else if (fromDoor > GapHalfWidth + GapMargin)
            {
                Assert.AreEqual(BorderHeight, TopAt(x, z), Tolerance, $"{what} is not 1.8 m of hedge");
            }
        }

        [UnityTest]
        public IEnumerator TheTieredFountainStandsAtTheCenterWithItsBasinCollider()
        {
            yield return _player.Load(Scene, false);
            var fountain = Find($"{RootPath}/Fountain");
            Assert.AreEqual(CenterX, fountain.transform.position.x, Tolerance, "the fountain's x");
            Assert.AreEqual(CenterZ, fountain.transform.position.z, Tolerance, "the fountain's z");
            var decor = fountain.GetComponent<DecorAuthoring>();
            Assert.IsNotNull(decor, "the fountain has no DecorAuthoring");
            Assert.AreEqual(DecorKind.GARDEN_FOUNTAIN, decor.Kind, "the fountain's kind");
            foreach (var part in new[] { "Basin", "Water", "Tier1", "Tier2", "Finial" })
            {
                var child = fountain.transform.Find(part);
                Assert.IsNotNull(child, $"the fountain has no {part}");
                Assert.IsNull(child.GetComponent<Collider>(), $"the fountain's {part} holds a collider");
            }

            var tier1 = fountain.transform.Find("Tier1").GetComponent<Renderer>().bounds;
            var tier2 = fountain.transform.Find("Tier2").GetComponent<Renderer>().bounds;
            var finial = fountain.transform.Find("Finial").GetComponent<Renderer>().bounds;
            Assert.Greater(tier2.min.y, tier1.max.y, "the upper tier stands over the lower");
            Assert.Greater(finial.min.y, tier2.max.y, "the finial crowns the upper tier");
            Assert.Less(tier2.size.x, tier1.size.x, "the upper tier is the smaller");

            var collider = fountain.GetComponent<BoxCollider>();
            Assert.IsNotNull(collider, "the fountain has no collider");
            Assert.AreEqual(BasinDiameter, collider.bounds.size.x, Tolerance, "the basin collider's width");
            Assert.AreEqual(BasinDiameter, collider.bounds.size.z, Tolerance, "the basin collider's depth");
            Assert.IsTrue(
                Physics.Raycast(new Vector3(CenterX + 3f, 0.3f, CenterZ), Vector3.left, out var hit, 3f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                "a ray west toward the basin meets nothing");
            Assert.AreSame(collider, hit.collider, $"a ray west toward the basin meets {hit.collider.name}");
        }

        [UnityTest]
        public IEnumerator APathAtLeast1Point6MetersWideLeadsFromEachDoorToTheFountain()
        {
            yield return _player.Load(Scene, false);
            var fountain = Find($"{RootPath}/Fountain").GetComponent<BoxCollider>();
            foreach (var (name, path) in new[] { ("the garage door", GaragePath()), ("the pool door", PoolPath()) })
            {
                AssertClear(path, 0, PlayerRadius, CapsuleLow, name);

                // Past the door's gap in the border, the walk keeps 0.78 m clear on both sides.
                AssertClear(path, 1, WideRadius, WideLow, name);
                var end = path[path.Length - 1] + (Vector3.up * CapsuleLow);
                Assert.LessOrEqual(Vector3.Distance(fountain.ClosestPoint(end), end), ReachFountain, $"the walk from {name} ends away from the fountain");
            }
        }

        private static void AssertClear(Vector3[] path, int first, float radius, float low, string door)
        {
            for (var i = first; i < path.Length - 1; i++)
            {
                var from = path[i];
                var bottom = from + (Vector3.up * low);
                var top = from + (Vector3.up * CapsuleHigh);
                Assert.IsFalse(
                    Physics.CheckCapsule(bottom, top, radius, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                    $"the walk from {door} at {from} stands in a collider (radius {radius})");
                var step = path[i + 1] - from;
                var blocked = Physics.CapsuleCast(bottom, top, radius, step.normalized, out var hit, step.magnitude, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore);
                Assert.IsFalse(blocked, $"the walk from {door} between {from} and {path[i + 1]} (radius {radius}) meets {(blocked ? hit.collider.name : string.Empty)}");
            }
        }

        [UnityTest]
        public IEnumerator TheMazeHedgesAreClipped1Point2MetersHighWithColliders()
        {
            yield return _player.Load(Scene, false);
            var hedges = Find($"{RootPath}/Maze").GetComponentsInChildren<DecorAuthoring>();
            Assert.IsNotEmpty(hedges, "the garden has no maze");
            foreach (var hedge in hedges)
            {
                Assert.AreEqual(DecorKind.GARDEN_HEDGE, hedge.Kind, $"{hedge.name}'s kind");
                var collider = hedge.GetComponent<BoxCollider>();
                Assert.IsNotNull(collider, $"{hedge.name} has no collider");
                Assert.AreEqual(MazeHeight, collider.bounds.max.y, Tolerance, $"{hedge.name}'s height");
                AssertInsideGarden(collider.bounds, hedge.name);
            }
        }

        [UnityTest]
        public IEnumerator BenchesAndLargeTopiariesStandInTheGardenWithColliders()
        {
            yield return _player.Load(Scene, false);
            var root = Find(RootPath);
            var benches = root.GetComponentsInChildren<FurnitureAuthoring>().Where(f => f.Kind == FurnitureKind.GARDEN_BENCH).ToArray();
            Assert.That(benches.Length, Is.InRange(LeastBenches, MostBenches), "the garden's benches");
            foreach (var bench in benches)
            {
                var collider = bench.GetComponent<BoxCollider>();
                Assert.IsNotNull(collider, $"{bench.name} has no collider");
                Assert.AreEqual(EnvironmentLayer, bench.gameObject.layer, $"{bench.name}'s layer");
                AssertInsideGarden(collider.bounds, bench.name);
            }

            var topiaries = root.GetComponentsInChildren<DecorAuthoring>().Where(d => d.Kind == DecorKind.GARDEN_TOPIARY).ToArray();
            Assert.That(topiaries.Length, Is.InRange(LeastTopiaries, MostTopiaries), "the garden's topiaries");
            foreach (var topiary in topiaries)
            {
                Assert.AreEqual(Room, topiary.RoomId, $"{topiary.name}'s room");
                var collider = topiary.GetComponent<BoxCollider>();
                Assert.IsNotNull(collider, $"{topiary.name} has no collider");
                Assert.GreaterOrEqual(collider.bounds.size.y, LeastTopiaryHeight, $"{topiary.name} is not a large shrub");
                AssertInsideGarden(collider.bounds, topiary.name);
            }

            Assert.IsTrue(topiaries.Any(t => t.transform.Find("ConeTier1") != null), "no topiary is a cone");
            Assert.IsTrue(topiaries.Any(t => t.transform.Find("BallLower") != null), "no topiary is a ball");
        }

        [UnityTest]
        public IEnumerator EveryGardenRendererStaysInsideTheRectangle()
        {
            yield return _player.Load(Scene, false);
            foreach (var renderer in Find(RootPath).GetComponentsInChildren<Renderer>())
            {
                AssertInsideGarden(renderer.bounds, renderer.name);
            }
        }
    }
}
