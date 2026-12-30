using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    public sealed class HairWorldBlockingTests
    {
        private readonly ZoneId _a = new ZoneId("zone-a");
        private readonly ZoneId _b = new ZoneId("zone-b");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<ZoneUnblocked>().Track<ZoneBlocked>().Track<ZonesRefilled>();
        }

        [Test]
        public void BlocksAtFullAndAtExactlyTheThreshold()
        {
            Assert.IsTrue(_session.Hair.IsBlocking(_a));
            _session.Hair.Remove(_a, 90);
            Assert.IsTrue(_session.Hair.IsBlocking(_a));
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void DoesNotBlockBelowTheThreshold()
        {
            _session.Hair.Remove(_a, 90.5);
            Assert.IsFalse(_session.Hair.IsBlocking(_a));
        }

        [Test]
        public void ZoneUnblockedOnceOnCrossing()
        {
            _session.Hair.Remove(_a, 95);
            _session.Hair.Remove(_a, 2);
            CollectionAssert.AreEqual(new object[] { new ZoneUnblocked(_a) }, _events.Recorded);
        }

        [Test]
        public void RefillPublishesZonesRefilledThenZoneBlockedForUnblockedZones()
        {
            _session.Hair.DevClear(_a);
            _session.Hair.Remove(_b, 10);
            _events.Clear();
            _session.Hair.DevRefillAll();
            CollectionAssert.AreEqual(new object[] { new ZonesRefilled(), new ZoneBlocked(_a) }, _events.Recorded);
            Assert.AreEqual(100, _session.Hair.Remaining(_a));
            Assert.AreEqual(200, _session.Hair.Remaining(_b));
        }
    }
}
