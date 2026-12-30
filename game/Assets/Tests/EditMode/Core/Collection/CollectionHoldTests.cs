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
    public sealed class CollectionHoldTests
    {
        private readonly EquipmentId _vacuum = new EquipmentId("handheld-vacuum");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = NewSession(TestDefinitions.Zone("pile", 120));
            _session.Loadout.Grant(_vacuum);
            _events = new EventRecorder(_session.Events).Track<CollectingChanged>().Track<CollectionDenied>();
        }

        [Test]
        public void HoldFrameCollectsRateTimesDelta()
        {
            var result = _session.Collection.Collect(Hold("pile", 0.1));
            Assert.AreEqual(3, result.CollectedHair, 1e-9);
            Assert.IsTrue(_session.Collection.IsCollecting);
            Assert.AreEqual(0, _session.Collection.CooldownFraction);
        }

        [Test]
        public void CollectingChangedTrueOnceThenFalseOnEndHold()
        {
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.EndHold();
            _session.Collection.EndHold();
            CollectionAssert.AreEqual(new object[] { new CollectingChanged(_vacuum, true), new CollectingChanged(_vacuum, false) }, _events.Recorded);
        }

        [Test]
        public void AFailedFrameStopsCollecting()
        {
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.Collect(Hold("pile", 0.1, distance: 9));
            Assert.IsFalse(_session.Collection.IsCollecting);
            Assert.AreEqual(new CollectingChanged(_vacuum, false), _events.Recorded[1]);
        }

        [Test]
        public void EquippingStopsCollecting()
        {
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Loadout.Equip(new EquipmentId("tweezers"));
            Assert.IsFalse(_session.Collection.IsCollecting);
            Assert.AreEqual(new CollectingChanged(_vacuum, false), _events.Recorded[1]);
        }

        [Test]
        public void NegativeDeltaThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Collection.Collect(Hold("pile", -0.1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Collection.Collect(Hold("pile", double.NaN)));
            Assert.Throws<ArgumentException>(() => _session.Collection.Collect(Use("pile")));
        }

        [Test]
        public void FullContainerIsDeniedOncePerHold()
        {
            _session.Container.DevFill();
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.Collect(Hold("pile", 0.1));
            Assert.AreEqual(1, _events.Of<CollectionDenied>().Count);
            _session.Collection.EndHold();
            _session.Collection.Collect(Hold("pile", 0.1));
            Assert.AreEqual(2, _events.Of<CollectionDenied>().Count);
        }
    }
}
