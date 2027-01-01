using System.Collections.Generic;
using System.Linq;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Doors
{
    /// <summary>docs/specs/13-doors.md rules 3.1 and 3.2.</summary>
    public sealed class DoorTests
    {
        private readonly DoorId _west = new DoorId("pg-door-west");
        private readonly DoorId _east = new DoorId("pg-door-east");
        private readonly ZoneId _pile = new ZoneId("pg-pile-06");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void SetUp()
        {
            _session = TestDefinitions.Session(TestDefinitions.DoorGame());
            _events = new EventRecorder(_session.Events).Track<DoorOpened>();
        }

        private DoorId[] Opened() => _events.Of<DoorOpened>().Select(e => e.DoorId).ToArray();

        [Test]
        public void ANewGameHasEveryDoorClosed()
        {
            CollectionAssert.IsEmpty(_session.State.OpenDoors);
            Assert.IsFalse(_session.Doors.IsOpen(_west));
            Assert.IsFalse(_session.Doors.IsOpen(_east));
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Check(_west));
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, _session.Doors.Check(_east));
        }

        [Test]
        public void OpeningADoorKeepsItOpenAndPublishesOnce()
        {
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Open(_west));
            Assert.IsTrue(_session.Doors.IsOpen(_west));
            CollectionAssert.AreEqual(new[] { _west }, _session.State.OpenDoors);
            CollectionAssert.AreEqual(new[] { _west }, Opened());

            Assert.AreEqual(DoorRefusal.ALREADY_OPEN, _session.Doors.Open(_west));
            Assert.AreEqual(DoorRefusal.ALREADY_OPEN, _session.Doors.Check(_west));
            CollectionAssert.AreEqual(new[] { _west }, Opened());
        }

        [Test]
        public void HairHoldsTheEastDoorShutUntilItStopsBlocking()
        {
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, _session.Doors.Open(_east));
            Assert.IsFalse(_session.Doors.IsOpen(_east));
            CollectionAssert.IsEmpty(Opened());

            _session.Hair.Remove(_pile, 135);
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, _session.Doors.Check(_east), "15 of 150 hair still blocks");
            _session.Hair.Remove(_pile, 1);
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Check(_east));
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Open(_east));
            Assert.IsTrue(_session.Doors.IsOpen(_east));
        }

        [Test]
        public void RefillingHairNeverClosesADoor()
        {
            _session.Doors.Open(_west);
            _session.Hair.DevClear(_pile);
            _session.Doors.Open(_east);
            _session.Hair.DevRefillAll();
            Assert.IsTrue(_session.Doors.IsOpen(_west));
            Assert.IsTrue(_session.Doors.IsOpen(_east));
            Assert.AreEqual(DoorRefusal.ALREADY_OPEN, _session.Doors.Check(_east));
        }

        [Test]
        public void DevOpenAllOpensThroughHairInIdOrderAndSkipsOpenDoors()
        {
            _session.Doors.Open(_west);
            _events.Clear();
            _session.Doors.DevOpenAll();
            CollectionAssert.AreEqual(new[] { _east }, Opened());
            CollectionAssert.AreEqual(new[] { _east, _west }, _session.State.OpenDoors);

            var fresh = TestDefinitions.Session(TestDefinitions.DoorGame());
            var recorder = new EventRecorder(fresh.Events).Track<DoorOpened>();
            fresh.Doors.DevOpenAll();
            CollectionAssert.AreEqual(new[] { _east, _west }, recorder.Of<DoorOpened>().Select(e => e.DoorId).ToArray());
        }

        [Test]
        public void AnUnknownDoorThrowsNamingIt()
        {
            var unknown = new DoorId("pg-door-nowhere");
            StringAssert.Contains("pg-door-nowhere", Assert.Throws<KeyNotFoundException>(() => _session.Doors.IsOpen(unknown))!.Message);
            Assert.Throws<KeyNotFoundException>(() => _session.Doors.Check(unknown));
            Assert.Throws<KeyNotFoundException>(() => _session.Doors.Open(unknown));
        }
    }
}
