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
    /// <summary>docs/specs/23-house-graybox.md legs HOUSE-14 and HOUSE-20: the Great Room's starting hair (rule 3.21), with hair on.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HouseHairTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string GreatRoom = "house-great-room";
        private const string KitchenPile = "house-gr-kitchen-door";
        private const string WestHall = "house-gr-pile-west-hall";
        private const string HeapPrefix = "house-gr-heap-";

        /// <summary>The Great Room's interior (rule 3.2).</summary>
        private const float MinX = -10.668f;
        private const float MaxX = 10.668f;
        private const float MinZ = -9.144f;
        private const float MaxZ = 5.4864f;

        /// <summary>The west hall door's largest heap reaches at least this high (rule 3.21.2: extra-large heaps at the west hall door).</summary>
        private const float WestHallMinHeight = 4.5f;

        // The player's capsule: radius as the CharacterController, from just above the floor to head height.
        private const float CapsuleLow = 0.4f;
        private const float CapsuleHigh = 1.4f;

        /// <summary>Rule 3.21.2's gate heaps: id, center, radius and depth.</summary>
        private static readonly (string Id, float X, float Z, float Radius, double Depth)[] Gates =
        {
            (KitchenPile, -9.9f, -5.5f, 0.8f, 1.0),
            (WestHall, -8.9f, 2.6f, 3.0f, 1.7),
            ("house-gr-pile-west-hall-north", -6.6f, 4.2f, 2.3f, 1.5),
            ("house-gr-pile-west-hall-south", -9.2f, -0.1f, 2.0f, 1.4),
            ("house-gr-ocean-master", 9.2f, -3.9f, 2.4f, 1.6),
            ("house-gr-ocean-east-hall", 9.2f, 3.05f, 2.4f, 1.6),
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
        public IEnumerator TheGatesHeapsAndDrapesLoadInTheGreatRoom()
        {
            yield return _player.Load(Scene);
            var zones = _player.Session.Definition.Level.Zones;
            foreach (var (id, x, z, radius, depth) in Gates)
            {
                Assert.IsTrue(zones.TryGet(new ZoneId(id), out var zone), $"no zone {id}");
                Assert.AreEqual(new RoomId(GreatRoom), zone.RoomId, id);
                Assert.AreEqual(HairZoneShape.PILE, zone.Shape, id);
                Assert.AreEqual(radius, zone.RadiusMeters, 1e-6, id);
                Assert.AreEqual(x, zone.Center.X, 1e-4, id);
                Assert.AreEqual(z, zone.Center.Z, 1e-4, id);
                Assert.AreEqual(System.Math.Round(72.0 * System.Math.PI * radius * radius * depth, System.MidpointRounding.AwayFromZero), zone.InitialHair, 1.0, $"{id} hair");
            }

            var heaps = 0;
            var inRoom = 0;
            foreach (var zone in zones.Items)
            {
                if (zone.RoomId != new RoomId(GreatRoom))
                {
                    Assert.IsFalse(zone.Id.Value.StartsWith("house-gr-", System.StringComparison.Ordinal), $"{zone.Id.Value} lies outside the Great Room");
                    continue;
                }

                inRoom++;
                if (zone.Shape == HairZoneShape.PILE && zone.Id.Value.StartsWith(HeapPrefix, System.StringComparison.Ordinal))
                {
                    heaps++;
                    Assert.GreaterOrEqual(zone.RadiusMeters, HairLayout.MinRadius - 1e-6, zone.Id.Value);
                }
            }

            Assert.Greater(heaps, 20, "generated heaps");
            Assert.AreEqual(Gates.Length + heaps + Drapes.Length, inRoom, "the Great Room's zones");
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
        public IEnumerator TheEastIsAnOceanTheRoomIsHalfFullAndItThinsTowardTheKitchenDoor()
        {
            yield return _player.Load(Scene);
            var piles = new System.Collections.Generic.List<HairZoneDefinition>();
            foreach (var zone in _player.Session.Definition.Level.Zones.Items)
            {
                if (zone.Shape == HairZoneShape.PILE)
                {
                    piles.Add(zone);
                }
            }

            var east = Coverage(piles, (x, z) => x > 4f);
            var westAndMiddle = Coverage(piles, (x, z) => x <= 4f);
            var kitchen = Coverage(piles, (x, z) => Vector2.Distance(new Vector2(x, z), new Vector2(MinX, -5.5f)) < 4f);
            Assert.GreaterOrEqual(east, 0.85f, "the east ocean's cover");
            Assert.That(westAndMiddle, Is.InRange(0.35f, 0.65f), "the rest of the room's cover");
            Assert.Less(kitchen, 0.3f, "the cover within 4 m of the kitchen door");
        }

        [UnityTest]
        public IEnumerator TheOceanHoldsTheMasterAndEastHallDoorsAndTheWestHallHeapTowers()
        {
            yield return _player.Load(Scene);
            yield return null;
            foreach (var id in new[] { "house-door-master", "house-door-east-hall", "house-door-west-hall" })
            {
                Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, _player.Session.Doors.Check(new DoorId(id)), id);
            }

            var visual = Zone(WestHall).GetComponent<HairPileVisual>();
            Assert.IsNotNull(visual, "the west hall heap has no HairPileVisual");
            Assert.GreaterOrEqual(visual.TopMeters, WestHallMinHeight, "the west hall heap's top");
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

        /// <summary>The share of the floor cells where <paramref name="inside"/> holds that lie under a pile, on a 0.1 m grid.</summary>
        private static float Coverage(System.Collections.Generic.List<HairZoneDefinition> piles, System.Func<float, float, bool> inside)
        {
            var cells = 0;
            var covered = 0;
            for (var x = MinX + 0.05f; x < MaxX; x += 0.1f)
            {
                for (var z = MinZ + 0.05f; z < MaxZ; z += 0.1f)
                {
                    if (!inside(x, z))
                    {
                        continue;
                    }

                    cells++;
                    if (piles.Exists(p => ((p.Center.X - x) * (p.Center.X - x)) + ((p.Center.Z - z) * (p.Center.Z - z)) < p.RadiusMeters * p.RadiusMeters))
                    {
                        covered++;
                    }
                }
            }

            return cells == 0 ? 0f : (float)covered / cells;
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
