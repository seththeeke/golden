using System.Collections;
using Golden.Core.Doors;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Presentation.Hair;
using Golden.Runtime.Hair;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md leg HOUSE-14: the Great Room's starting hair (rule 3.21), with hair on.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HouseHairTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string GreatRoom = "house-great-room";
        private const string KitchenPile = "house-gr-kitchen-door";
        private const string Drift = "house-gr-drift-northeast";

        /// <summary>The drift's full pile reaches at least this high (rule 3.21.2: to the upper windows).</summary>
        private const float DriftMinHeight = 3.0f;

        // The player's capsule: radius as the CharacterController, from just above the floor to head height.
        private const float CapsuleLow = 0.4f;
        private const float CapsuleHigh = 1.4f;

        /// <summary>Rule 3.21.2's piles: id and radius.</summary>
        private static readonly (string Id, float Radius)[] Piles =
        {
            (Drift, 4.9f),
            ("house-gr-pile-master", 2.3f),
            ("house-gr-pile-southeast", 1.7f),
            ("house-gr-pile-west-hall", 2.25f),
            ("house-gr-pile-dining-north", 3.55f),
            ("house-gr-pile-hearth", 2.4f),
            ("house-gr-pile-dining-west", 1.3f),
            ("house-gr-pile-seating", 1.4f),
            (KitchenPile, 0.7f),
            ("house-gr-pile-long-table-east", 1.5f),
            ("house-gr-pile-entry-east", 1.0f),
            ("house-gr-pile-seating-south", 1.4f),
            ("house-gr-pile-dining-south", 1.0f),
            ("house-gr-pile-hearth-east", 1.3f),
            ("house-gr-pile-couch-nook", 0.9f),
        };

        /// <summary>Rule 3.21.3's drapes.</summary>
        private static readonly string[] Drapes =
        {
            "house-gr-drape-couchsouth", "house-gr-drape-couchwest", "house-gr-drape-coucheast",
            "house-gr-drape-coffeetable", "house-gr-drape-longtable", "house-gr-drape-diningtable",
        };

        /// <summary>Rule 3.21.4's way from the spawn north into the Great Room, west along the south wall to the bin, then to the kitchen door pile's edge.</summary>
        private static readonly Vector3[] PathToBin =
        {
            new Vector3(0f, 0f, -11.7f),
            new Vector3(0f, 0f, -7.5f),
            new Vector3(-8.0f, 0f, -8.0f),
        };

        /// <summary>From beside the bin to 1.3 m east of the kitchen door pile's center, 0.25 m outside its blocker.</summary>
        private static readonly Vector3[] PathToKitchenPile =
        {
            new Vector3(-8.0f, 0f, -8.0f),
            new Vector3(-8.6f, 0f, -5.5f),
        };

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

        [UnityTest]
        public IEnumerator ThePilesAndDrapesLoadInTheGreatRoom()
        {
            yield return _player.Load(Scene);
            var zones = _player.Session.Definition.Level.Zones;
            Assert.AreEqual(Piles.Length + Drapes.Length, zones.Count, "zones");
            foreach (var (id, radius) in Piles)
            {
                Assert.IsTrue(zones.TryGet(new ZoneId(id), out var zone), $"no zone {id}");
                Assert.AreEqual(new RoomId(GreatRoom), zone.RoomId, id);
                Assert.AreEqual(HairZoneShape.PILE, zone.Shape, id);
                Assert.AreEqual(radius, zone.RadiusMeters, 1e-6, id);
                Assert.AreEqual(System.Math.Round(72.0 * System.Math.PI * radius * radius, System.MidpointRounding.AwayFromZero), zone.InitialHair, 1e-6, $"{id} hair");
            }

            foreach (var id in Drapes)
            {
                Assert.IsTrue(zones.TryGet(new ZoneId(id), out var zone), $"no zone {id}");
                Assert.AreEqual(new RoomId(GreatRoom), zone.RoomId, id);
                Assert.AreEqual(HairZoneShape.DRAPE, zone.Shape, id);
                var surface = Zone(id).Surface;
                Assert.IsNotNull(surface, $"{id} has no surface");
                var top = surface!.Top;
                Assert.AreEqual(System.Math.Round(180.0 * top.Size.x * top.Size.y, System.MidpointRounding.AwayFromZero), zone.InitialHair, 1e-6, $"{id} hair");
                Assert.GreaterOrEqual(zone.RadiusMeters, (top.Size.magnitude / 2f) - 1e-4, $"{id} radius does not cover its top");
            }
        }

        [UnityTest]
        public IEnumerator TheDriftsFullPileStandsAtLeastThreeMetersTall()
        {
            yield return _player.Load(Scene);
            yield return null;
            var visual = Zone(Drift).GetComponent<HairPileVisual>();
            Assert.IsNotNull(visual, "the drift has no HairPileVisual");
            Assert.AreEqual("HairDrift", visual.ShownModel, "a full drift shows the drift model");
            var top = visual.TopMeters;
            Assert.GreaterOrEqual(top, DriftMinHeight, "the drift's top");
        }

        [UnityTest]
        public IEnumerator TheGreatRoomsDrapesGrowStrandsAndHideTheirCards()
        {
            yield return _player.Load(Scene);
            yield return null;
            yield return null;
            var field = Object.FindAnyObjectByType<HairField>();
            if (!field.SimulatesStrands)
            {
                Assert.Ignore("this GPU runs no compute shaders");
            }

            var drapes = Object.FindObjectsByType<HairDrapeVisual>(FindObjectsInactive.Exclude);
            Assert.IsNotEmpty(drapes, "the house has no drapes");
            Assert.IsTrue(System.Array.Exists(drapes, d => field.HoldsStrands(d)), "no Great Room drape holds strands");
            foreach (var drape in drapes)
            {
                var cards = drape.GetComponentInChildren<MeshRenderer>();
                Assert.IsTrue(cards == null || cards.forceRenderingOff, $"{drape.name} still draws its cards");
            }
        }

        [UnityTest]
        public IEnumerator TheKitchenDoorIsBlockedByHairUntilItsPileIsCleared()
        {
            yield return _player.Load(Scene);
            var door = new DoorId("house-door-kitchen");
            var doors = _player.Session.Doors;
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, doors.Check(door));
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, doors.Open(door));
            Assert.IsFalse(doors.IsOpen(door), "a blocked door opened");

            _player.Session.Hair.DevClear(new ZoneId(KitchenPile));
            Assert.AreEqual(DoorRefusal.NONE, doors.Check(door));
            Assert.AreEqual(DoorRefusal.NONE, doors.Open(door));
            Assert.IsTrue(doors.IsOpen(door), "the cleared door did not open");
        }

        [UnityTest]
        public IEnumerator TheWayFromTheSpawnToTheBinAndTheKitchenPileMeetsNoBlocker()
        {
            yield return _player.Load(Scene);
            yield return null;
            AssertClear(PathToBin, "the bin");
            AssertClear(PathToKitchenPile, "the kitchen door's pile");

            // The casts can hit blockers: one step past the end meets the kitchen door pile's.
            var end = PathToKitchenPile[PathToKitchenPile.Length - 1];
            var blocker = Zone(KitchenPile).BlockerCollider;
            Assert.IsNotNull(blocker, "the kitchen door pile has no blocker");
            Assert.IsTrue(blocker!.enabled, "the kitchen door pile's blocker is off");
            Assert.IsTrue(Cast(end, Vector3.left, 1f, out var hit), "the cast west from the path's end meets no blocker");
            Assert.AreSame(blocker, hit.collider, $"the cast west met {hit.collider.name}");
        }

        private static void AssertClear(Vector3[] path, string goal)
        {
            for (var i = 0; i < path.Length - 1; i++)
            {
                var from = path[i];
                var step = path[i + 1] - from;
                Assert.IsFalse(Physics.CheckCapsule(from + (Vector3.up * CapsuleLow), from + (Vector3.up * CapsuleHigh), HairZoneRegistry.PlayerRadius, 1 << HairZoneAuthoring.HairBlockerLayer, QueryTriggerInteraction.Ignore), $"the way to {goal} starts inside a blocker at {from}");
                var blocked = Cast(from, step.normalized, step.magnitude, out var hit);
                Assert.IsFalse(blocked, $"the way to {goal} from {from} to {path[i + 1]} meets {(blocked ? hit.collider.transform.parent.name : string.Empty)}");
            }
        }

        private static bool Cast(Vector3 from, Vector3 direction, float distance, out RaycastHit hit) =>
            Physics.CapsuleCast(from + (Vector3.up * CapsuleLow), from + (Vector3.up * CapsuleHigh), HairZoneRegistry.PlayerRadius, direction, out hit, distance, 1 << HairZoneAuthoring.HairBlockerLayer, QueryTriggerInteraction.Ignore);

        private static HairZoneAuthoring Zone(string id)
        {
            var zone = GameObject.Find("/HairZones/" + id);
            Assert.IsNotNull(zone, $"no zone object {id}");
            var authoring = zone.GetComponent<HairZoneAuthoring>();
            Assert.IsNotNull(authoring, $"{id} has no HairZoneAuthoring");
            return authoring;
        }
    }
}
