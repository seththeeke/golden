using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.1: Goldie's door waits for 80% of the level to be clean.</summary>
    public sealed class DoorGateTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private static ZoneId ZoneA => new ZoneId("zone-a");

        private static ZoneId ZoneB => new ZoneId("zone-b");

        private static ZoneId ZoneC => new ZoneId("zone-c");

        private DoorId Door => BossFixture.GoldieDoor;

        [SetUp]
        public void Create()
        {
            _session = BossFixture.NewSession();
            _events = new EventRecorder(_session.Events).Track<DoorGateReached>().Track<DoorOpened>();
        }

        /// <summary>Removes 300 of the level's 400 hair: 75% clean.</summary>
        private void CleanToSeventyFive()
        {
            _session.Hair.DevClear(ZoneA);
            _session.Hair.DevClear(ZoneB);
        }

        [Test]
        public void TheDefaultDoorIsNotGated()
        {
            Assert.AreEqual(0, TestDefinitions.WestDoor().RequiredCleanliness);
            Assert.AreEqual(0.80, TestDefinitions.GoldieDoor().RequiredCleanliness);
        }

        [Test]
        public void AGatedDoorRefusesBelowItsRequiredCleanlinessAndOpensAtIt()
        {
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Check(Door));
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Open(Door));
            CleanToSeventyFive();
            _session.Hair.Remove(ZoneC, 19);
            Assert.AreEqual(0.7975, _session.Hair.OverallCleanliness, 1e-12);
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Check(Door));
            _session.Hair.Remove(ZoneC, 1);
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Check(Door));
            Assert.AreEqual(DoorRefusal.NONE, _session.Doors.Open(Door));
            Assert.IsTrue(_session.Doors.IsOpen(Door));
        }

        [Test]
        public void AnOpenGatedDoorStaysOpenWhenHairReturns()
        {
            CleanToSeventyFive();
            _session.Hair.DevClear(ZoneC);
            _session.Doors.Open(Door);
            _session.Hair.DevRefillAll();
            Assert.IsTrue(_session.Doors.IsOpen(Door));
            Assert.AreEqual(DoorRefusal.ALREADY_OPEN, _session.Doors.Check(Door));
        }

        [Test]
        public void BlockedByHairWinsOverTheGate()
        {
            var game = TestDefinitions.BossGame();
            var door = TestDefinitions.GoldieDoor() with { BlockedBy = ZoneC };
            var session = BossFixture.NewSession(game with { Level = game.Level with { Doors = TestDefinitions.Doors(door) } });
            Assert.AreEqual(DoorRefusal.BLOCKED_BY_HAIR, session.Doors.Check(Door));
            session.Hair.DevClear(ZoneC);
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, session.Doors.Check(Door));
        }

        [Test]
        public void DoorGateReachedFiresOnceOnCrossing()
        {
            CleanToSeventyFive();
            CollectionAssert.IsEmpty(_events.Of<DoorGateReached>());
            _session.Hair.Remove(ZoneC, 20);
            CollectionAssert.AreEqual(new[] { new DoorGateReached(Door) }, _events.Of<DoorGateReached>());
            _session.Hair.Remove(ZoneC, 20);
            _session.Hair.DevRefillAll();
            _session.Hair.DevClear(ZoneA);
            _session.Hair.DevClear(ZoneB);
            _session.Hair.DevClear(ZoneC);
            Assert.AreEqual(1, _events.Of<DoorGateReached>().Count);
        }

        [Test]
        public void ASessionThatStartsPastTheGateNeverPublishesIt()
        {
            CleanToSeventyFive();
            _session.Hair.Remove(ZoneC, 30);
            var session = new GameSession(_session.Definition, _session.State, TestDefinitions.Services());
            var recorder = new EventRecorder(session.Events).Track<DoorGateReached>();
            session.Hair.DevClear(ZoneC);
            CollectionAssert.IsEmpty(recorder.Recorded);
            Assert.AreEqual(DoorRefusal.NONE, session.Doors.Check(Door));
        }

        [Test]
        public void ADoorOpenedBeforeItsGateIsReachedNeverPublishesIt()
        {
            _session.Doors.DevOpenAll();
            Assert.IsTrue(_session.Doors.IsOpen(Door));
            CleanToSeventyFive();
            _session.Hair.DevClear(ZoneC);
            CollectionAssert.IsEmpty(_events.Of<DoorGateReached>());
        }

        [Test]
        public void ALevelWithNoGatedDoorPublishesNoGate()
        {
            var session = TestDefinitions.Session(TestDefinitions.DoorGame());
            var recorder = new EventRecorder(session.Events).Track<DoorGateReached>();
            session.Hair.DevClear(new ZoneId("zone-a"));
            session.Hair.DevClear(new ZoneId("zone-b"));
            session.Hair.DevClear(new ZoneId("pg-pile-06"));
            CollectionAssert.IsEmpty(recorder.Recorded);
        }

        [Test]
        public void BossHairNeverChangesOverallCleanliness()
        {
            var before = _session.Hair.OverallCleanliness;
            var pile = _session.BossHair.Add(BossPileKind.MOUND, new Vector3(0, -200, 50), 0.9, 14);
            Assert.AreEqual(before, _session.Hair.OverallCleanliness);
            _session.BossHair.Remove(pile.Id, 14);
            Assert.AreEqual(before, _session.Hair.OverallCleanliness);
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Check(Door));
        }
    }
}
