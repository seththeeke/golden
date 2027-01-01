using System;
using System.Linq;
using Golden.Core.Boss;
using Golden.Core.Doors;
using Golden.Core.Persistence;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 7.6: the developer panel's Boss commands.</summary>
    public sealed class BossDevTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private BossEncounter Encounter => _session.Boss;

        [SetUp]
        public void Create()
        {
            _session = NewSession();
            _session.Boss.SetPlayer(FarFromBed, System.Numerics.Vector3.Zero);
            _events = new EventRecorder(_session.Events)
                .Track<BossAttemptStarted>().Track<BossStepChanged>().Track<BossPhaseWon>().Track<BossAttemptLost>().Track<BossHairCleared>()
                .Track<BossVictory>().Track<GameSaved>();
        }

        [TestCase(1, BossStep.RUN)]
        [TestCase(2, BossStep.GROW)]
        [TestCase(3, BossStep.RAGE)]
        public void DevBeginStartsEachPhaseAtItsOpeningStepWithNoIntroOrCleanlinessCheck(int phase, BossStep step)
        {
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Check(GoldieDoor));
            Encounter.DevBegin(phase);
            Assert.AreEqual(step, Encounter.Step);
            Assert.AreEqual(phase, Encounter.Phase);
            Assert.AreEqual(1, _session.State.Boss.Attempts);
            CollectionAssert.AreEqual(new object[] { new BossAttemptStarted(1), new BossStepChanged(step) }, _events.Recorded);
            Assert.AreEqual(DoorRefusal.HOUSE_NOT_CLEAN, _session.Doors.Check(GoldieDoor));
        }

        [Test]
        public void Phase3OpensWithGoldieAtTheCenterGrowingFromHerDigSize()
        {
            Encounter.DevBegin(3);
            Assert.AreEqual(Battle.ArenaCenter, Encounter.Goldie.Position);
            Assert.AreEqual(3, Encounter.Goldie.Scale);
            Assert.AreEqual(GoldieAction.GROW, Encounter.Goldie.Action);
            TickFor(_session, 0.75);
            Assert.AreEqual(GoldieAction.ROAR, Encounter.Goldie.Action);
            Assert.AreEqual(6, Encounter.Goldie.Scale);
        }

        [Test]
        public void Phase2OpensWithGoldieWalkingToTheCenterGrowingAndBarking()
        {
            Encounter.DevBegin(2);
            Assert.AreEqual(GoldieAction.STROLL, Encounter.Goldie.Action);
            TickFor(_session, 0.5);
            Assert.AreEqual(GoldieAction.GROW, Encounter.Goldie.Action);
            Assert.AreEqual(Battle.ArenaCenter, Encounter.Goldie.Position);
            TickFor(_session, 0.25);
            Assert.AreEqual(GoldieAction.BARK, Encounter.Goldie.Action);
            Assert.AreEqual(3, Encounter.Goldie.Scale);
        }

        [Test]
        public void DevBeginEndsARunningAttemptFirst()
        {
            Encounter.DevBegin(1);
            TickFor(_session, 1);
            Assert.Greater(_session.BossHair.Piles.Count, 0);
            _events.Clear();
            Encounter.DevBegin(2);
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
            Assert.AreEqual(2, _session.State.Boss.Attempts);
            CollectionAssert.AreEqual(
                new object[] { new BossHairCleared(), new BossStepChanged(BossStep.IDLE), new BossAttemptStarted(2), new BossStepChanged(BossStep.GROW) },
                _events.Recorded);
        }

        [TestCase(1, BossStep.GROW)]
        [TestCase(2, BossStep.RAGE)]
        [TestCase(3, BossStep.CONCEDE)]
        public void DevWinPhaseClearsBossHairAndWinsTheRunningPhase(int phase, BossStep next)
        {
            Encounter.DevBegin(phase);
            if (phase > 1)
            {
                WaitThroughStep(_session);
            }

            TickFor(_session, 1);
            Assert.Greater(_session.BossHair.Piles.Count, 0);
            Encounter.DevWinPhase();
            Assert.AreEqual(next, Encounter.Step);
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
            CollectionAssert.AreEqual(new[] { new BossPhaseWon(phase) }, _events.Of<BossPhaseWon>());
            Assert.AreEqual(1, _events.Of<BossHairCleared>().Count);
        }

        [Test]
        public void WinPhaseThreeTimesFromTheIntroReachesTheConcession()
        {
            Begin(_session);
            Encounter.DevWinPhase();
            Encounter.DevWinPhase();
            Encounter.DevWinPhase();
            Assert.AreEqual(BossStep.CONCEDE, Encounter.Step);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, _events.Of<BossPhaseWon>().Select(e => e.Phase).ToArray());
        }

        [Test]
        public void DevLosePhaseLosesTheRunningPhase()
        {
            Encounter.DevBegin(2);
            WaitThroughStep(_session);
            Encounter.DevLosePhase();
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            Assert.AreEqual(0, Encounter.TimeRemainingSeconds);
            CollectionAssert.AreEqual(new[] { new BossAttemptLost(2) }, _events.Of<BossAttemptLost>());
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
        }

        [TestCase(0)]
        [TestCase(4)]
        [TestCase(-1)]
        public void DevBeginThrowsForAPhaseOutsideOneToThree(int phase)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Encounter.DevBegin(phase));
            Assert.AreEqual(0, _session.State.Boss.Attempts);
        }

        [Test]
        public void EachCommandThrowsWithNoAttemptRunningOrNoBoss()
        {
            Assert.Throws<InvalidOperationException>(() => Encounter.DevWinPhase());
            Assert.Throws<InvalidOperationException>(() => Encounter.DevLosePhase());
            var plain = TestDefinitions.Session();
            Assert.Throws<InvalidOperationException>(() => plain.Boss.DevBegin(1));
            Assert.Throws<InvalidOperationException>(() => plain.Boss.DevCompleteCampaign());
        }

        [Test]
        public void WinAndLoseThrowDuringTheConcession()
        {
            Encounter.DevBegin(3);
            Encounter.DevWinPhase();
            Assert.AreEqual(BossStep.CONCEDE, Encounter.Step);
            Assert.Throws<InvalidOperationException>(() => Encounter.DevWinPhase());
            Assert.Throws<InvalidOperationException>(() => Encounter.DevLosePhase());
        }

        [Test]
        public void DevCompleteCampaignRunsTheVictoryAtOnce()
        {
            TickFor(_session, 10);
            Encounter.DevBegin(2);
            WaitThroughStep(_session);
            _events.Clear();
            Encounter.DevCompleteCampaign();
            Assert.IsTrue(_session.State.Boss.CampaignComplete);
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
            Assert.AreEqual(GoldieAction.ASLEEP, Encounter.Goldie.Action);
            Assert.AreEqual(Battle.FinalBedPoint, Encounter.Goldie.Position);
            CollectionAssert.AreEqual(
                new object[] { new BossHairCleared(), new BossStepChanged(BossStep.IDLE), new GameSaved("test-level", SaveTrigger.VICTORY), new BossVictory(11) },
                _events.Recorded);

            _events.Clear();
            Encounter.DevCompleteCampaign();
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void DevCompleteCampaignWithNoAttemptOnlyCompletes()
        {
            Encounter.DevCompleteCampaign();
            CollectionAssert.AreEqual(new object[] { new GameSaved("test-level", SaveTrigger.VICTORY), new BossVictory(0) }, _events.Recorded);
        }
    }
}
