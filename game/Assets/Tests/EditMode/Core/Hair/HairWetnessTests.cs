using System;
using Golden.Core.Hair;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    /// <summary>docs/specs/30-room-hair.md rule 3.12.1: a heap's wetness by the water.</summary>
    public sealed class HairWetnessTests
    {
        private const double Reach = 1.5;

        [Test]
        public void AHeapThatReachesTheWaterIsSoaked()
        {
            Assert.AreEqual(1.0, HairWetness.Of(0.5, 0.5, 0.2, 0, 4, 0, 2, Reach), 1e-12, "a heap over the water");
            Assert.AreEqual(1.0, HairWetness.Of(-1.0, 1.0, 1.2, 0, 4, 0, 2, Reach), 1e-12, "a heap lapping over the edge");
            Assert.AreEqual(1.0, HairWetness.Of(-1.0, 1.0, 1.0, 0, 4, 0, 2, Reach), 1e-12, "a heap touching the edge");
        }

        [Test]
        public void WetnessFallsWithTheDistanceFromTheHeapsEdgeToTheWater()
        {
            Assert.AreEqual(0.5, HairWetness.Of(-1.75, 1.0, 1.0, 0, 4, 0, 2, Reach), 1e-12, "three quarters of a meter west");
            Assert.AreEqual(0.5, HairWetness.Of(5.75, 1.0, 1.0, 0, 4, 0, 2, Reach), 1e-12, "three quarters of a meter east");
            Assert.AreEqual(0.5, HairWetness.Of(2.0, 3.75, 1.0, 0, 4, 0, 2, Reach), 1e-12, "three quarters of a meter north");
            var corner = HairWetness.Of(-Math.Sqrt(2), -Math.Sqrt(2), 1.0, 0, 4, 0, 2, Reach);
            Assert.AreEqual(1.0 - (1.0 / Reach), corner, 1e-9, "off a corner, two meters from it");
        }

        [Test]
        public void AHeapPastTheReachIsDry()
        {
            Assert.AreEqual(0.0, HairWetness.Of(-3.0, 1.0, 0.5, 0, 4, 0, 2, Reach), 1e-12);
            Assert.AreEqual(0.0, HairWetness.Of(20.0, 20.0, 1.0, 0, 4, 0, 2, Reach), 1e-12);
        }

        [Test]
        public void AReachThatIsNotPositiveIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HairWetness.Of(0, 0, 1, 0, 4, 0, 2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HairWetness.Of(0, 0, 1, 0, 4, 0, 2, -1));
        }
    }
}
