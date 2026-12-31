using System.Collections;
using Golden.Presentation.House;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md rule 3.26.2 and leg HOUSE-18: the pool's water surface moves, ripples where disturbed and allocates nothing per frame.</summary>
    public sealed class PoolWaterTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string WaterPath = "/House/Pool/PoolWater";

        /// <summary>How far a vertex must stand from rest to count as moved, in meters.</summary>
        private const float Moved = 0.0005f;

        private const float DisturbStrength = 0.08f;
        private const float RippleRadius = 0.25f;
        private const float LeastRipple = 0.03f;
        private const int AllocationFrames = 30;

        private PlayerTestSupport _player = new PlayerTestSupport();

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

        private static PoolWater Water()
        {
            var found = GameObject.Find(WaterPath);
            Assert.IsNotNull(found, $"the house has no {WaterPath}");
            var water = found.GetComponent<PoolWater>();
            Assert.IsNotNull(water, "the pool's water has no PoolWater");
            return water;
        }

        /// <summary>The largest height from rest among the surface's vertices within <paramref name="radius"/> of <paramref name="point"/> across the surface.</summary>
        private static float LargestNear(PoolWater water, Vector3 point, float radius)
        {
            var largest = 0f;
            foreach (var vertex in water.Surface!.vertices)
            {
                var world = water.transform.TransformPoint(new Vector3(vertex.x, 0f, vertex.z));
                if (new Vector2(world.x - point.x, world.z - point.z).magnitude <= radius)
                {
                    largest = Mathf.Max(largest, Mathf.Abs(vertex.y));
                }
            }

            return largest;
        }

        [UnityTest]
        public IEnumerator TheSurfaceIsAGridOfAtMost96By64PointsThatMovesWithinASecond()
        {
            yield return _player.Load(Scene, false);
            var water = Water();
            var surface = water.Surface ?? throw new AssertionException("the water built no mesh");
            Assert.AreSame(surface, water.GetComponent<MeshFilter>().sharedMesh, "the water's MeshFilter does not show its surface");
            Assert.LessOrEqual(water.Columns, PoolWater.MaxColumns, "the grid's columns");
            Assert.LessOrEqual(water.Rows, PoolWater.MaxRows, "the grid's rows");
            Assert.AreEqual(water.Columns * water.Rows, surface.vertexCount, "the surface's vertices");

            yield return PlayerTestSupport.Hold(1f, _ => { });

            var largest = 0f;
            foreach (var vertex in surface.vertices)
            {
                largest = Mathf.Max(largest, Mathf.Abs(vertex.y));
            }

            Assert.Greater(largest, Moved, "the water is still flat after a second");
            var tilted = false;
            foreach (var normal in surface.normals)
            {
                tilted |= Vector3.Angle(normal, Vector3.up) > 0.01f;
            }

            Assert.IsTrue(tilted, "the surface's normals all point straight up");
        }

        [UnityTest]
        public IEnumerator DisturbRaisesARippleNearThePoint()
        {
            yield return _player.Load(Scene, false);
            var water = Water();
            yield return PlayerTestSupport.Hold(0.25f, _ => { });

            var point = water.transform.TransformPoint(new Vector3(1.0f, 0f, 0.5f));
            var before = LargestNear(water, point, RippleRadius);
            water.Disturb(point, DisturbStrength);
            yield return null;
            yield return null;

            var after = LargestNear(water, point, RippleRadius);
            Assert.Greater(after, LeastRipple, $"no ripple at {point}");
            Assert.Greater(after, before + (LeastRipple / 2f), $"the ripple at {point} is no larger than the water's motion before it");
            Assert.Greater(Mathf.Abs(water.SampleHeight(point)), LeastRipple, $"the water at {point} did not move");
        }

        [UnityTest]
        public IEnumerator SteppingTheSurfaceAllocatesNothing()
        {
            yield return _player.Load(Scene, false);
            var water = Water();
            yield return null;

            // Each frame's update is one Simulate call; the other scripts of the scene allocate on this thread too, so it is called directly.
            water.Simulate(PlayerTestSupport.FrameSeconds);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < AllocationFrames; i++)
            {
                water.Simulate(PlayerTestSupport.FrameSeconds);
            }

            var after = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(before, after, $"{AllocationFrames} steps of the water allocated {after - before} bytes");
        }
    }
}
