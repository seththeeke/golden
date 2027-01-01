using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.7: waves of hairballs land as blocking mounds.</summary>
    public sealed class BossStormTests
    {
        private readonly List<(double Seconds, HairballLaunched Ball)> _launched = new List<(double, HairballLaunched)>();
        private GameSession _session = null!;
        private EventRecorder _events = null!;
        private double _seconds;

        private static Vector3 Center => TestDefinitions.ArenaCenter;

        /// <summary>The playground's storm: five waves of 15 hairballs 20 s apart over 150 s.</summary>
        private static GameDefinition PlaygroundStorm(Func<BossStormDefinition, BossStormDefinition>? change = null) => With(boss => boss with
        {
            Storm = (change ?? (s => s))(boss.Storm with { TimeLimitSeconds = 150, WaveCount = 5, WaveIntervalSeconds = 20, HairballsPerWave = 15, LaunchSpreadSeconds = 2 }),
        });

        private void Start(GameSession session, Vector3 player, Vector3 velocity)
        {
            _session = session;
            _launched.Clear();
            _seconds = 0;
            _events = new EventRecorder(session.Events).Track<HairballLanded>().Track<PlayerSplatted>().Track<BossPhaseWon>();
            session.Events.Subscribe<HairballLaunched>(e => _launched.Add((_seconds, e)));
            session.Boss.SetPlayer(player, velocity);
            session.Boss.DevBegin(3);
            WaitThroughStep(session);
            Assert.AreEqual(BossStep.STORM, session.Boss.Step);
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
        public void FiveWavesOfFifteenHairballsTwentySecondsApart()
        {
            Start(NewSession(PlaygroundStorm()), Center + new Vector3(15, 0, 0), Vector3.Zero);
            var waves = new List<int>();
            for (var i = 0; i < 5; i++)
            {
                waves.Add(_session.Boss.WavesLaunched);
                Run(20);
            }

            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, waves);
            Assert.AreEqual(75, _launched.Count);
            CollectionAssert.AreEqual(Enumerable.Range(1, 75).ToArray(), _launched.Select(l => l.Ball.Id).ToArray());
            for (var wave = 0; wave < 5; wave++)
            {
                var times = _launched.Skip(wave * 15).Take(15).Select(l => l.Seconds).ToArray();
                Assert.AreEqual(wave * 20.0, times[0], 1e-9);
                Assert.LessOrEqual(times.Last(), (wave * 20) + 2);
            }

            Assert.IsTrue(_launched.All(l => l.Ball.FlightSeconds == 0.8));
            Assert.AreEqual(75, _events.Of<HairballLanded>().Count);
        }

        [Test]
        public void AimedHairballsLeadThePlayer()
        {
            var player = Center + new Vector3(12, 0, 0);
            var velocity = new Vector3(3, 0, 1);
            Start(NewSession(PlaygroundStorm()), player, velocity);
            Run(2);
            var lead = player + velocity;
            var wave = _launched.Take(15).ToList();
            foreach (var (_, ball) in wave.Take(8))
            {
                Assert.LessOrEqual(Flat(ball.To, lead), 2.5 + 1e-4);
            }

            Assert.IsTrue(wave.Skip(8).Any(l => Flat(l.Ball.To, lead) > 2.5), "the rest fall at random");
        }

        [Test]
        public void AimedHairballsFollowTheLastReportedPosition()
        {
            Start(NewSession(PlaygroundStorm()), Center + new Vector3(12, 0, 0), Vector3.Zero);
            Run(19);
            var moved = Center + new Vector3(-12, 0, 0);
            _session.Boss.SetPlayer(moved, Vector3.Zero);
            Run(1);
            Assert.LessOrEqual(Flat(_launched[15].Ball.To, moved), 2.5 + 1e-4);
        }

        [TestCase(6.0)]
        [TestCase(1.0)]
        public void EveryTargetLiesOutsideTheCloudAndTheBedWithinTheStormRadius(double cloud)
        {
            var game = PlaygroundStorm(s => s with { StormRadiusMeters = 10 });
            game = game with { Level = game.Level with { Boss = game.Level.Boss! with { CloudRadiusMeters = cloud } } };
            Start(NewSession(game), Center, Vector3.Zero);
            Run(100);
            Assert.AreEqual(75, _launched.Count);
            foreach (var (_, ball) in _launched)
            {
                var to = ball.To;
                Assert.AreEqual(-200, to.Y);
                Assert.GreaterOrEqual(Flat(to, Center), cloud - 1e-4);
                Assert.LessOrEqual(Flat(to, Center), 10 + 1e-4);
                var insideBed = Math.Abs(to.X - Center.X) < 4 - 1e-4 && Math.Abs(to.Z - Center.Z) < 3 - 1e-4;
                Assert.IsFalse(insideBed, to.ToString());
            }
        }

        [Test]
        public void AHairballLandsAsAMoundAfterItsFlight()
        {
            Start(NewSession(), Center + new Vector3(15, 0, 0), Vector3.Zero);
            var first = _launched[0].Ball;
            Assert.AreEqual(Center, first.From);
            Run(0.75);
            CollectionAssert.IsEmpty(_events.Of<HairballLanded>());
            Run(0.125);
            var landed = _events.Of<HairballLanded>()[0];
            Assert.AreEqual(first.Id, landed.Id);
            var mound = _session.BossHair.Piles.Single(p => p.Id == landed.Mound);
            Assert.AreEqual(BossPileKind.MOUND, mound.Kind);
            Assert.AreEqual(14, mound.InitialHair);
            Assert.AreEqual(0.9, mound.RadiusMeters);
            Assert.AreEqual(first.To, mound.Center);
            Assert.IsTrue(mound.IsBlocking);
        }

        [Test]
        public void MoundsStayAcrossWavesAndThePhaseIsWonWhenTheLastWaveLandedAndEveryPileIsCleared()
        {
            Start(NewSession(), Center + new Vector3(15, 0, 0), Vector3.Zero);
            Run(5);
            Assert.AreEqual(4, _session.BossHair.Piles.Count);
            Run(2);
            Assert.AreEqual(8, _session.BossHair.Piles.Count);
            Assert.AreEqual(BossStep.STORM, _session.Boss.Step);
            ClearPiles(_session);
            Run(Step);
            Assert.AreEqual(BossStep.CONCEDE, _session.Boss.Step);
            CollectionAssert.AreEqual(new[] { new BossPhaseWon(3) }, _events.Of<BossPhaseWon>());
        }

        [Test]
        public void ClearingBeforeTheLastWaveLandsDoesNotWin()
        {
            Start(NewSession(), Center + new Vector3(15, 0, 0), Vector3.Zero);
            Run(5.5, () => ClearPiles(_session));
            Assert.AreEqual(BossStep.STORM, _session.Boss.Step);
        }

        [Test]
        public void AHitPublishesPlayerSplattedAndChangesNothingElse()
        {
            var player = Center + new Vector3(15, 0, 0);
            Start(NewSession(With(boss => boss with { Storm = boss.Storm with { AimJitterMeters = 0.01, LeadSeconds = 0.01 } })), player, Vector3.Zero);
            var lifetime = _session.State.Lifetime.BossHairCollected;
            var attempts = _session.State.Boss.Attempts;
            var timer = _session.Boss.TimeRemainingSeconds;
            Run(1.25);
            Assert.AreEqual(2, _events.Of<PlayerSplatted>().Count, "the two aimed hairballs of the first wave");
            Assert.AreEqual(BossStep.STORM, _session.Boss.Step);
            Assert.AreEqual(timer - 1.25, _session.Boss.TimeRemainingSeconds, 1e-9);
            Assert.AreEqual(lifetime, _session.State.Lifetime.BossHairCollected);
            Assert.AreEqual(attempts, _session.State.Boss.Attempts);
            Assert.AreEqual(0, _session.Container.ContentsHair);
        }

        [Test]
        public void GoldieStandsAtTheCenterAtHerStormSizeFacingThePlayer()
        {
            var player = Center + new Vector3(15, 0, 0);
            Start(NewSession(), player, Vector3.Zero);
            Assert.AreEqual(GoldieAction.HURL, _session.Boss.Goldie.Action);
            Assert.AreEqual(6, _session.Boss.Goldie.Scale);
            Assert.AreEqual(Center, _session.Boss.Goldie.Position);
            Assert.AreEqual(Math.PI / 2, _session.Boss.Goldie.FacingRadians, 1e-6);
            Run(2);
            Assert.AreEqual(GoldieAction.LOOK, _session.Boss.Goldie.Action);
        }

        [Test]
        public void ThePhaseIsLostAtItsTimeLimit()
        {
            Start(NewSession(), Center + new Vector3(15, 0, 0), Vector3.Zero);
            var lost = new EventRecorder(_session.Events).Track<BossAttemptLost>();
            Run(60);
            CollectionAssert.AreEqual(new[] { new BossAttemptLost(3) }, lost.Recorded);
            Assert.AreEqual(BossStep.IDLE, _session.Boss.Step);
        }
    }
}
