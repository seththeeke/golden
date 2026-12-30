using System;
using Golden.Core.Shell;
using NUnit.Framework;

namespace Golden.Core.Tests.Shell
{
    public sealed class StrideCounterTests
    {
        [Test]
        public void AStrideCompletesAcrossTwoAdvances()
        {
            var counter = new StrideCounter(1.6);
            Assert.AreEqual(0, counter.Advance(1.5));
            Assert.AreEqual(1, counter.Advance(0.2));
        }

        [Test]
        public void OneLongAdvanceGivesSeveralSteps()
        {
            Assert.AreEqual(2, new StrideCounter(1.6).Advance(3.3));
        }

        [Test]
        public void TheRemainderCarriesToTheNextAdvance()
        {
            var counter = new StrideCounter(1.6);
            Assert.AreEqual(2, counter.Advance(3.3));
            Assert.AreEqual(0, counter.Advance(1.4));
            Assert.AreEqual(1, counter.Advance(0.2));
        }

        [Test]
        public void ResetClearsTheDistance()
        {
            var counter = new StrideCounter(1.6);
            counter.Advance(1.5);
            counter.Reset();
            Assert.AreEqual(0, counter.Advance(0.2));
            Assert.AreEqual(1, counter.Advance(1.5));
        }

        [Test]
        public void ZeroAddsNothing()
        {
            Assert.AreEqual(0, new StrideCounter(1.6).Advance(0));
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ABadDistanceThrows(double meters)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideCounter(1.6).Advance(meters));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ABadStrideThrows(double stride)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideCounter(stride));
        }

        [Test]
        public void TheEventsCarryTheirValues()
        {
            Assert.AreEqual(1.25, new PlayerLanded(1.25).FallMeters);
            Assert.AreEqual(new PlayerStepped(), new PlayerStepped());
            Assert.AreEqual(new PlayerJumped(), new PlayerJumped());
            var toggled = new PanelToggled("pantry", true);
            Assert.AreEqual("pantry", toggled.Panel);
            Assert.IsTrue(toggled.IsOpen);
        }
    }
}
