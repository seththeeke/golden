using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.6: holes open on a timer, well up with hair and overflow into mounds.</summary>
    public sealed class BossDigTests
    {
        private readonly List<(double Seconds, BossPileAdded Pile)> _added = new List<(double, BossPileAdded)>();
        private GameSession _session = null!;
        private EventRecorder _events = null!;
        private double _seconds;

        private List<(double Seconds, BossPileAdded Pile)> Holes => _added.Where(a => a.Pile.Kind == BossPileKind.HOLE).ToList();

        [SetUp]
        public void Create() => Start(NewSession());

        private void Start(GameSession session)
        {
            _session = session;
            _added.Clear();
            _events = new EventRecorder(session.Events).Track<BossPileCleared>().Track<BossPhaseWon>();
            session.Boss.SetPlayer(BesideBed, Vector3.Zero);
            session.Boss.DevBegin(2);
            WaitThroughStep(session);
            Assert.AreEqual(BossStep.DIG, session.Boss.Step);
            _seconds = 0;
            session.Events.Subscribe<BossPileAdded>(e => _added.Add((_seconds, e)));
        }

        private void Run(double seconds, Action? eachTick = null)
        {
            var ticks = (int)Math.Round(seconds / Step);
            for (var i = 0; i < ticks; i++)
            {
                _seconds += Step;
                _session.Tick(Step);
                eachTick?.Invoke();
            }
        }

        [Test]
        public void DiggingStartsWithAHoleAtOnceAndGoldieAtHerDigSize()
        {
            Assert.AreEqual(1, _session.BossHair.Piles.Count);
            var hole = _session.BossHair.Piles[0];
            Assert.AreEqual(BossPileKind.HOLE, hole.Kind);
            Assert.AreEqual(10, hole.RemainingHair);
            Assert.AreEqual(0.8, hole.RadiusMeters);
            Assert.AreEqual(3, _session.Boss.Goldie.Scale);
            Assert.AreEqual(GoldieAction.BOUND, _session.Boss.Goldie.Action);
        }

        [Test]
        public void HolesOpenEveryIntervalAtMostThreeAtOnceWaitingForASlot()
        {
            Run(30);
            var holes = Holes;
            CollectionAssert.AreEqual(new[] { 3.0, 6.0, 18.0 }, holes.Select(h => h.Seconds).ToArray(), "the fourth waits for the first to overflow at 15 s, then an interval");
        }

        [Test]
        public void ClearingAHoleWhileAllAreOpenOpensTheNextAnIntervalLater()
        {
            Run(10);
            var first = _session.BossHair.Piles.First(p => p.Kind == BossPileKind.HOLE);
            _session.BossHair.Remove(first.Id, first.RemainingHair);
            Run(5);
            CollectionAssert.AreEqual(new[] { 3.0, 6.0, 13.0 }, Holes.Select(h => h.Seconds).ToArray());
        }

        [Test]
        public void TwelveHolesOpenInAllWithThePlaygroundValues()
        {
            Start(NewSession(With(boss => boss with { Dig = boss.Dig with { TimeLimitSeconds = 120, IntervalSeconds = 9, HoleCount = 12 } })));
            Run(119, ClearHoles);
            var holes = Holes.Select(h => h.Seconds).ToArray();
            Assert.AreEqual(11, holes.Length, "the first opened at the phase's start");
            CollectionAssert.AreEqual(Enumerable.Range(1, 11).Select(i => i * 9.0).ToArray(), holes);
        }

        private void ClearHoles()
        {
            foreach (var pile in _session.BossHair.Piles.ToList())
            {
                _session.BossHair.Remove(pile.Id, pile.RemainingHair);
            }
        }

        [Test]
        public void PlacementKeepsItsDistances()
        {
            var player = TestDefinitions.ArenaCenter + new Vector3(8, 0, 0);
            var session = NewSession(With(boss => boss with { Dig = boss.Dig with { HoleCount = 30, MaxActiveHoles = 6, IntervalSeconds = 1, GrowthHairPerSecond = 0.1 } }));
            var centers = new List<Vector3>();
            session.Events.Subscribe<BossPileAdded>(e =>
            {
                if (e.Kind == BossPileKind.HOLE)
                {
                    Assert.LessOrEqual(Flat(e.Center, TestDefinitions.ArenaCenter), 20 + 1e-4);
                    Assert.GreaterOrEqual(BedDistance(e.Center), 4);
                    Assert.GreaterOrEqual(Flat(e.Center, player), 4);
                    foreach (var pile in session.BossHair.Piles.Where(p => p.Id != e.Pile && p.Kind != BossPileKind.CLUMP))
                    {
                        Assert.GreaterOrEqual(Flat(e.Center, pile.Center), 4);
                    }

                    Assert.AreEqual(-200, e.Center.Y);
                    centers.Add(e.Center);
                }
            });
            session.Boss.SetPlayer(player, Vector3.Zero);
            session.Boss.DevBegin(2);
            for (var i = 0; i < 400; i++)
            {
                session.Tick(Step);
                if (i % 24 == 0 && session.BossHair.Piles.Count > 0)
                {
                    var pile = session.BossHair.Piles[0];
                    session.BossHair.Remove(pile.Id, pile.RemainingHair);
                }
            }

            Assert.Greater(centers.Count, 10);
        }

        [Test]
        public void ACrowdedArenaTakesThePointWithTheMostRoom()
        {
            var session = NewSession(With(boss => boss with { Dig = boss.Dig with { DigRadiusMeters = 1 } }));
            session.Boss.SetPlayer(TestDefinitions.ArenaCenter, Vector3.Zero);
            session.Boss.DevBegin(2);
            WaitThroughStep(session);
            var hole = session.BossHair.Piles.Single();
            Assert.LessOrEqual(Flat(hole.Center, TestDefinitions.ArenaCenter), 1 + 1e-4);
        }

        [Test]
        public void AnOpenHoleGainsHairAndCollectionTakesFromItsCurrentAmount()
        {
            var hole = _session.BossHair.Piles.Single();
            Run(1);
            Assert.AreEqual(12, hole.RemainingHair, 1e-9);
            Assert.AreEqual(1.2, hole.RemainingFraction, 1e-9);
            Assert.AreEqual(12, _session.BossHair.Remove(hole.Id, 100), 1e-9);
            Assert.IsFalse(_session.BossHair.Contains(hole.Id));
        }

        [Test]
        public void AHoleThatReachesTheOverflowBecomesAMound()
        {
            var hole = _session.BossHair.Piles.Single();
            Run(14.875);
            Assert.IsTrue(_session.BossHair.Contains(hole.Id));
            Run(0.125);
            Assert.IsFalse(_session.BossHair.Contains(hole.Id));
            CollectionAssert.Contains(_events.Of<BossPileCleared>(), new BossPileCleared(hole.Id));
            var mound = _session.BossHair.Piles.Single(p => p.Kind == BossPileKind.MOUND);
            Assert.AreEqual(hole.Center, mound.Center);
            Assert.AreEqual(40, mound.InitialHair);
            Assert.AreEqual(1.4, mound.RadiusMeters);
            Assert.IsTrue(mound.IsBlocking);
            Run(10);
            Assert.AreEqual(40, mound.RemainingHair, "a mound does not grow");
        }

        [Test]
        public void GoldieBoundsToEachHoleAndDigs()
        {
            var hole = _session.BossHair.Piles.Single();
            Run(2.5);
            Assert.AreEqual(GoldieAction.DIG, _session.Boss.Goldie.Action);
            Assert.AreEqual(0, Flat(_session.Boss.Goldie.Position, hole.Center), 1e-4);
            Run(0.5);
            Assert.AreEqual(GoldieAction.BOUND, _session.Boss.Goldie.Action);
        }

        [Test]
        public void ThePhaseIsWonWhenEveryHoleOpenedAndEveryPileIsCleared()
        {
            Run(6.875, ClearHoles);
            Assert.AreEqual(BossStep.DIG, _session.Boss.Step, "a hole is still to open");
            Run(2.25, ClearHoles);
            Assert.AreEqual(BossStep.RAGE, _session.Boss.Step);
            CollectionAssert.AreEqual(new[] { new BossPhaseWon(2) }, _events.Of<BossPhaseWon>());
        }

        [Test]
        public void ThePhaseIsLostAtItsTimeLimit()
        {
            var lost = new EventRecorder(_session.Events).Track<BossAttemptLost>();
            Run(59.875);
            Assert.AreEqual(BossStep.DIG, _session.Boss.Step);
            Run(0.125);
            CollectionAssert.AreEqual(new[] { new BossAttemptLost(2) }, lost.Recorded);
            CollectionAssert.IsEmpty(_session.BossHair.Piles);
        }
    }
}
