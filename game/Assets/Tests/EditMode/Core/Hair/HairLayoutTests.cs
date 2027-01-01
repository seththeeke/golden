using System;
using System.Linq;
using Golden.Core.Hair;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    /// <summary>docs/specs/23-house-graybox.md rule 3.21.2: a room's hair layout from its plan.</summary>
    public sealed class HairLayoutTests
    {
        private static HairLayoutPlan Plan(double baseFill = 0.42, HairShore? shore = null, HairDeepening? deepening = null, HairTaper[]? tapers = null, HairLane[]? lanes = null, HairGate[]? gates = null, double spacing = 2.0) =>
            new HairLayoutPlan(
                "room-heap-",
                -10,
                10,
                -8,
                8,
                spacing,
                7,
                72,
                baseFill,
                shore,
                deepening,
                tapers ?? Array.Empty<HairTaper>(),
                lanes ?? Array.Empty<HairLane>(),
                gates ?? Array.Empty<HairGate>());

        [Test]
        public void TheFillIsTheBaseAwayFromTheShoreAndFullPastIt()
        {
            var plan = Plan(shore: new HairShore(1, 0, 0, 4, 0, 6));
            Assert.AreEqual(0.42, HairLayout.Fill(plan, -5, 0), 1e-9);
            Assert.AreEqual(1.0, HairLayout.Fill(plan, 6, 0), 1e-9);
            var middle = HairLayout.Fill(plan, 2, 0);
            Assert.That(middle, Is.GreaterThan(0.42).And.LessThan(1.0));
        }

        [Test]
        public void TheShoreLineWaves()
        {
            var plan = Plan(shore: new HairShore(1, 0, 0, 4, 1, 8));
            Assert.AreNotEqual(HairLayout.Fill(plan, 2, 2), HairLayout.Fill(plan, 2, -2), "the fill at one distance along the shore is the same at both swings");
        }

        [Test]
        public void ATaperScalesTheFillNearItsPointAndNotPastItsOuterReach()
        {
            var plan = Plan(baseFill: 0.5, tapers: new[] { new HairTaper(0, 0, 1, 5, 0.2) });
            Assert.AreEqual(0.1, HairLayout.Fill(plan, 0.5, 0), 1e-9);
            Assert.AreEqual(0.5, HairLayout.Fill(plan, 6, 0), 1e-9);
        }

        [Test]
        public void TheLaneDistanceIsNegativeInsideAndMeasuresToTheEdge()
        {
            var lane = new HairLane(0, 0, 4, 0, 1);
            Assert.AreEqual(-1.0, HairLayout.LaneDistance(lane, 2, 0), 1e-9);
            Assert.AreEqual(2.0, HairLayout.LaneDistance(lane, 2, 3), 1e-9);
            Assert.AreEqual(2.0, HairLayout.LaneDistance(lane, 7, 0), 1e-9, "past the end it measures from the end");
            Assert.AreEqual(4.0, HairLayout.LaneDistance(new HairLane(1, 1, 1, 1, 1), 1, 6), 1e-9, "a lane of no length is a disc");
        }

        [Test]
        public void ThePlanAlwaysGivesTheSamePiles()
        {
            var plan = Plan(shore: new HairShore(1, 0, 0, 4, 0.7, 6));
            var first = HairLayout.Piles(plan);
            var second = HairLayout.Piles(plan);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void GatesComeFirstAsGivenAndHeapsAreNumberedAfter()
        {
            var gate = new HairGate("room-door", -9, 0, 1.5, 1.6);
            var piles = HairLayout.Piles(Plan(gates: new[] { gate }));
            Assert.AreEqual(new HairLayoutPile("room-door", -9, 0, 1.5, Math.Round(72 * Math.PI * 1.5 * 1.5 * 1.6, MidpointRounding.AwayFromZero)), piles[0]);
            var heaps = piles.Skip(1).ToList();
            Assert.IsNotEmpty(heaps);
            for (var i = 0; i < heaps.Count; i++)
            {
                Assert.AreEqual($"room-heap-{i + 1:00}", heaps[i].Id);
            }
        }

        [Test]
        public void HeapsStayOutOfLanesGatesAndWallsAndAreNeverTiny()
        {
            var lane = new HairLane(-10, -1, 10, -1, 1);
            var gate = new HairGate("room-door", 5, 5, 2, 1);
            var plan = Plan(baseFill: 0.8, lanes: new[] { lane }, gates: new[] { gate });
            foreach (var heap in HairLayout.Piles(plan).Skip(1))
            {
                Assert.GreaterOrEqual(HairLayout.LaneDistance(lane, heap.X, heap.Z), heap.Radius - 1e-9, $"{heap.Id} reaches into the lane");
                Assert.GreaterOrEqual(Math.Sqrt(Math.Pow(heap.X - 5, 2) + Math.Pow(heap.Z - 5, 2)), 2 * HairLayout.GateKeepOut, $"{heap.Id} stands in the gate");
                var wall = new[] { heap.X + 10, 10 - heap.X, heap.Z + 8, 8 - heap.Z }.Min();
                Assert.LessOrEqual(heap.Radius, wall + HairLayout.WallReach + 1e-9, $"{heap.Id} reaches through a wall");
                Assert.GreaterOrEqual(heap.Radius, HairLayout.MinRadius, heap.Id);
                Assert.That(heap.X, Is.InRange(-10.0, 10.0), heap.Id);
                Assert.That(heap.Z, Is.InRange(-8.0, 8.0), heap.Id);
            }
        }

        [Test]
        public void FullFillCoversMoreAndGrowsWiderShallowerHeapsThanLowFill()
        {
            var low = HairLayout.Piles(Plan(baseFill: 0.3));
            var full = HairLayout.Piles(Plan(baseFill: 1.0));
            Assert.Greater(full.Count, low.Count);
            Assert.Greater(full.Average(p => p.Radius), low.Average(p => p.Radius));
            Assert.Less(full.Average(p => p.Hair / (Math.PI * p.Radius * p.Radius)), low.Average(p => p.Hair / (Math.PI * p.Radius * p.Radius)), "hair per square meter");
        }

        [Test]
        public void ADeepeningScalesTheDepthPastItsBandAndLeavesTheRestAlone()
        {
            var deepening = new HairDeepening(1, 0, -2, 0, 2);
            var plan = Plan(baseFill: 0.6, deepening: deepening);
            Assert.AreEqual(1.0, HairLayout.DepthScale(plan, -5, 0), 1e-9);
            Assert.AreEqual(2.0, HairLayout.DepthScale(plan, 3, 0), 1e-9);
            Assert.AreEqual(1.0, HairLayout.DepthScale(Plan(), 3, 0), 1e-9, "no deepening");
            var flat = HairLayout.Piles(Plan(baseFill: 0.6));
            var deep = HairLayout.Piles(plan);
            Assert.AreEqual(flat.Count, deep.Count, "the deepening moves no heap");
            for (var i = 0; i < flat.Count; i++)
            {
                var scale = HairLayout.DepthScale(plan, flat[i].X, flat[i].Z);
                Assert.AreEqual(flat[i].Radius, deep[i].Radius, 1e-9, flat[i].Id);
                // Each side is rounded to whole hair: the flat one before the scale, the deep one after it.
                Assert.AreEqual(flat[i].Hair * scale, deep[i].Hair, (0.5 * scale) + 0.5 + 1e-6, flat[i].Id);
            }
        }

        [Test]
        public void NoFillPlacesOnlyTheGates()
        {
            var piles = HairLayout.Piles(Plan(baseFill: 0.05, gates: new[] { new HairGate("room-door", 0, 0, 1, 1) }));
            Assert.AreEqual(1, piles.Count);
        }
    }
}
