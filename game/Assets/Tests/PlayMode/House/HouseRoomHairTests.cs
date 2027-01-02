using System.Collections;
using System.Collections.Generic;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.DevTools.Commands;
using Golden.DevTools.Panel;
using Golden.Presentation.Hair;
using Golden.Runtime.Hair;
using Golden.Runtime.Player;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/30-room-hair.md legs RHAIR-1 to RHAIR-3: the kitchen's hair (rule 3.2), the room landings with their developer commands (rule 3.3), every other room's hair (rules 3.4 to 3.11), and the pool's wet and floating hair (rule 3.12).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HouseRoomHairTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Kitchen = "house-kitchen";

        /// <summary>The kitchen's interior, west wall to east wall and south wall to the cabinet fronts on the north wall (rule 3.2.1).</summary>
        private const float MinX = -30.48f;
        private const float MaxX = -10.87f;
        private const float MinZ = -9.144f;
        private const float MaxZ = -1.4f;

        /// <summary>The island's footprint on x, and its north and the stools' south faces (rule 3.2.2).</summary>
        private const float IslandWest = -23.9f;
        private const float IslandEast = -19.1f;
        private const float IslandNorth = -4.2f;
        private const float StoolsSouth = -6.3f;

        /// <summary>A gap narrower than the player's capsule does not let the player through.</summary>
        private static readonly float PlayerWidth = 2f * HairZoneRegistry.PlayerRadius;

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
        public IEnumerator TheKitchensHeapsGatesAndTableDrapeLoadInTheKitchen()
        {
            yield return _player.Load(Scene);
            var zones = _player.Session.Definition.Level.Zones;
            foreach (var id in new[] { "house-kt-pile-island-north", "house-kt-pile-island-south", "house-kt-pile-table" })
            {
                Assert.IsTrue(zones.TryGet(new ZoneId(id), out var gate), $"no zone {id}");
                Assert.AreEqual(HairZoneShape.PILE, gate.Shape, id);
            }

            Assert.IsTrue(zones.TryGet(new ZoneId("house-kt-drape-kitchentable"), out var drape), "no table drape");
            Assert.AreEqual(HairZoneShape.DRAPE, drape.Shape);
            var heaps = 0;
            foreach (var zone in zones.Items)
            {
                if (!zone.Id.Value.StartsWith("house-kt-", System.StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.AreEqual(new RoomId(Kitchen), zone.RoomId, zone.Id.Value);
                if (zone.Id.Value.StartsWith("house-kt-heap-", System.StringComparison.Ordinal))
                {
                    heaps++;
                    Assert.GreaterOrEqual(zone.RadiusMeters, HairLayout.MinRadius - 1e-6, zone.Id.Value);
                }
            }

            Assert.Greater(heaps, 10, "generated heaps");
        }

        [UnityTest]
        public IEnumerator BothLanesBesideTheIslandAreHeldTheAppliancesSideIsFullAndTheWineCellarAndTheWayInAreClear()
        {
            yield return _player.Load(Scene);
            var piles = Piles();
            Assert.IsTrue(Held(piles, IslandNorth, MaxZ), "the lane north of the island lets the player through");
            Assert.IsTrue(Held(piles, MinZ, StoolsSouth), "the lane south of the island lets the player through");
            Assert.GreaterOrEqual(Coverage(piles, (x, z) => x < -17f && z > IslandNorth), 0.7f, "the appliances' side");
            Assert.AreEqual(0f, Coverage(piles, (x, z) => x > -15.9f && z > -4.4f), "the wine cellar");
            Assert.AreEqual(0f, Coverage(piles, (x, z) => x > -16.5f && Mathf.Abs(z + 5.5f) < 0.45f), "the way in");
            Assert.GreaterOrEqual(Coverage(piles, (x, z) => Vector2.Distance(new Vector2(x, z), new Vector2(-13.2f, -7.5f)) < 1.6f), 0.6f, "round the table");
            var all = Coverage(piles, (x, z) => true);
            Assert.That(all, Is.InRange(0.4f, 0.7f), "the kitchen's cover");
        }

        [UnityTest]
        public IEnumerator EveryLandingStandsInItsRoomClearOfEveryHeap()
        {
            yield return _player.Load(Scene);
            var landings = Object.FindObjectsByType<RoomLanding>(FindObjectsInactive.Exclude);
            var rooms = new Dictionary<string, HairRoomVolume>();
            foreach (var volume in Object.FindObjectsByType<HairRoomVolume>(FindObjectsInactive.Exclude))
            {
                rooms[volume.RoomId] = volume;
            }

            var commands = new HashSet<string>();
            foreach (var command in DevCommandCatalog.All)
            {
                if (command is GoToRoomCommand room)
                {
                    commands.Add(room.Room);
                }
            }

            Assert.AreEqual(commands.Count, landings.Length, "one landing per room command");
            foreach (var landing in landings)
            {
                Assert.IsTrue(commands.Contains(landing.RoomId), $"{landing.RoomId} has no command");
                Assert.IsTrue(_player.Session.Definition.Level.Rooms.TryGet(new RoomId(landing.RoomId), out _), $"{landing.RoomId} is no level room");
                var at = landing.transform.position;
                if (rooms.TryGetValue(landing.RoomId, out var volume))
                {
                    Assert.IsTrue(at.x > volume.InteriorMin.x && at.x < volume.InteriorMax.x && at.z > volume.InteriorMin.z && at.z < volume.InteriorMax.z, $"{landing.RoomId}'s landing {at} lies outside its room");
                }

                foreach (var pile in Piles())
                {
                    var distance = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(pile.Center.X, pile.Center.Z));
                    Assert.Greater(distance, pile.RadiusMeters + HairZoneRegistry.PlayerRadius, $"{landing.RoomId}'s landing stands in {pile.Id.Value}");
                }
            }
        }

        [UnityTest]
        public IEnumerator GoingToTheKitchenSetsThePlayerDownInsideItAndShowsItsHair()
        {
            yield return _player.Load(Scene);
            var command = new GoToRoomCommand(Kitchen, "Go to Kitchen");
            command.Execute(new DevContext(_player.Session, Camera.main!, Object.FindAnyObjectByType<Golden.Runtime.Root.GameRoot>()!, null!));
            yield return null;
            yield return null;
            var at = _player.Motor.transform.position;
            Assert.AreEqual(-11.7f, at.x, 0.05f, "x");
            Assert.AreEqual(-5.5f, at.z, 0.05f, "z");
            var forward = Camera.main!.transform.forward;
            Assert.Less(Vector3.Angle(new Vector3(forward.x, 0f, forward.z), Vector3.left), 2f, "facing west into the kitchen");
            var revealer = Object.FindAnyObjectByType<HairRevealer>();
            Assert.IsNotNull(revealer);
            Assert.AreEqual(Kitchen, revealer!.CurrentRoom);
            Assert.IsTrue(Object.FindAnyObjectByType<HairField>()!.IsRevealed(Kitchen), "the kitchen's hair does not draw");
        }

        /// <summary>Rules 3.4 to 3.11: each room's level room, id prefix, interior, fewest generated heaps, cover range, gates and drapes.</summary>
        private static readonly (string Room, string Prefix, float MinX, float MaxX, float MinZ, float MaxZ, int Heaps, float LeastCover, float MostCover, string[] Gates, string[] Drapes)[] Rooms =
        {
            ("house-garage", "house-ga-", -43.0f, -30.68f, -9.144f, 2.5f, 15, 0.7f, 0.95f, new[] { "house-ga-pile-car-south", "house-ga-pile-car-north", "house-ga-pile-garden-door" }, new string[0]),
            ("house-garden", "house-gd-", -51.0f, -35.2f, 2.7f, 29.7f, 0, 0.005f, 0.05f, new[] { "house-gd-pile-north-west", "house-gd-pile-south-west", "house-gd-pile-north-east", "house-gd-pile-south-east" }, new[] { "house-gd-drape-benchwestnook", "house-gd-drape-benchnorthwalk", "house-gd-drape-benchsouthnook" }),
            ("house-pool", "house-pl-", -35.0f, -19.0f, 13.8f, 29.7f, 20, 0.5f, 0.75f, new[] { "house-pl-pile-lounger", "house-pl-pile-slide", "house-pl-pile-slide-ladder", "house-pl-pile-diving-board", "house-pl-pile-bar" }, new[] { "house-pl-drape-poollounger2", "house-pl-drape-poolslide", "house-pl-drape-pooldivingboard", "house-pl-drape-poolbarcounter", "house-pl-drape-poolchair1" }),
            ("house-game-room", "house-gm-", -20.8f, 6.4f, 6.6f, 13.4f, 20, 0.8f, 1f, new[] { "house-gm-pile-gym-door" }, new[] { "house-gm-drape-pooltable", "house-gm-drape-pingpongtable", "house-gm-drape-sectionalmain" }),
            ("house-gym", "house-gy-", -1.4f, 12.0f, 13.6f, 21.2f, 5, 0.25f, 0.55f, new[] { "house-gy-pile-squat-rack" }, new[] { "house-gy-drape-gymbench", "house-gy-drape-gymtreadmill1", "house-gy-drape-gymrower" }),
            ("house-kid-girl", "house-kg-", 15.4f, 33.3f, 13.6f, 21.0f, 15, 0.65f, 0.95f, new string[0], new[] { "house-kg-drape-girlbed", "house-kg-drape-crafttable" }),
            ("house-kid-boy", "house-kb-", 24.2f, 33.3f, 4.4f, 13.4f, 10, 0.65f, 0.95f, new string[0], new[] { "house-kb-drape-boybed", "house-kb-drape-boydesk" }),
            ("house-kids-bath", "house-kk-", 33.5f, 39.5f, 9.6f, 17.2f, 1, 0.05f, 0.3f, new string[0], new string[0]),
        };

        [UnityTest]
        public IEnumerator EveryRoomsHairLoadsInItsRoomAndCoversWhatItsBriefAsks()
        {
            yield return _player.Load(Scene);
            var zones = _player.Session.Definition.Level.Zones;
            var piles = Piles();
            foreach (var room in Rooms)
            {
                var heaps = 0;
                foreach (var zone in zones.Items)
                {
                    if (zone.Id.Value.StartsWith(room.Prefix, System.StringComparison.Ordinal))
                    {
                        Assert.AreEqual(new RoomId(room.Room), zone.RoomId, zone.Id.Value);
                        heaps += zone.Id.Value.StartsWith(room.Prefix + "heap-", System.StringComparison.Ordinal) ? 1 : 0;
                    }
                }

                Assert.GreaterOrEqual(heaps, room.Heaps, $"{room.Room}'s generated heaps");
                foreach (var id in room.Gates)
                {
                    Assert.IsTrue(zones.TryGet(new ZoneId(id), out var gate), $"no zone {id}");
                    Assert.AreEqual(HairZoneShape.PILE, gate.Shape, id);
                }

                foreach (var id in room.Drapes)
                {
                    Assert.IsTrue(zones.TryGet(new ZoneId(id), out var drape), $"no zone {id}");
                    Assert.AreEqual(HairZoneShape.DRAPE, drape.Shape, id);
                }

                var cover = Coverage(piles, room.MinX, room.MaxX, room.MinZ, room.MaxZ, (x, z) => true);
                Assert.That(cover, Is.InRange(room.LeastCover, room.MostCover), $"{room.Room}'s cover");
            }
        }

        [UnityTest]
        public IEnumerator TheCarIsBuriedTheWaterIsBareTheGymsWayIsClearAndTheDoorsBeyondAreHeld()
        {
            yield return _player.Load(Scene);
            var piles = Piles();
            Assert.GreaterOrEqual(Coverage(piles, -37.8f, -35.8f, -7.9f, -3.4f, (x, z) => true), 0.9f, "the car");
            Assert.IsTrue(Under(piles, -39.0f, 2.2f), "the way to the garden door");
            Assert.LessOrEqual(Coverage(piles, -31.0f, -23.0f, 19.5f, 24.0f, (x, z) => true), 0.02f, "the pool's water");
            Assert.IsTrue(Under(piles, 0.4f, 13.0f), "the game room's door to the weight room");
            foreach (var (ax, az, bx, bz) in new[] { (9.75f, 14.2f, 8.2f, 15.6f), (8.2f, 15.6f, 2.0f, 15.6f), (2.0f, 15.6f, 0.8f, 14.1f) })
            {
                for (var t = 0f; t <= 1f; t += 0.05f)
                {
                    var x = Mathf.Lerp(ax, bx, t);
                    var z = Mathf.Lerp(az, bz, t);
                    Assert.IsFalse(piles.Exists(p => Vector2.Distance(new Vector2(x, z), new Vector2(p.Center.X, p.Center.Z)) < p.RadiusMeters + HairZoneRegistry.PlayerRadius), $"the weight room's way between its doors meets hair at ({x:F2}, {z:F2})");
                }
            }
        }

        [UnityTest]
        public IEnumerator ThePoolsHeapsBesideTheWaterAreWetAndEveryOtherHeapIsDry()
        {
            yield return _player.Load(Scene);
            var wet = 0;
            var dry = 0;
            foreach (var pile in Object.FindObjectsByType<HairPileVisual>(FindObjectsInactive.Exclude))
            {
                var zone = pile.GetComponent<HairZoneAuthoring>();
                var id = pile.gameObject.name;
                if (!id.StartsWith("house-pl-", System.StringComparison.Ordinal))
                {
                    Assert.AreEqual(0f, pile.Wetness, $"{id} is wet away from the pool");
                    continue;
                }

                var at = pile.transform.position;
                var expected = (float)HairWetness.Of(at.x, at.z, zone.Radius, -31.0, -23.0, 19.5, 24.0, 1.5);
                Assert.AreEqual(expected, pile.Wetness, 1e-4f, id);
                wet += pile.Wetness >= 0.5f ? 1 : 0;
                dry += pile.Wetness == 0f ? 1 : 0;
            }

            Assert.GreaterOrEqual(wet, 5, "wet heaps by the water");
            Assert.GreaterOrEqual(dry, 5, "dry heaps away from the water");
        }

        [UnityTest]
        public IEnumerator HairFloatsOnThePoolsWaterAndDriftsSlowly()
        {
            yield return _player.Load(Scene);
            var floating = Object.FindAnyObjectByType<Golden.Presentation.House.PoolFloatingHair>();
            Assert.IsNotNull(floating, "no floating hair");
            var water = floating!.GetComponent<Golden.Presentation.House.PoolWater>();
            var clumps = floating.Clumps;
            Assert.AreEqual(14, clumps.Length, "clumps");
            var before = new Vector3[clumps.Length];
            for (var i = 0; i < clumps.Length; i++)
            {
                before[i] = clumps[i].position;
            }

            var start = Time.time;
            yield return PlayerTestSupport.Hold(2f, _ => { });
            var seconds = Time.time - start;
            var moved = 0;
            var margin = Golden.Presentation.House.PoolFloatingHair.EdgeMargin - 0.01f;
            for (var i = 0; i < clumps.Length; i++)
            {
                var at = clumps[i].position;
                Assert.That(at.x, Is.InRange(-31.0f + margin, -23.0f - margin), $"clump {i} x");
                Assert.That(at.z, Is.InRange(19.5f + margin, 24.0f - margin), $"clump {i} z");
                var surface = water.transform.position.y + water.SampleHeight(at) + Golden.Presentation.House.PoolFloatingHair.RideHeight;
                Assert.AreEqual(surface, at.y, 0.02f, $"clump {i} rides the surface");
                var drift = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(before[i].x, before[i].z));
                Assert.LessOrEqual(drift, (Golden.Presentation.House.PoolFloatingHair.MaxDriftSpeed * seconds) + 0.01f, $"clump {i} drifts too fast");
                moved += drift > 0.01f ? 1 : 0;
            }

            Assert.Greater(moved, clumps.Length / 2, "the clumps drift");
        }

        [UnityTest]
        public IEnumerator EveryHeapsTargetReachesItsDrawnPeakSoAimingHighOnAHeapHitsIt()
        {
            yield return _player.Load(Scene);
            var checkedHeaps = 0;
            foreach (var pile in Object.FindObjectsByType<HairPileVisual>(FindObjectsInactive.Exclude))
            {
                var zone = pile.GetComponent<HairZoneAuthoring>();
                if (zone == null || zone.Shape != HairZoneShape.PILE)
                {
                    continue;
                }

                var top = pile.TopMeters;
                Assert.GreaterOrEqual(zone.TargetCollider.bounds.max.y, top - 0.01f, $"{pile.name}'s target stops below its peak");

                // From 0.5 m outside the heap, aim at a point three quarters of the way up its axis.
                var at = pile.transform.position;
                var aim = at + (Vector3.up * (0.75f * (top - at.y)));
                var eye = at + (Vector3.right * (zone.Radius + 0.5f)) + (Vector3.up * 1.65f);
                var ray = new Ray(eye, (aim - eye).normalized);
                Assert.IsTrue(zone.TargetCollider.Raycast(ray, out _, 50f), $"aiming high on {pile.name} misses its target");
                checkedHeaps++;
            }

            Assert.Greater(checkedHeaps, 100, "heaps checked");
        }

        private List<HairZoneDefinition> Piles()
        {
            var piles = new List<HairZoneDefinition>();
            foreach (var zone in _player.Session.Definition.Level.Zones.Items)
            {
                if (zone.Shape == HairZoneShape.PILE)
                {
                    piles.Add(zone);
                }
            }

            return piles;
        }

        /// <summary>Whether some line across the island's length, from <paramref name="south"/> to <paramref name="north"/>, lies under piles with no gap the player fits through.</summary>
        private static bool Held(List<HairZoneDefinition> piles, float south, float north)
        {
            for (var x = IslandWest; x <= IslandEast; x += 0.1f)
            {
                var gap = 0f;
                var widest = 0f;
                for (var z = south; z <= north; z += 0.02f)
                {
                    gap = Under(piles, x, z) ? 0f : gap + 0.02f;
                    widest = Mathf.Max(widest, gap);
                }

                if (widest < PlayerWidth)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Under(List<HairZoneDefinition> piles, float x, float z) =>
            piles.Exists(p => ((p.Center.X - x) * (p.Center.X - x)) + ((p.Center.Z - z) * (p.Center.Z - z)) < p.RadiusMeters * p.RadiusMeters);

        /// <summary>The share of the kitchen's floor cells where <paramref name="inside"/> holds that lie under a pile, on a 0.1 m grid.</summary>
        private static float Coverage(List<HairZoneDefinition> piles, System.Func<float, float, bool> inside) => Coverage(piles, MinX, MaxX, MinZ, MaxZ, inside);

        /// <summary>The share of the floor cells in the rectangle where <paramref name="inside"/> holds that lie under a pile, on a 0.1 m grid.</summary>
        private static float Coverage(List<HairZoneDefinition> piles, float minX, float maxX, float minZ, float maxZ, System.Func<float, float, bool> inside)
        {
            var cells = 0;
            var covered = 0;
            for (var x = minX + 0.05f; x < maxX; x += 0.1f)
            {
                for (var z = minZ + 0.05f; z < maxZ; z += 0.1f)
                {
                    if (!inside(x, z))
                    {
                        continue;
                    }

                    cells++;
                    covered += Under(piles, x, z) ? 1 : 0;
                }
            }

            return cells == 0 ? 0f : (float)covered / cells;
        }
    }
}
