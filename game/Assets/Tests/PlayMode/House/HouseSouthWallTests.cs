using System.Collections;
using System.Linq;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the south wall's three windows of rule 3.16.</summary>
    public sealed class HouseSouthWallTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;
        private const string GreatRoomPath = "/House/GreatRoom";

        // Rule 3.16.1: the south wall's room face, and its outer face 0.2 m beyond.
        private const float SouthFace = -9.144f;
        private const float OuterFace = -9.344f;

        /// <summary>The windows' plane, the south wall's center (rule 3.4.4).</summary>
        private const float WindowZ = -9.244f;

        /// <summary>Where a ray south from the room counts as outside: past the wall's outer face.</summary>
        private const float OutsideZ = -9.4f;

        /// <summary>Where each ray south from the room starts, clear of the furniture, the stations and the dog.</summary>
        private const float RayStartZ = -8.5f;

        // Rules 3.16.2 and 3.16.3.
        private const float HighSill = 3.048f;
        private const float HighHead = 5.7912f;
        private const float LowSill = 0.6096f;
        private const float LowHead = 2.4384f;
        private const float WindowOuter = 10.3632f;
        private const float WindowInner = 3.2004f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rules 3.16.2 and 3.16.3: each window's name and bounds along x and y.</summary>
        private static (string Name, float X0, float X1, float Sill, float Head)[] Windows() => new[]
        {
            ("SouthWindowWest", -WindowOuter, -WindowInner, HighSill, HighHead),
            ("SouthWindowEast", WindowInner, WindowOuter, HighSill, HighHead),
            ("SouthLowWindowEast", WindowInner, WindowOuter, LowSill, LowHead),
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

        [UnityTest]
        public IEnumerator EachWindowStandsAtItsBoundsWithGlassAndFrameWithoutColliders()
        {
            yield return _player.Load(Scene);
            foreach (var (name, x0, x1, sill, head) in Windows())
            {
                var window = GameObject.Find($"{GreatRoomPath}/{name}");
                Assert.IsNotNull(window, $"no {name}");
                var glass = window.transform.Find("Glass");
                Assert.IsNotNull(glass, $"{name} has no Glass");
                var bounds = glass.GetComponent<Renderer>().bounds;
                Assert.AreEqual(x0, bounds.min.x, Tolerance, $"{name}'s west edge: {bounds}");
                Assert.AreEqual(x1, bounds.max.x, Tolerance, $"{name}'s east edge: {bounds}");
                Assert.AreEqual(sill, bounds.min.y, Tolerance, $"{name}'s sill: {bounds}");
                Assert.AreEqual(head, bounds.max.y, Tolerance, $"{name}'s head: {bounds}");
                Assert.AreEqual(WindowZ, bounds.center.z, Tolerance, $"{name}'s plane: {bounds}");
                foreach (var bar in new[] { "Sill", "Head", "JambWest", "JambEast", "Mullion1", "Mullion2", "Mullion3" })
                {
                    Assert.IsNotNull(window.transform.Find(bar), $"{name} has no {bar}");
                }

                var colliders = window.GetComponentsInChildren<Collider>();
                Assert.AreEqual(0, colliders.Length, $"{name} holds colliders: {string.Join(", ", colliders.Select(c => c.name))}");
            }
        }

        [UnityTest]
        public IEnumerator ARaySouthThroughEachWindowsCenterReachesTheOutside()
        {
            yield return _player.Load(Scene);
            foreach (var (name, x0, x1, sill, head) in Windows())
            {
                var origin = new Vector3((x0 + x1) / 2f, (sill + head) / 2f, RayStartZ);
                var hits = Physics.RaycastAll(origin, Vector3.back, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null);
                foreach (var hit in hits)
                {
                    Assert.Less(hit.point.z, OutsideZ, $"the ray south through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheGroundOutsideTheSouthWallHasNoCollider()
        {
            yield return _player.Load(Scene);
            var origin = new Vector3((WindowInner + WindowOuter) / 2f, 1f, OuterFace - 3f);
            var hits = Physics.RaycastAll(origin, Vector3.down, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Assert.AreEqual(0, hits.Length, $"the ray down outside hit {string.Join(", ", hits.Select(h => h.collider.name))}");
        }

        [UnityTest]
        public IEnumerator TheWestHalfHasNoLowWindow()
        {
            yield return _player.Load(Scene);
            Assert.IsNull(GameObject.Find($"{GreatRoomPath}/SouthLowWindowWest"), "the west half has a low window");

            // x -5 lies under the west high window, clear of the stations in the south-west corner.
            var origin = new Vector3(-5f, (LowSill + LowHead) / 2f, RayStartZ);
            var hit = Physics.RaycastAll(origin, Vector3.back, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponent<CharacterController>() == null)
                .OrderBy(h => h.distance)
                .FirstOrDefault();
            Assert.IsNotNull(hit.collider, "the ray south below the west high window hits nothing");
            Assert.AreEqual(SouthFace, hit.point.z, Tolerance, $"the ray south below the west high window hit {hit.collider.name} at {hit.point}");
        }
    }
}
