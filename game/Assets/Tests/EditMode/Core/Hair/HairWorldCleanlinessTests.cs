using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    public sealed class HairWorldCleanlinessTests
    {
        private readonly ZoneId _small = new ZoneId("small");
        private readonly ZoneId _big = new ZoneId("big");
        private readonly RoomId _roomA = new RoomId("room-a");
        private readonly RoomId _roomB = new RoomId("room-b");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            var game = TestDefinitions.Game();
            var big = TestDefinitions.Zone("big", 600, x: 10) with { RoomId = _roomB };
            var level = game.Level with
            {
                Rooms = TestDefinitions.Rooms(TestDefinitions.Room(), new RoomDefinition(_roomB, "Room B"), new RoomDefinition(new RoomId("room-c"), "Room C")),
                Zones = TestDefinitions.Zones(TestDefinitions.Zone("small", 100), big),
            };
            _session = TestDefinitions.Session(game with { Level = level });
            _events = new EventRecorder(_session.Events).Track<RoomCleanlinessChanged>().Track<OverallCleanlinessChanged>();
        }

        [Test]
        public void ZoneRoomAndOverallAreWeightedByAmount()
        {
            _session.Hair.Remove(_small, 50);
            _session.Hair.Remove(_big, 60);
            Assert.AreEqual(0.5, _session.Hair.ZoneCleanliness(_small), 1e-12);
            Assert.AreEqual(0.1, _session.Hair.ZoneCleanliness(_big), 1e-12);
            Assert.AreEqual(0.5, _session.Hair.RoomCleanliness(_roomA), 1e-12);
            Assert.AreEqual(0.1, _session.Hair.RoomCleanliness(_roomB), 1e-12);
            Assert.AreEqual(110.0 / 700.0, _session.Hair.OverallCleanliness, 1e-12);
        }

        [Test]
        public void RoomWithNoZonesIsClean()
        {
            Assert.AreEqual(1, _session.Hair.RoomCleanliness(new RoomId("room-c")));
        }

        [Test]
        public void NoZonesAtAllIsClean()
        {
            var game = TestDefinitions.Game();
            var session = TestDefinitions.Session(game with { Level = game.Level with { Zones = TestDefinitions.Zones() } });
            Assert.AreEqual(1, session.Hair.OverallCleanliness);
        }

        [Test]
        public void WholePercentCrossingsPublish()
        {
            _session.Hair.Remove(_small, 1);
            Assert.AreEqual(1, _events.Recorded.Count);
            var room = _events.Of<RoomCleanlinessChanged>()[0];
            Assert.AreEqual(_roomA, room.RoomId);
            Assert.AreEqual(0.01, room.Cleanliness, 1e-12);
            _events.Clear();
            _session.Hair.Remove(_big, 7);
            Assert.AreEqual(_roomB, _events.Of<RoomCleanlinessChanged>()[0].RoomId);
            Assert.AreEqual(2, _events.Recorded.Count);
            Assert.AreEqual(8.0 / 700.0, _events.Of<OverallCleanlinessChanged>()[0].Cleanliness, 1e-12);
        }

        [Test]
        public void NoEventWithinAPercent()
        {
            _session.Hair.Remove(_big, 3);
            CollectionAssert.IsEmpty(_events.Recorded);
        }
    }
}
