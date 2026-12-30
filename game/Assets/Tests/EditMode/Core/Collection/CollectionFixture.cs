using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;

namespace Golden.Core.Tests.Collection
{
    /// <summary>Sessions and requests for collection tests.</summary>
    public static class CollectionFixture
    {
        public static GameSession NewSession(params HairZoneDefinition[] zones)
        {
            var game = TestDefinitions.Game();
            var level = zones.Length == 0 ? game.Level : game.Level with { Zones = TestDefinitions.Zones(zones) };
            return TestDefinitions.Session(game with { Level = level });
        }

        public static CollectionRequest Use(string zone, double distance = 1.0) =>
            new CollectionRequest(RequestKind.USE, 0, new ZoneId(zone), distance, Vector3.Zero);

        public static CollectionRequest UseNothing() => new CollectionRequest(RequestKind.USE, 0, null, 0, Vector3.Zero);

        public static CollectionRequest Hold(string zone, double delta, double distance = 1.0) =>
            new CollectionRequest(RequestKind.HOLD_FRAME, delta, new ZoneId(zone), distance, Vector3.Zero);

        public static CollectionRequest AreaUse(Vector3 center) => new CollectionRequest(RequestKind.USE, 0, null, 0, center);
    }
}
