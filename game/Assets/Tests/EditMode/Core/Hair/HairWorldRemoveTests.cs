using System;
using System.Collections.Generic;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    public sealed class HairWorldRemoveTests
    {
        private readonly ZoneId _a = new ZoneId("zone-a");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<HairCollected>().Track<ZoneCleaned>();
        }

        [Test]
        public void RemovalReturnsTheAmount()
        {
            Assert.AreEqual(30, _session.Hair.Remove(_a, 30));
            Assert.AreEqual(70, _session.Hair.Remaining(_a));
        }

        [Test]
        public void RemovalClampsAtRemaining()
        {
            Assert.AreEqual(100, _session.Hair.Remove(_a, 500));
            Assert.AreEqual(0, _session.Hair.Remaining(_a));
            Assert.AreEqual(0, _session.Hair.Remove(_a, 5));
        }

        [Test]
        public void BelowEpsilonSnapsToZeroAndPublishesZoneCleanedOnce()
        {
            _session.Hair.Remove(_a, 99.995);
            Assert.AreEqual(0, _session.Hair.Remaining(_a));
            _session.Hair.Remove(_a, 1);
            var cleaned = _events.Of<ZoneCleaned>();
            Assert.AreEqual(1, cleaned.Count);
            Assert.AreEqual(new ZoneCleaned(_a, new RoomId("room-a")), cleaned[0]);
        }

        [Test]
        public void HairCollectedCarriesAmountAndNewFraction()
        {
            _session.Hair.Remove(_a, 25);
            Assert.AreEqual(new HairCollected(_a, 25, 0.75), _events.Of<HairCollected>()[0]);
        }

        [Test]
        public void ZeroRemovalPublishesNothing()
        {
            Assert.AreEqual(0, _session.Hair.Remove(_a, 0));
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidAmountThrows(double amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Hair.Remove(_a, amount));
        }

        [Test]
        public void UnknownZoneThrows()
        {
            var unknown = new ZoneId("nowhere");
            Assert.Throws<KeyNotFoundException>(() => _session.Hair.Remove(unknown, 1));
            Assert.Throws<KeyNotFoundException>(() => _session.Hair.Remaining(unknown));
        }

        [Test]
        public void DevClearRemovesEverything()
        {
            _session.Hair.DevClear(_a);
            Assert.AreEqual(0, _session.Hair.Remaining(_a));
            Assert.AreEqual(1, _events.Of<ZoneCleaned>().Count);
        }
    }
}
