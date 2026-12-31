using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Stats;
using Golden.Core.Testing;

namespace Golden.Core.Tests.Collection
{
    /// <summary>Sessions, ids and requests for the equipment tier tests (docs/specs/16-equipment-tiers.md).</summary>
    public static class TierFixture
    {
        public static EquipmentId Obliterator => new EquipmentId("particle-obliterator");

        public static EquipmentId BlackHoles => new EquipmentId("pocket-black-holes");

        public static EquipmentId Tweezers => new EquipmentId("tweezers");

        /// <summary>A session of <see cref="TestDefinitions.TierGame"/>, on <paramref name="zones"/> when given.</summary>
        public static GameSession NewSession(params HairZoneDefinition[] zones)
        {
            var game = TestDefinitions.TierGame();
            var level = zones.Length == 0 ? game.Level : game.Level with { Zones = TestDefinitions.Zones(zones) };
            return TestDefinitions.Session(game with { Level = level });
        }

        public static CollectionRequest AreaHold(Vector3 center, double delta) => new CollectionRequest(RequestKind.HOLD_FRAME, delta, null, 0, center);

        /// <summary>A stat source adding <c>amount</c> to the percent sum of one stat.</summary>
        public sealed class Percent : IStatModifierSource
        {
            private readonly StatId _stat;
            private readonly double _amount;

            public Percent(StatId stat, double amount)
            {
                _stat = stat;
                _amount = amount;
            }

            public void Accumulate(StatId stat, ref double percentSum, ref double flatSum)
            {
                if (stat == _stat)
                {
                    percentSum += _amount;
                }
            }
        }
    }
}
