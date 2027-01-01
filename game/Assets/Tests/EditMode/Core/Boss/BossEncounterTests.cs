using System;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.4: beginning, the steps, locks, skipping, winning and losing a phase.</summary>
    public sealed class BossEncounterTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private BossEncounter Encounter => _session.Boss;

        [SetUp]
        public void Create()
        {
            _session = NewSession();
            _events = new EventRecorder(_session.Events)
                .Track<BossAttemptStarted>().Track<BossStepChanged>().Track<BossPhaseWon>().Track<BossAttemptLost>().Track<BossHairCleared>();
        }

        private BossStep[] Steps() => _events.Of<BossStepChanged>().Select(e => e.Step).ToArray();

        [Test]
        public void ANewEncounterIsIdleWithGoldieHidden()
        {
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            Assert.AreEqual(0, Encounter.Phase);
            Assert.AreEqual(0, Encounter.TimeRemainingSeconds);
            Assert.AreEqual(0, Encounter.WavesLaunched);
            Assert.IsFalse(Encounter.MovementLocked);
            Assert.IsFalse(Encounter.CanSkipIntro);
            Assert.AreEqual(GoldieAction.HIDDEN, Encounter.Goldie.Action);
            Assert.AreEqual(Battle.DogFlap, Encounter.Goldie.Position);
            Assert.AreEqual(1, Encounter.Goldie.Scale);
            Encounter.Tick(5);
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
        }

        [Test]
        public void CheckRefusesWithNoBossWhileRunningWhenCompleteAndWhenTooFar()
        {
            var plain = TestDefinitions.Session();
            Assert.AreEqual(BossRefusal.NO_BOSS, plain.Boss.Check(BesideBed));
            Assert.AreEqual(BossRefusal.NO_BOSS, plain.Boss.TryBegin(BesideBed));
            plain.Boss.Tick(1);
            Assert.AreEqual(BossStep.IDLE, plain.Boss.Step);

            Assert.AreEqual(BossRefusal.TOO_FAR, Encounter.Check(FarFromBed));
            Assert.AreEqual(BossRefusal.TOO_FAR, Encounter.Check(TestDefinitions.ArenaCenter + new Vector3(0, 0, -5.51f)));
            Assert.AreEqual(BossRefusal.NONE, Encounter.Check(TestDefinitions.ArenaCenter + new Vector3(0, 0, -5.49f)));
            Assert.AreEqual(BossRefusal.NONE, Encounter.Check(BesideBed));
            Begin(_session);
            Assert.AreEqual(BossRefusal.RUNNING, Encounter.Check(BesideBed));
            Assert.AreEqual(BossRefusal.RUNNING, Encounter.TryBegin(BesideBed));

            var done = NewSession();
            done.State.Boss.CampaignComplete = true;
            Assert.AreEqual(BossRefusal.COMPLETE, done.Boss.Check(BesideBed));
        }

        [Test]
        public void TryBeginCountsTheAttemptAndEntersTheIntro()
        {
            Assert.AreEqual(BossRefusal.TOO_FAR, Encounter.TryBegin(FarFromBed));
            Assert.AreEqual(0, _session.State.Boss.Attempts);
            CollectionAssert.IsEmpty(_events.Recorded);

            Assert.AreEqual(BossRefusal.NONE, Encounter.TryBegin(BesideBed));
            Assert.AreEqual(1, _session.State.Boss.Attempts);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            Assert.AreEqual(1, Encounter.Phase);
            Assert.AreEqual(0, Encounter.TimeRemainingSeconds);
            Assert.AreEqual(GoldieAction.STROLL, Encounter.Goldie.Action);
            Assert.AreEqual(Battle.DogFlap, Encounter.Goldie.Position);
            CollectionAssert.AreEqual(new object[] { new BossAttemptStarted(1), new BossStepChanged(BossStep.INTRO) }, _events.Recorded);
        }

        [Test]
        public void TheIntroStrollsLooksAndBarksForItsLengths()
        {
            Begin(_session);
            TickFor(_session, 0.5);
            Assert.AreEqual(GoldieAction.STROLL, Encounter.Goldie.Action);
            Assert.Less(Flat(Encounter.Goldie.Position, BesideBed), Flat(Battle.DogFlap, BesideBed));
            TickFor(_session, 0.75);
            Assert.AreEqual(GoldieAction.LOOK, Encounter.Goldie.Action);
            Assert.AreEqual(3, Flat(Encounter.Goldie.Position, BesideBed), 1e-4, "she stops 3 m short of the player");
            Assert.AreEqual(Math.PI, Math.Abs(Encounter.Goldie.FacingRadians), 1e-6, "she faces south, toward the player");
            TickFor(_session, 0.5);
            Assert.AreEqual(GoldieAction.BARK, Encounter.Goldie.Action);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            TickFor(_session, 0.25);
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
        }

        [Test]
        public void EachStepRunsForItsLengthInOrder()
        {
            Begin(_session);
            Assert.AreEqual(2, WaitThroughStep(_session), "stroll 1 + look 0.5 + bark 0.5");
            Assert.AreEqual(60, Encounter.TimeRemainingSeconds);
            CleanThroughStep(_session);
            Assert.AreEqual(BossStep.GROW, Encounter.Step);
            Assert.AreEqual(1, WaitThroughStep(_session));
            Assert.AreEqual(BossStep.DIG, Encounter.Step);
            CleanThroughStep(_session);
            Assert.AreEqual(BossStep.RAGE, Encounter.Step);
            Assert.AreEqual(1, WaitThroughStep(_session));
            Assert.AreEqual(BossStep.STORM, Encounter.Step);
            CleanThroughStep(_session);
            Assert.AreEqual(BossStep.CONCEDE, Encounter.Step);
            Assert.AreEqual(3, WaitThroughStep(_session));
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            CollectionAssert.AreEqual(
                new[] { BossStep.INTRO, BossStep.RUN, BossStep.GROW, BossStep.DIG, BossStep.RAGE, BossStep.STORM, BossStep.CONCEDE, BossStep.IDLE },
                Steps());
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, _events.Of<BossPhaseWon>().Select(e => e.Phase).ToArray());
        }

        [Test]
        public void ALongTickCarriesIntoTheNextStep()
        {
            Begin(_session);
            _session.Tick(3);
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
            Assert.AreEqual(59, Encounter.TimeRemainingSeconds, 1e-9);
        }

        [Test]
        public void MovementLocksOutsideThePhases()
        {
            Begin(_session);
            var locks = new System.Collections.Generic.Dictionary<BossStep, bool>();
            TickUntil(
                _session,
                () =>
                {
                    locks[Encounter.Step] = Encounter.MovementLocked;
                    ClearPiles(_session);
                    return Encounter.Step == BossStep.IDLE;
                });
            Assert.IsTrue(locks[BossStep.INTRO]);
            Assert.IsFalse(locks[BossStep.RUN]);
            Assert.IsTrue(locks[BossStep.GROW]);
            Assert.IsFalse(locks[BossStep.DIG]);
            Assert.IsTrue(locks[BossStep.RAGE]);
            Assert.IsFalse(locks[BossStep.STORM]);
            Assert.IsTrue(locks[BossStep.CONCEDE]);
            Assert.IsFalse(Encounter.MovementLocked);
        }

        [Test]
        public void TheIntroSkipsOnlyAfterTheFirstAttempt()
        {
            Begin(_session);
            Assert.IsFalse(Encounter.CanSkipIntro);
            Encounter.SkipIntro();
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            Encounter.DevLosePhase();

            Begin(_session);
            Assert.IsTrue(Encounter.CanSkipIntro);
            Encounter.SkipIntro();
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
            Assert.IsFalse(Encounter.CanSkipIntro);
            Assert.AreEqual(60, Encounter.TimeRemainingSeconds);
            Assert.AreEqual(1, _session.BossHair.Piles.Count, "the first clump falls at once");
        }

        [Test]
        public void APhaseIsWonOnlyWhenEveryPileIsClearedAndNoneAreLeftToCreate()
        {
            Begin(_session);
            WaitThroughStep(_session);
            TickFor(_session, 1);
            ClearPiles(_session);
            _session.Tick(0);
            Assert.AreEqual(BossStep.RUN, Encounter.Step, "clumps are still to fall");
            TickFor(_session, 3);
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
            Assert.Greater(_session.BossHair.Piles.Count, 0);
            ClearPiles(_session);
            _session.Tick(0);
            Assert.AreEqual(BossStep.GROW, Encounter.Step);
            CollectionAssert.AreEqual(new[] { new BossPhaseWon(1) }, _events.Of<BossPhaseWon>());
        }

        [Test]
        public void APhaseLostAtZeroClearsHairEndsTheAttemptAndPublishesTheLoss()
        {
            Begin(_session);
            WaitThroughStep(_session);
            TickFor(_session, 59.875);
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
            Assert.AreEqual(0.125, Encounter.TimeRemainingSeconds, 1e-9);
            Assert.AreEqual(8, _session.BossHair.Piles.Count);
            _events.Clear();
            _session.Tick(Step);
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            Assert.AreEqual(0, Encounter.Phase);
            Assert.AreEqual(0, Encounter.TimeRemainingSeconds);
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
            Assert.AreEqual(GoldieAction.HIDDEN, Encounter.Goldie.Action);
            CollectionAssert.AreEqual(new object[] { new BossAttemptLost(1), new BossHairCleared(), new BossStepChanged(BossStep.IDLE) }, _events.Recorded);
        }

        [Test]
        public void PausingStopsTheBattle()
        {
            Begin(_session);
            TickFor(_session, 0.5);
            var pose = Encounter.Goldie.Position;
            _session.Paused = true;
            TickFor(_session, 10);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            Assert.AreEqual(pose, Encounter.Goldie.Position);
            _session.Paused = false;
            TickFor(_session, 1.5);
            Assert.AreEqual(BossStep.RUN, Encounter.Step);
        }

        [Test]
        public void EveryAttemptStartsAtPhaseOne()
        {
            Begin(_session);
            WaitThroughStep(_session);
            CleanThroughStep(_session);
            WaitThroughStep(_session);
            Assert.AreEqual(BossStep.DIG, Encounter.Step);
            Assert.AreEqual(2, Encounter.Phase);
            WaitThroughStep(_session);
            Assert.AreEqual(new BossAttemptLost(2), _events.Of<BossAttemptLost>().Single());

            Begin(_session);
            Assert.AreEqual(2, _session.State.Boss.Attempts);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            Assert.AreEqual(1, Encounter.Phase);
            CollectionAssert.AreEqual(new[] { new BossAttemptStarted(1), new BossAttemptStarted(2) }, _events.Of<BossAttemptStarted>());
        }

        [Test]
        public void TheTimerCountsDownFromThePhaseStart()
        {
            Begin(_session);
            WaitThroughStep(_session);
            TickFor(_session, 1);
            Assert.AreEqual(59, Encounter.TimeRemainingSeconds, 1e-9);
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ABadDeltaThrows(double delta)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Encounter.Tick(delta));
        }

        [Test]
        public void TheEncounterIsNeverSaved()
        {
            Begin(_session);
            TickFor(_session, 3);
            var loaded = new GameSession(_session.Definition, _session.State, TestDefinitions.Services());
            Assert.AreEqual(BossStep.IDLE, loaded.Boss.Step);
            CollectionAssert.IsEmpty(loaded.BossHair.Piles);
            Assert.AreEqual(1, loaded.State.Boss.Attempts);
        }

        [Test]
        public void AStrollFromBesideTheFlapStaysAtTheFlap()
        {
            var at = Battle.DogFlap + new Vector3(0, 0, -1);
            var session = NewSession(With(boss => boss with { BedCenter = at, BedReachMeters = 2.5 }));
            Assert.AreEqual(BossRefusal.NONE, session.Boss.TryBegin(at));
            TickFor(session, 1.25);
            Assert.AreEqual(Battle.DogFlap, session.Boss.Goldie.Position);
        }
    }
}
