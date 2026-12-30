using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    public sealed class CollectionTargetingTests
    {
        [Test]
        public void NoZoneIsNoTarget()
        {
            var session = NewSession();
            Assert.AreEqual(CollectionOutcome.NO_TARGET, session.Collection.Collect(UseNothing()).Outcome);
            CollectionAssert.IsEmpty(session.Collection.LastTouchedZones);
        }

        [Test]
        public void TweezersReachExactlyThreeMeters()
        {
            var session = NewSession();
            Assert.AreEqual(CollectionOutcome.OUT_OF_RANGE, session.Collection.Collect(Use("zone-a", 3.1)).Outcome);
            Assert.AreEqual(CollectionOutcome.COLLECTED, session.Collection.Collect(Use("zone-a", 3.0)).Outcome);
        }

        [Test]
        public void AreaUseSplitsInProportionToRemaining()
        {
            var session = NewSession(TestDefinitions.Zone("small", 100, x: -1), TestDefinitions.Zone("large", 300, x: 1));
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            var result = session.Collection.Collect(AreaUse(Vector3.Zero));
            Assert.AreEqual(6, result.CollectedHair, 1e-9);
            Assert.AreEqual(98.5, session.Hair.Remaining(new ZoneId("small")), 1e-9);
            Assert.AreEqual(295.5, session.Hair.Remaining(new ZoneId("large")), 1e-9);
            CollectionAssert.AreEqual(new[] { new ZoneId("large"), new ZoneId("small") }, session.Collection.LastTouchedZones);
        }

        [Test]
        public void AreaWithNoZoneIsNoTarget()
        {
            var session = NewSession();
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            Assert.AreEqual(CollectionOutcome.NO_TARGET, session.Collection.Collect(AreaUse(new Vector3(50, 0, 50))).Outcome);
        }

        [Test]
        public void AnEmptiedTargetIsNoTarget()
        {
            var session = NewSession();
            session.Hair.DevClear(new ZoneId("zone-a"));
            Assert.AreEqual(CollectionOutcome.NO_TARGET, session.Collection.Collect(Use("zone-a")).Outcome);
        }

        [Test]
        public void PausedIsPausedAndCollectsNothing()
        {
            var session = NewSession();
            session.Paused = true;
            Assert.AreEqual(CollectionOutcome.PAUSED, session.Collection.Collect(Use("zone-a")).Outcome);
            Assert.AreEqual(0, session.Container.ContentsHair);
        }
    }
}
