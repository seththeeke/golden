using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.5: Goldie runs routes, drops clumps, then pants by the bed.</summary>
    public sealed class BossRunTests
    {
        private readonly List<(double Seconds, BossPileAdded Pile, Vector3 Goldie)> _drops = new List<(double, BossPileAdded, Vector3)>();
        private GameSession _session = null!;
        private double _seconds;

        private void Start(GameSession session)
        {
            _session = session;
            _drops.Clear();
            _seconds = 0;
            session.Events.Subscribe<BossPileAdded>(e => _drops.Add((_seconds, e, session.Boss.Goldie.Position)));
            session.Boss.SetPlayer(BesideBed, Vector3.Zero);
            session.Boss.DevBegin(1);
        }

        private void Run(double seconds)
        {
            var ticks = (int)Math.Round(seconds / Step);
            for (var i = 0; i < ticks; i++)
            {
                _seconds += Step;
                _session.Tick(Step);
            }
        }

        /// <summary>Three rings around the arena's center, 8, 16 and 24 m across in radius, of 16 points each.</summary>
        private static IReadOnlyList<IReadOnlyList<Vector3>> Rings() =>
            new[] { 8.0, 16.0, 24.0 }.Select(radius => (IReadOnlyList<Vector3>)Enumerable.Range(0, 16)
                .Select(i => TestDefinitions.ArenaCenter + new Vector3((float)(radius * Math.Sin(Math.PI * i / 8)), 0, (float)(radius * Math.Cos(Math.PI * i / 8))))
                .ToList()).ToList();

        private static int Ring(Vector3 position)
        {
            var distance = Flat(position, TestDefinitions.ArenaCenter);
            return (int)Math.Round(distance / 8) - 1;
        }

        [Test]
        public void EightClumpsFallOverFourSecondsAtGoldiesPosition()
        {
            Start(NewSession());
            Run(10);
            Assert.AreEqual(8, _drops.Count);
            CollectionAssert.AreEqual(new[] { 0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5 }, _drops.Select(d => d.Seconds).ToArray());
            foreach (var (_, pile, goldie) in _drops)
            {
                Assert.AreEqual(BossPileKind.CLUMP, pile.Kind);
                Assert.AreEqual(6, pile.Hair);
                Assert.AreEqual(0.4, pile.RadiusMeters);
                Assert.AreEqual(goldie, pile.Center);
                Assert.AreEqual(-200, pile.Center.Y);
            }

            Assert.AreEqual(8, _session.BossHair.Piles.Count);
        }

        [Test]
        public void FortyClumpsFallOverThirtySecondsWithThePlaygroundValues()
        {
            Start(NewSession(With(boss => boss with { Run = boss.Run with { TimeLimitSeconds = 90, ClumpCount = 40, DropSeconds = 30, RouteChangeSeconds = 6 } })));
            Run(40);
            Assert.AreEqual(40, _drops.Count);
            Assert.AreEqual(0, _drops[0].Seconds);
            Assert.AreEqual(29.25, _drops[39].Seconds);
            Assert.IsTrue(_drops.Zip(_drops.Skip(1), (a, b) => b.Seconds - a.Seconds).All(gap => Math.Abs(gap - 0.75) < 1e-9));
        }

        [Test]
        public void GoldieRunsAtHerSpeedAlongTheRoute()
        {
            Start(NewSession());
            var before = _session.Boss.Goldie.Position;
            Run(0.125);
            var moved = Flat(before, _session.Boss.Goldie.Position);
            Assert.LessOrEqual(moved, 9 * 0.125 + 1e-4);
            Assert.AreEqual(GoldieAction.RUN, _session.Boss.Goldie.Action);
            Assert.AreEqual(1, _session.Boss.Goldie.Scale);
        }

        [Test]
        public void TheRouteChangesEveryIntervalToAnotherRoute()
        {
            Start(NewSession(With(boss => boss with { Run = boss.Run with { Routes = Rings(), RouteChangeSeconds = 4, DropSeconds = 200, ClumpCount = 2 } })));
            var rings = new List<int>();
            Run(3.875);
            for (var i = 0; i < 10; i++)
            {
                rings.Add(Ring(_session.Boss.Goldie.Position));
                Run(4);
            }

            Assert.IsTrue(rings.All(ring => ring >= 0 && ring <= 2), string.Join(", ", rings));
            for (var i = 1; i < rings.Count; i++)
            {
                Assert.AreNotEqual(rings[i - 1], rings[i], $"change {i}");
            }
        }

        [Test]
        public void TheRunIsTheSameForTheSameSeed()
        {
            Start(NewSession());
            Run(3);
            var first = _session.Boss.Goldie.Position;
            Start(NewSession());
            Run(3);
            Assert.AreEqual(first, _session.Boss.Goldie.Position);
        }

        [Test]
        public void AfterTheLastDropGoldiePantsAtTheBedsNearestEdge()
        {
            Start(NewSession());
            Run(3.5);
            Assert.AreEqual(8, _drops.Count);
            Run(10);
            var goldie = _session.Boss.Goldie;
            Assert.AreEqual(GoldieAction.PANT, goldie.Action);
            Assert.AreEqual(0, BedDistance(goldie.Position), 1e-4);
            var center = Battle.BedCenter;
            var onEdge = Math.Abs(Math.Abs(goldie.Position.X - center.X) - 4) < 1e-4 || Math.Abs(Math.Abs(goldie.Position.Z - center.Z) - 3) < 1e-4;
            Assert.IsTrue(onEdge, goldie.Position.ToString());
            var at = goldie.Position;
            Run(5);
            Assert.AreEqual(at, _session.Boss.Goldie.Position);
            Assert.AreEqual(Math.Atan2(BesideBed.X - at.X, BesideBed.Z - at.Z), _session.Boss.Goldie.FacingRadians, 1e-6, "she faces the player");
        }

        [Test]
        public void GoldieOnTheBedRunsToItsNearestEdge()
        {
            foreach (var offset in new[] { new Vector3(3.5f, 0, 0), new Vector3(-3.5f, 0, 0), new Vector3(0, 0, 2.5f), new Vector3(0, 0, -2.5f) })
            {
                var route = new[] { offset, offset, offset }.Select(p => TestDefinitions.ArenaCenter + p).ToList();
                Start(NewSession(With(boss => boss with { Run = boss.Run with { Routes = new[] { route }, DropSeconds = 10, ClumpCount = 2 } })));
                Run(8);
                var position = _session.Boss.Goldie.Position - TestDefinitions.ArenaCenter;
                var expected = new Vector3(Math.Sign(offset.X) * 4, 0, Math.Sign(offset.Z) * 3);
                Assert.AreEqual(expected.X != 0 ? expected.X : offset.X, position.X, 1e-4, offset.ToString());
                Assert.AreEqual(expected.Z != 0 ? expected.Z : offset.Z, position.Z, 1e-4, offset.ToString());
            }
        }

        [Test]
        public void ASingleRouteNeverChanges()
        {
            var only = Rings().Take(1).ToList();
            Start(NewSession(With(boss => boss with { Run = boss.Run with { Routes = only, RouteChangeSeconds = 1, DropSeconds = 50, ClumpCount = 2 } })));
            Run(10);
            Assert.AreEqual(0, Ring(_session.Boss.Goldie.Position));
        }

        [Test]
        public void ARouteOfOnePlaceKeepsGoldieThere()
        {
            var spot = TestDefinitions.ArenaCenter + new Vector3(10, 0, 0);
            var route = new[] { spot, spot, spot };
            Start(NewSession(With(boss => boss with { Run = boss.Run with { Routes = new[] { route }, DropSeconds = 50, ClumpCount = 2 } })));
            Run(5);
            Assert.AreEqual(spot, _session.Boss.Goldie.Position);
        }
    }
}
