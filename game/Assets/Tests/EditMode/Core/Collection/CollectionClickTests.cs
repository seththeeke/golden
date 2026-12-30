using System;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    public sealed class CollectionClickTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = NewSession(TestDefinitions.Zone("pile", 120));
            _events = new EventRecorder(_session.Events).Track<ToolUsed>().Track<CollectionDenied>();
        }

        [Test]
        public void TweezersUseCollectsTwoAndStartsTheCooldown()
        {
            var result = _session.Collection.Collect(Use("pile"));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(2, result.CollectedHair);
            Assert.AreEqual(2, _session.Container.ContentsHair);
            Assert.AreEqual(118, _session.Hair.Remaining(new ZoneId("pile")));
            Assert.AreEqual(0.25, _session.Collection.CooldownRemainingSeconds);
            Assert.AreEqual(1, _session.Collection.CooldownFraction);
            Assert.AreEqual(2, _session.State.Lifetime.HairCollected);
            CollectionAssert.AreEqual(new object[] { new ToolUsed(new EquipmentId("tweezers"), 2) }, _events.Recorded);
        }

        [Test]
        public void UseDuringCooldownIsDeniedUntilTicked()
        {
            _session.Collection.Collect(Use("pile"));
            _events.Clear();
            Assert.AreEqual(CollectionOutcome.COOLING_DOWN, _session.Collection.Collect(Use("pile")).Outcome);
            CollectionAssert.AreEqual(new object[] { new CollectionDenied(new EquipmentId("tweezers"), CollectionOutcome.COOLING_DOWN) }, _events.Recorded);
            _session.Tick(0.1);
            Assert.AreEqual(0.6, _session.Collection.CooldownFraction, 1e-9);
            _session.Tick(0.15);
            Assert.AreEqual(0, _session.Collection.CooldownRemainingSeconds, 1e-12);
            Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(Use("pile")).Outcome);
        }

        [Test]
        public void EquippingClearsTheCooldown()
        {
            _session.Collection.Collect(Use("pile"));
            _session.Loadout.Grant(new EquipmentId("lint-roller"));
            Assert.AreEqual(0, _session.Collection.CooldownRemainingSeconds);
        }

        [Test]
        public void ToolUsedPerSuccessOnly()
        {
            _session.Collection.Collect(Use("pile"));
            _session.Collection.Collect(Use("pile"));
            _session.Tick(1);
            _session.Collection.Collect(Use("pile"));
            Assert.AreEqual(2, _events.Of<ToolUsed>().Count);
        }

        [Test]
        public void HoldFrameForTweezersThrows()
        {
            Assert.Throws<ArgumentException>(() => _session.Collection.Collect(Hold("pile", 0.1)));
        }

        [Test]
        public void UseWithAFullContainerIsDeniedEveryTime()
        {
            _session.Container.DevFill();
            Assert.AreEqual(CollectionOutcome.CONTAINER_FULL, _session.Collection.Collect(Use("pile")).Outcome);
            Assert.AreEqual(CollectionOutcome.CONTAINER_FULL, _session.Collection.Collect(Use("pile")).Outcome);
            Assert.AreEqual(2, _events.Of<CollectionDenied>().Count);
        }

        [Test]
        public void PartialSpaceCollectsWhatFits()
        {
            _session.Container.Add(99);
            Assert.AreEqual(1, _session.Collection.Collect(Use("pile")).CollectedHair);
            Assert.AreEqual(119, _session.Hair.Remaining(new ZoneId("pile")));
        }
    }
}
