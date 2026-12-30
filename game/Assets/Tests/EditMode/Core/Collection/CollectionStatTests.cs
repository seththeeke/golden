using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Stats;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    public sealed class CollectionStatTests
    {
        private sealed class Percent : IStatModifierSource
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

        [Test]
        public void RateModifierScalesPluckAndHold()
        {
            var session = NewSession();
            session.Stats.AddSource(new Percent(StatId.COLLECTION_RATE, 0.25));
            Assert.AreEqual(2.5, session.Collection.Collect(Use("zone-a")).CollectedHair, 1e-9);
            session.Loadout.Grant(new EquipmentId("handheld-vacuum"));
            Assert.AreEqual(37.5, session.Collection.EffectiveRatePerSecond, 1e-9);
        }

        [Test]
        public void RangeModifierExtendsReach()
        {
            var session = NewSession();
            session.Stats.AddSource(new Percent(StatId.COLLECTION_RANGE, 0.2));
            Assert.AreEqual(3.6, session.Collection.EffectiveRangeMeters, 1e-9);
            Assert.AreEqual(CollectionOutcome.COLLECTED, session.Collection.Collect(Use("zone-a", 3.5)).Outcome);
        }

        [Test]
        public void RadiusModifierWidensTheArea()
        {
            var session = NewSession();
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            session.Stats.AddSource(new Percent(StatId.COLLECTION_RADIUS, 0.5));
            Assert.AreEqual(0.75, session.Collection.EffectiveRadiusMeters, 1e-9);
        }
    }
}
