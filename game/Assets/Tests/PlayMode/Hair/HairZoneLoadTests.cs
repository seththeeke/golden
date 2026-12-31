using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Runtime.Hair;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/04-hair-world.md, docs/specs/13-doors.md and docs/specs/14-furniture.md section 8: zones load from the scene.</summary>
    public sealed class HairZoneLoadTests
    {
        private const int TargetingMask = (1 << 6) | (1 << 7) | (1 << 8);

        [UnityTest]
        public IEnumerator SessionHoldsTheTwelvePlaygroundZones()
        {
            var player = new PlayerTestSupport();
            yield return player.Load();
            var zones = player.Session.Definition.Level.Zones;
            var expected = new (string Id, string Room, double Hair)[]
            {
                ("pg-pile-01", "playground", 20), ("pg-pile-02", "playground", 40), ("pg-pile-03", "playground", 80),
                ("pg-pile-04", "playground", 150), ("pg-pile-05", "playground", 300), ("pg-pile-06", "playground", 150),
                ("pg-pile-07", "north-room", 60), ("pg-pile-08", "north-room", 120), ("pg-pile-09", "north-room", 200),
                ("pg-drape-couch", "north-room", 80), ("pg-drape-table", "north-room", 30), ("pg-drape-dresser", "north-room", 40),
            };
            Assert.AreEqual(12, zones.Count);
            foreach (var (id, room, hair) in expected)
            {
                Assert.AreEqual(hair, zones[new ZoneId(id)].InitialHair, id);
                Assert.AreEqual(new RoomId(room), zones[new ZoneId(id)].RoomId, id);
                Assert.AreEqual(hair, player.Session.Hair.Remaining(new ZoneId(id)), id);
            }

            Assert.AreEqual(1270, zones.Items.Sum(z => z.InitialHair));
            PlayerTestSupport.RestoreTime();
        }

        [UnityTest]
        public IEnumerator TargetCollidersMapToTheirZones()
        {
            var player = new PlayerTestSupport();
            yield return player.Load();
            var registry = Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!;
            foreach (var zone in registry.Zones)
            {
                Assert.IsTrue(registry.TryGetZone(zone.TargetCollider, out var id));
                Assert.AreEqual(zone.ZoneId, id);
                var blocker = zone.BlockerCollider;
                if (blocker != null)
                {
                    Assert.IsFalse(registry.TryGetZone(blocker, out _));
                }
            }

            PlayerTestSupport.RestoreTime();
        }

        [UnityTest]
        public IEnumerator TargetingRayHitsThePileAndNoBlocker()
        {
            var player = new PlayerTestSupport();
            yield return player.Load();
            var origin = new Vector3(2f, 1.6f, -5f);
            var direction = (new Vector3(2f, 0.3f, -3f) - origin).normalized;
            Assert.IsTrue(Physics.Raycast(origin, direction, out var hit, 50f, TargetingMask, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(HairZoneAuthoring.HairLayer, hit.collider.gameObject.layer);
            Assert.IsTrue(Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!.TryGetZone(hit.collider, out var zone));
            Assert.AreEqual(new ZoneId("pg-pile-02"), zone);
            PlayerTestSupport.RestoreTime();
        }
    }
}
