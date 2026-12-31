using System.Collections;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Runtime.Hair;
using Golden.Runtime.Hud;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/04-hair-world.md rule 3.9 and leg HAIR-4: the hair switch.</summary>
    public sealed class HairSwitchTests
    {
        [TearDown]
        public void TearDown() => PlayerTestSupport.RestoreTime();

        private static Transform ZonesRoot()
        {
            var root = GameObject.Find("/HairZones");
            Assert.IsNotNull(root, "the playground has no HairZones");
            return root.transform;
        }

        [UnityTest]
        public IEnumerator WithHairOffThePlaygroundLoadsWithNoZones()
        {
            var player = new PlayerTestSupport();
            yield return player.Load("Playground", false);
            yield return null;

            Assert.AreEqual(0, player.Session.Definition.Level.Zones.Count);
            var hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud, "the playground has no Hud");
            Assert.AreEqual("Clean 100%", hud.CleanlinessText);

            var zones = ZonesRoot();
            Assert.Greater(zones.childCount, 0);
            foreach (Transform child in zones)
            {
                Assert.IsFalse(child.gameObject.activeSelf, $"{child.name} is active");
            }

            var registry = Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!;
            Assert.IsTrue(registry.Hidden);
            foreach (var zone in registry.Zones)
            {
                Assert.IsFalse(registry.TryGetZone(zone.TargetCollider, out _), zone.name);
            }

            var east = new DoorId("pg-door-east");
            Assert.IsNull(player.Session.Definition.Level.Doors[east].BlockedBy);
            Assert.AreEqual(DoorRefusal.NONE, player.Session.Doors.Open(east));
            Assert.IsTrue(player.Session.Doors.IsOpen(east));
        }

        [UnityTest]
        public IEnumerator WithHairOnAgainTheNextLoadHasEveryZone()
        {
            var player = new PlayerTestSupport();
            yield return player.Load("Playground", false);
            yield return player.Load("Playground", true);

            Assert.IsTrue(HairSwitch.Enabled);
            Assert.AreEqual(12, player.Session.Definition.Level.Zones.Count);
            foreach (Transform child in ZonesRoot())
            {
                Assert.IsTrue(child.gameObject.activeSelf, $"{child.name} is inactive");
            }

            Assert.IsFalse(Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!.Hidden);
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, player.Session.Doors.Open(new DoorId("pg-door-east")));
        }

        [Test]
        public void NoHairArgumentTurnsTheSwitchOff()
        {
            HairSwitch.Enabled = true;
            HairSwitch.ApplyArguments(new[] { "Golden", "-no-hair" });
            Assert.IsFalse(HairSwitch.Enabled);
        }

        [Test]
        public void ArgumentsWithoutNoHairLeaveTheSwitchOn()
        {
            HairSwitch.Enabled = true;
            HairSwitch.ApplyArguments(new[] { "Golden", "-batchmode" });
            Assert.IsTrue(HairSwitch.Enabled);
        }
    }
}
