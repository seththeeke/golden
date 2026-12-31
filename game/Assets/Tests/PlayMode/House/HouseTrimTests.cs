using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the baseboards and crown molding of rules 3.9, 3.11.3 and 3.22 in every room.</summary>
    public sealed class HouseTrimTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const float EyeHeight = 1.5f;
        private const string GreatRoom = "house-great-room";
        private const string Entry = "house-entry";
        private const string Kitchen = "house-kitchen";
        private const string Bedroom = "house-master-bedroom";
        private const string Bath = "house-master-bath";
        private const string Closet = "house-master-closet";

        // Rule 3.9.2 and 3.9.3.
        private const float BaseboardHeight = 0.1334f;
        private const float BaseboardDepth = 0.019f;
        private const float CrownLeg = 0.1f;

        // Rule 3.2.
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

        // Rule 3.3.1.
        private const float FrontHalfWidth = 1.2192f;

        // Rule 3.4.5: the fireplace base's and the chimney's half widths.
        private const float FireplaceBaseHalfWidth = 2.3774f;
        private const float ChimneyHalfWidth = 1.1887f;

        // Rule 3.11: each door's casing reaches 0.4572 + 0.08 m from its center along the wall.
        private const float CasingHalfWidth = 0.5372f;
        private const float KitchenZ = -5.5f;
        private const float WestHallZ = 2.57f;
        private const float MasterBedroomZ = -3.91f;
        private const float EastHallZ = 3.05f;

        // Rules 3.18.3 and 3.19.7: the garage, bath and closet doors.
        private const float GarageZ = -6.0f;
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;

        /// <summary>
        /// Every run of rules 3.9.4, 3.11.3 and 3.22 in all six rooms: along x (a wall at fixed z) or along z (a wall at fixed x), the wall face, the inward sign
        /// and the span the run covers. Baseboards leave gaps at the openings, at each door's casing and at the fireplace base; crowns
        /// leave gaps at the opening between the rooms and at the chimney, and run over the doors.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, TrimKind Kind, string Room, bool AlongX, float Face, float Inward, float From, float To)[] Runs =
        {
            ("GreatRoomBaseboardWest1", TrimKind.BASEBOARD, GreatRoom, false, -GreatHalfX, 1f, GreatSouthZ, KitchenZ - CasingHalfWidth),
            ("GreatRoomBaseboardWest2", TrimKind.BASEBOARD, GreatRoom, false, -GreatHalfX, 1f, KitchenZ + CasingHalfWidth, WestHallZ - CasingHalfWidth),
            ("GreatRoomBaseboardWest3", TrimKind.BASEBOARD, GreatRoom, false, -GreatHalfX, 1f, WestHallZ + CasingHalfWidth, GreatNorthZ),
            ("GreatRoomCrownWest", TrimKind.CROWN, GreatRoom, false, -GreatHalfX, 1f, GreatSouthZ, GreatNorthZ),
            ("GreatRoomBaseboardEast1", TrimKind.BASEBOARD, GreatRoom, false, GreatHalfX, -1f, GreatSouthZ, MasterBedroomZ - CasingHalfWidth),
            ("GreatRoomBaseboardEast2", TrimKind.BASEBOARD, GreatRoom, false, GreatHalfX, -1f, MasterBedroomZ + CasingHalfWidth, EastHallZ - CasingHalfWidth),
            ("GreatRoomBaseboardEast3", TrimKind.BASEBOARD, GreatRoom, false, GreatHalfX, -1f, EastHallZ + CasingHalfWidth, GreatNorthZ),
            ("GreatRoomCrownEast", TrimKind.CROWN, GreatRoom, false, GreatHalfX, -1f, GreatSouthZ, GreatNorthZ),
            ("GreatRoomBaseboardNorth1", TrimKind.BASEBOARD, GreatRoom, true, GreatNorthZ, -1f, -GreatHalfX, -FireplaceBaseHalfWidth),
            ("GreatRoomBaseboardNorth2", TrimKind.BASEBOARD, GreatRoom, true, GreatNorthZ, -1f, FireplaceBaseHalfWidth, GreatHalfX),
            ("GreatRoomCrownNorth1", TrimKind.CROWN, GreatRoom, true, GreatNorthZ, -1f, -GreatHalfX, -ChimneyHalfWidth),
            ("GreatRoomCrownNorth2", TrimKind.CROWN, GreatRoom, true, GreatNorthZ, -1f, ChimneyHalfWidth, GreatHalfX),
            ("GreatRoomBaseboardSouth1", TrimKind.BASEBOARD, GreatRoom, true, GreatSouthZ, 1f, -GreatHalfX, -EntryHalfX),
            ("GreatRoomCrownSouth1", TrimKind.CROWN, GreatRoom, true, GreatSouthZ, 1f, -GreatHalfX, -EntryHalfX),
            ("GreatRoomBaseboardSouth2", TrimKind.BASEBOARD, GreatRoom, true, GreatSouthZ, 1f, EntryHalfX, GreatHalfX),
            ("GreatRoomCrownSouth2", TrimKind.CROWN, GreatRoom, true, GreatSouthZ, 1f, EntryHalfX, GreatHalfX),
            ("EntryBaseboardWest", TrimKind.BASEBOARD, Entry, false, -EntryHalfX, 1f, EntrySouthZ, EntryNorthZ),
            ("EntryCrownWest", TrimKind.CROWN, Entry, false, -EntryHalfX, 1f, EntrySouthZ, EntryNorthZ),
            ("EntryBaseboardEast", TrimKind.BASEBOARD, Entry, false, EntryHalfX, -1f, EntrySouthZ, EntryNorthZ),
            ("EntryCrownEast", TrimKind.CROWN, Entry, false, EntryHalfX, -1f, EntrySouthZ, EntryNorthZ),
            ("EntryBaseboardFront1", TrimKind.BASEBOARD, Entry, true, EntrySouthZ, 1f, -EntryHalfX, -FrontHalfWidth),
            ("EntryBaseboardFront2", TrimKind.BASEBOARD, Entry, true, EntrySouthZ, 1f, FrontHalfWidth, EntryHalfX),
            ("EntryCrownFront", TrimKind.CROWN, Entry, true, EntrySouthZ, 1f, -EntryHalfX, EntryHalfX),
            ("KitchenBaseboardNorth", TrimKind.BASEBOARD, Kitchen, true, KitchenNorthZ, -1f, KitchenWestX, KitchenEastX),
            ("KitchenCrownNorth", TrimKind.CROWN, Kitchen, true, KitchenNorthZ, -1f, KitchenWestX, KitchenEastX),
            ("KitchenBaseboardSouth", TrimKind.BASEBOARD, Kitchen, true, KitchenSouthZ, 1f, KitchenWestX, KitchenEastX),
            ("KitchenCrownSouth", TrimKind.CROWN, Kitchen, true, KitchenSouthZ, 1f, KitchenWestX, KitchenEastX),
            ("KitchenBaseboardWest1", TrimKind.BASEBOARD, Kitchen, false, KitchenWestX, 1f, KitchenSouthZ, GarageZ - CasingHalfWidth),
            ("KitchenBaseboardWest2", TrimKind.BASEBOARD, Kitchen, false, KitchenWestX, 1f, GarageZ + CasingHalfWidth, KitchenNorthZ),
            ("KitchenCrownWest", TrimKind.CROWN, Kitchen, false, KitchenWestX, 1f, KitchenSouthZ, KitchenNorthZ),
            ("KitchenBaseboardEast1", TrimKind.BASEBOARD, Kitchen, false, KitchenEastX, -1f, KitchenSouthZ, KitchenZ - CasingHalfWidth),
            ("KitchenBaseboardEast2", TrimKind.BASEBOARD, Kitchen, false, KitchenEastX, -1f, KitchenZ + CasingHalfWidth, KitchenNorthZ),
            ("KitchenCrownEast", TrimKind.CROWN, Kitchen, false, KitchenEastX, -1f, KitchenSouthZ, KitchenNorthZ),
            ("MasterBedroomBaseboardNorth", TrimKind.BASEBOARD, Bedroom, true, BedroomNorthZ, -1f, BedroomWestX, BedroomEastX),
            ("MasterBedroomCrownNorth", TrimKind.CROWN, Bedroom, true, BedroomNorthZ, -1f, BedroomWestX, BedroomEastX),
            ("MasterBedroomBaseboardSouth", TrimKind.BASEBOARD, Bedroom, true, BedroomSouthZ, 1f, BedroomWestX, BedroomEastX),
            ("MasterBedroomCrownSouth", TrimKind.CROWN, Bedroom, true, BedroomSouthZ, 1f, BedroomWestX, BedroomEastX),
            ("MasterBedroomBaseboardWest1", TrimKind.BASEBOARD, Bedroom, false, BedroomWestX, 1f, BedroomSouthZ, MasterBedroomZ - CasingHalfWidth),
            ("MasterBedroomBaseboardWest2", TrimKind.BASEBOARD, Bedroom, false, BedroomWestX, 1f, MasterBedroomZ + CasingHalfWidth, BedroomNorthZ),
            ("MasterBedroomCrownWest", TrimKind.CROWN, Bedroom, false, BedroomWestX, 1f, BedroomSouthZ, BedroomNorthZ),
            ("MasterBedroomBaseboardEast1", TrimKind.BASEBOARD, Bedroom, false, BedroomEastX, -1f, BedroomSouthZ, ClosetDoorZ - CasingHalfWidth),
            ("MasterBedroomBaseboardEast2", TrimKind.BASEBOARD, Bedroom, false, BedroomEastX, -1f, ClosetDoorZ + CasingHalfWidth, BathDoorZ - CasingHalfWidth),
            ("MasterBedroomBaseboardEast3", TrimKind.BASEBOARD, Bedroom, false, BedroomEastX, -1f, BathDoorZ + CasingHalfWidth, BedroomNorthZ),
            ("MasterBedroomCrownEast", TrimKind.CROWN, Bedroom, false, BedroomEastX, -1f, BedroomSouthZ, BedroomNorthZ),
            ("MasterBathBaseboardNorth", TrimKind.BASEBOARD, Bath, true, BathNorthZ, -1f, SuiteWestX, SuiteEastX),
            ("MasterBathCrownNorth", TrimKind.CROWN, Bath, true, BathNorthZ, -1f, SuiteWestX, SuiteEastX),
            ("MasterBathBaseboardSouth", TrimKind.BASEBOARD, Bath, true, BathSouthZ, 1f, SuiteWestX, SuiteEastX),
            ("MasterBathCrownSouth", TrimKind.CROWN, Bath, true, BathSouthZ, 1f, SuiteWestX, SuiteEastX),
            ("MasterBathBaseboardEast", TrimKind.BASEBOARD, Bath, false, SuiteEastX, -1f, BathSouthZ, BathNorthZ),
            ("MasterBathCrownEast", TrimKind.CROWN, Bath, false, SuiteEastX, -1f, BathSouthZ, BathNorthZ),
            ("MasterBathBaseboardWest1", TrimKind.BASEBOARD, Bath, false, SuiteWestX, 1f, BathSouthZ, BathDoorZ - CasingHalfWidth),
            ("MasterBathBaseboardWest2", TrimKind.BASEBOARD, Bath, false, SuiteWestX, 1f, BathDoorZ + CasingHalfWidth, BathNorthZ),
            ("MasterBathCrownWest", TrimKind.CROWN, Bath, false, SuiteWestX, 1f, BathSouthZ, BathNorthZ),
            ("MasterClosetBaseboardNorth", TrimKind.BASEBOARD, Closet, true, ClosetNorthZ, -1f, SuiteWestX, SuiteEastX),
            ("MasterClosetCrownNorth", TrimKind.CROWN, Closet, true, ClosetNorthZ, -1f, SuiteWestX, SuiteEastX),
            ("MasterClosetBaseboardSouth", TrimKind.BASEBOARD, Closet, true, ClosetSouthZ, 1f, SuiteWestX, SuiteEastX),
            ("MasterClosetCrownSouth", TrimKind.CROWN, Closet, true, ClosetSouthZ, 1f, SuiteWestX, SuiteEastX),
            ("MasterClosetBaseboardEast", TrimKind.BASEBOARD, Closet, false, SuiteEastX, -1f, ClosetSouthZ, ClosetNorthZ),
            ("MasterClosetCrownEast", TrimKind.CROWN, Closet, false, SuiteEastX, -1f, ClosetSouthZ, ClosetNorthZ),
            ("MasterClosetBaseboardWest1", TrimKind.BASEBOARD, Closet, false, SuiteWestX, 1f, ClosetSouthZ, ClosetDoorZ - CasingHalfWidth),
            ("MasterClosetBaseboardWest2", TrimKind.BASEBOARD, Closet, false, SuiteWestX, 1f, ClosetDoorZ + CasingHalfWidth, ClosetNorthZ),
            ("MasterClosetCrownWest", TrimKind.CROWN, Closet, false, SuiteWestX, 1f, ClosetSouthZ, ClosetNorthZ),
        };

        // The walking comparison's lanes: open floor, and 0.368 m from the west wall's face (the player's radius is 0.35 m). They start
        // at z -7, north of the pantry in the south-west corner (rule 3.12).
        private const float OpenLaneX = 7.5f;
        private const float WallLaneX = -10.3f;
        private const float LaneStartZ = -7f;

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
            yield return _player.Load(Scene, false);
            var root = GameObject.Find("/Trim");
            Assert.IsNotNull(root, "the house has no Trim");
            var original = new[] { GreatRoom, Entry, Kitchen, Bedroom, Bath, Closet };
            Assert.AreEqual(Runs.Length, root.GetComponentsInChildren<TrimAuthoring>(true).Count(t => original.Contains(t.RoomId)), "runs under Trim for rules 3.9 and 3.22's first six rooms");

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
            yield return _player.Load(Scene, false);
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
            yield return _player.Load(Scene, false);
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
                    Assert.AreEqual(CeilingOf(run.Room), bounds.max.y, Tolerance, $"{run.Name} top");
                    Assert.AreEqual(CrownLeg, bounds.size.y, Tolerance, $"{run.Name} drop");
                }
            }
        }

        [UnityTest]
        public IEnumerator WalkingAlongTheWestWallIsNotSlowedByTheBaseboard()
        {
            // Both lanes are clear of furniture: x 7.5 is open floor, and the dining chairs stop at x -8.13, west of which only the
            // baseboard lies along the wall north of the pantry.
            yield return _player.Load(Scene, false);
            var open = 0f;
            yield return WalkNorth(new Vector3(OpenLaneX, 0f, LaneStartZ), d => open = d);
            var alongWall = 0f;
            yield return WalkNorth(new Vector3(WallLaneX, 0f, LaneStartZ), d => alongWall = d);

            Assert.Greater(open, 9f, $"the open-floor walk covered only {open} m");
            Assert.AreEqual(open, alongWall, open * 0.02f, "walking along the west wall is slower than on open floor");
            Assert.AreEqual(WallLaneX, _player.Motor.transform.position.x, 0.05f, "the player drifted off the wall");
        }

        /// <summary>Settles at <paramref name="start"/>, holds W facing north for 3 s and reports the distance travelled north.</summary>
        private IEnumerator WalkNorth(Vector3 start, System.Action<float> distance)
        {
            yield return _player.Settle(start);
            _player.Look.LookAt(new Vector3(start.x, EyeHeight, GreatNorthZ));
            yield return null;
            var from = _player.Motor.transform.position.z;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2.5f, _ => { });
            Release(_keyboard.wKey);
            distance(_player.Motor.transform.position.z - from);
        }

        /// <summary>Rules 3.2 and 3.22.1: the Great Room and the entry are 20 ft high, every other room 12 ft.</summary>
        private static float CeilingOf(string room) => room == GreatRoom || room == Entry ? Ceiling : LowCeiling;

        private static Renderer Run(string name)
        {
            var run = GameObject.Find($"/Trim/{name}");
            Assert.IsNotNull(run, $"Trim/{name} is missing");
            var renderer = run.GetComponent<Renderer>();
            Assert.IsNotNull(renderer, $"{name} has no renderer");
            return renderer;
        }
    }
}
