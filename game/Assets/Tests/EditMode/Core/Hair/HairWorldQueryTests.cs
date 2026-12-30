using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    public sealed class HairWorldQueryTests
    {
        private static HairWorld World(params HairZoneDefinition[] zones)
        {
            var game = TestDefinitions.Game();
            var level = game.Level with { Zones = TestDefinitions.Zones(zones) };
            return TestDefinitions.Session(game with { Level = level }).Hair;
        }

        [Test]
        public void TouchingSpheresIntersect()
        {
            var world = World(TestDefinitions.Zone("zone-a", radius: 1));
            var results = new List<ZoneId>();
            world.ZonesIntersecting(new Vector3(1.5f, 0, 0), 0.5, results);
            CollectionAssert.AreEqual(new[] { new ZoneId("zone-a") }, results);
        }

        [Test]
        public void SeparatedSpheresDoNot()
        {
            var world = World(TestDefinitions.Zone("zone-a", radius: 1));
            var results = new List<ZoneId>();
            world.ZonesIntersecting(new Vector3(1.6f, 0, 0), 0.5, results);
            CollectionAssert.IsEmpty(results);
        }

        [Test]
        public void EmptyZonesAreExcluded()
        {
            var world = World(TestDefinitions.Zone("zone-a"));
            world.DevClear(new ZoneId("zone-a"));
            var results = new List<ZoneId>();
            world.ZonesIntersecting(Vector3.Zero, 1, results);
            CollectionAssert.IsEmpty(results);
        }

        [Test]
        public void ResultsAreInIdOrderAndClearedFirst()
        {
            var world = World(TestDefinitions.Zone("zone-c", x: 0.5), TestDefinitions.Zone("zone-a", x: -0.5), TestDefinitions.Zone("zone-b"));
            var results = new List<ZoneId> { new ZoneId("stale") };
            world.ZonesIntersecting(Vector3.Zero, 1, results);
            CollectionAssert.AreEqual(new[] { new ZoneId("zone-a"), new ZoneId("zone-b"), new ZoneId("zone-c") }, results);
        }
    }
}
