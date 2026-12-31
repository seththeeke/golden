using System.Collections;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the baseboards and crown molding of rule 3.9.</summary>
    public sealed class HouseTrimTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const float EyeHeight = 1.5f;
        private const string GreatRoom = "house-great-room";
        private const string Entry = "house-entry";

        // Rule 3.9.2 and 3.9.3.
        private const float BaseboardHeight = 0.1334f;
        private const float BaseboardDepth = 0.019f;
        private const float CrownLeg = 0.1f;

        // Rule 3.2.
        private const float Ceiling = 6.096f;
        private const float GreatHalfX = 13.4112f;
        private const float GreatHalfZ = 9.144f;
        private const float EntryHalfX = 1.9812f;
        private const float EntryNorthZ = -9.144f;
        private const float EntrySouthZ = -12.4968f;

        // Rule 3.3.1.
        private const float FrontHalfWidth = 1.2192f;

        /// <summary>
        /// Every run of rule 3.9.4: along x (a wall at fixed z) or along z (a wall at fixed x), the wall face, the inward sign and the
        /// span the run covers. The spans leave gaps only at the opening between the rooms and at the front doorway.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, TrimKind Kind, string Room, bool AlongX, float Face, float Inward, float From, float To)[] Runs =
        {
            ("GreatRoomBaseboardWest", TrimKind.BASEBOARD, GreatRoom, false, -GreatHalfX, 1f, -GreatHalfZ, GreatHalfZ),
            ("GreatRoomCrownWest", TrimKind.CROWN, GreatRoom, false, -GreatHalfX, 1f, -GreatHalfZ, GreatHalfZ),
            ("GreatRoomBaseboardEast", TrimKind.BASEBOARD, GreatRoom, false, GreatHalfX, -1f, -GreatHalfZ, GreatHalfZ),
            ("GreatRoomCrownEast", TrimKind.CROWN, GreatRoom, false, GreatHalfX, -1f, -GreatHalfZ, GreatHalfZ),
            ("GreatRoomBaseboardNorth", TrimKind.BASEBOARD, GreatRoom, true, GreatHalfZ, -1f, -GreatHalfX, GreatHalfX),
            ("GreatRoomCrownNorth", TrimKind.CROWN, GreatRoom, true, GreatHalfZ, -1f, -GreatHalfX, GreatHalfX),
            ("GreatRoomBaseboardSouth1", TrimKind.BASEBOARD, GreatRoom, true, -GreatHalfZ, 1f, -GreatHalfX, -EntryHalfX),
            ("GreatRoomCrownSouth1", TrimKind.CROWN, GreatRoom, true, -GreatHalfZ, 1f, -GreatHalfX, -EntryHalfX),
            ("GreatRoomBaseboardSouth2", TrimKind.BASEBOARD, GreatRoom, true, -GreatHalfZ, 1f, EntryHalfX, GreatHalfX),
            ("GreatRoomCrownSouth2", TrimKind.CROWN, GreatRoom, true, -GreatHalfZ, 1f, EntryHalfX, GreatHalfX),
            ("EntryBaseboardWest", TrimKind.BASEBOARD, Entry, false, -EntryHalfX, 1f, EntrySouthZ, EntryNorthZ),
            ("EntryCrownWest", TrimKind.CROWN, Entry, false, -EntryHalfX, 1f, EntrySouthZ, EntryNorthZ),
            ("EntryBaseboardEast", TrimKind.BASEBOARD, Entry, false, EntryHalfX, -1f, EntrySouthZ, EntryNorthZ),
            ("EntryCrownEast", TrimKind.CROWN, Entry, false, EntryHalfX, -1f, EntrySouthZ, EntryNorthZ),
            ("EntryBaseboardFront1", TrimKind.BASEBOARD, Entry, true, EntrySouthZ, 1f, -EntryHalfX, -FrontHalfWidth),
            ("EntryBaseboardFront2", TrimKind.BASEBOARD, Entry, true, EntrySouthZ, 1f, FrontHalfWidth, EntryHalfX),
            ("EntryCrownFront", TrimKind.CROWN, Entry, true, EntrySouthZ, 1f, -EntryHalfX, EntryHalfX),
        };

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator EveryWallHasItsRunsOnTheRoomSideStoppingOnlyAtOpenings()
        {
            yield return _player.Load(Scene);
            var root = GameObject.Find("/Trim");
            Assert.IsNotNull(root, "the house has no Trim");
            Assert.AreEqual(Runs.Length, root.transform.childCount, "runs under Trim");

            foreach (var run in Runs)
            {
                var bounds = Run(run.Name).bounds;
                var (start, end) = run.AlongX ? (bounds.min.x, bounds.max.x) : (bounds.min.z, bounds.max.z);
                var (near, far) = run.AlongX ? (bounds.min.z, bounds.max.z) : (bounds.min.x, bounds.max.x);
                Assert.AreEqual(run.From, start, Tolerance, $"{run.Name} starts at {start}");
                Assert.AreEqual(run.To, end, Tolerance, $"{run.Name} ends at {end}");

                var depth = run.Kind == TrimKind.BASEBOARD ? BaseboardDepth : CrownLeg;
                var inner = run.Face + (run.Inward * depth);
                Assert.AreEqual(Mathf.Min(run.Face, inner), near, Tolerance, $"{run.Name} is not on its wall's room side: {bounds}");
                Assert.AreEqual(Mathf.Max(run.Face, inner), far, Tolerance, $"{run.Name} is not on its wall's room side: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator EveryRunHoldsItsKindAndRoomAndHasNoCollider()
        {
            yield return _player.Load(Scene);
            foreach (var run in Runs)
            {
                var renderer = Run(run.Name);
                var authoring = renderer.GetComponent<TrimAuthoring>();
                Assert.IsNotNull(authoring, $"{run.Name} has no TrimAuthoring");
                Assert.AreEqual(run.Kind, authoring.Kind, $"{run.Name} kind");
                Assert.AreEqual(run.Room, authoring.RoomId, $"{run.Name} room");
                Assert.AreEqual(0, renderer.GetComponentsInChildren<Collider>().Length, $"{run.Name} has a collider");
                Assert.AreNotEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{run.Name} casts no shadow");
            }
        }

        [UnityTest]
        public IEnumerator BaseboardsSitOnTheFloorAndCrownsTouchTheCeiling()
        {
            yield return _player.Load(Scene);
            foreach (var run in Runs)
            {
                var bounds = Run(run.Name).bounds;
                if (run.Kind == TrimKind.BASEBOARD)
                {
                    Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{run.Name} bottom");
                    Assert.AreEqual(BaseboardHeight, bounds.size.y, Tolerance, $"{run.Name} height");
                    Assert.AreEqual(BaseboardDepth, run.AlongX ? bounds.size.z : bounds.size.x, Tolerance, $"{run.Name} depth");
                }
                else
                {
                    Assert.AreEqual(Ceiling, bounds.max.y, Tolerance, $"{run.Name} top");
                    Assert.AreEqual(CrownLeg, bounds.size.y, Tolerance, $"{run.Name} drop");
                }
            }
        }

        [UnityTest]
        public IEnumerator WalkingAlongTheWestWallIsNotSlowedByTheBaseboard()
        {
            yield return _player.Load(Scene);
            var open = 0f;
            yield return WalkNorth(new Vector3(0f, 0f, -6f), d => open = d);
            var alongWall = 0f;
            yield return WalkNorth(new Vector3(-13f, 0f, -6f), d => alongWall = d);

            Assert.Greater(open, 10f, $"the open-floor walk covered only {open} m");
            Assert.AreEqual(open, alongWall, open * 0.02f, "walking along the west wall is slower than on open floor");
            Assert.AreEqual(-13f, _player.Motor.transform.position.x, 0.05f, "the player drifted off the wall");
        }

        /// <summary>Settles at <paramref name="start"/>, holds W facing north for 3 s and reports the distance travelled north.</summary>
        private IEnumerator WalkNorth(Vector3 start, System.Action<float> distance)
        {
            yield return _player.Settle(start);
            _player.Look.LookAt(new Vector3(start.x, EyeHeight, GreatHalfZ));
            yield return null;
            var from = _player.Motor.transform.position.z;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(3f, _ => { });
            Release(_keyboard.wKey);
            distance(_player.Motor.transform.position.z - from);
        }

        private static Renderer Run(string name)
        {
            var run = GameObject.Find($"Trim/{name}");
            Assert.IsNotNull(run, $"Trim/{name} is missing");
            var renderer = run.GetComponent<Renderer>();
            Assert.IsNotNull(renderer, $"{name} has no renderer");
            return renderer;
        }
    }
}
