using System;
using Golden.Core.Services;
using NUnit.Framework;

namespace Golden.Core.Tests.Services
{
    public sealed class SeededRandomTests
    {
        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            for (var i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.Next(int.MinValue, int.MaxValue), b.Next(int.MinValue, int.MaxValue));
            }
        }

        [Test]
        public void KnownFirstValueFromSplitMix64()
        {
            // SplitMix64 with seed 0 starts 0xE220A8397B1DCDAF; NextDouble takes its top 53 bits.
            Assert.AreEqual((0xE220A8397B1DCDAFUL >> 11) / (double)(1UL << 53), new SeededRandom(0).NextDouble());
        }

        [Test]
        public void NextStaysInRange()
        {
            var random = new SeededRandom(3);
            for (var i = 0; i < 1000; i++)
            {
                var value = random.Next(-5, 5);
                Assert.That(value, Is.InRange(-5, 4));
            }

            Assert.AreEqual(7, random.Next(7, 8));
        }

        [Test]
        public void NextRejectsEmptyRange()
        {
            var random = new SeededRandom(3);
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(5, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(6, 5));
        }

        [Test]
        public void NextDoubleIsInUnitInterval()
        {
            var random = new SeededRandom(9);
            for (var i = 0; i < 1000; i++)
            {
                Assert.That(random.NextDouble(), Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
            }
        }

        [Test]
        public void NextGuidIsVersion4()
        {
            var random = new SeededRandom(11);
            for (var i = 0; i < 50; i++)
            {
                var text = random.NextGuid().ToString("D");
                Assert.AreEqual('4', text[14]);
                StringAssert.Contains(text[19].ToString(), "89ab");
            }
        }

        [Test]
        public void ReportsAvailable()
        {
            Assert.AreEqual(ServiceStatus.Available("SeededRandom"), new SeededRandom(1).Status);
        }
    }
}
