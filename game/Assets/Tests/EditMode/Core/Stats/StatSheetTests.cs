using Golden.Core.Stats;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Stats
{
    public sealed class StatSheetTests
    {
        private sealed class Modifier : IStatModifierSource
        {
            private readonly StatId _stat;
            private readonly double _percent;
            private readonly double _flat;

            public Modifier(StatId stat, double percent, double flat)
            {
                _stat = stat;
                _percent = percent;
                _flat = flat;
            }

            public void Accumulate(StatId stat, ref double percentSum, ref double flatSum)
            {
                if (stat != _stat)
                {
                    return;
                }

                percentSum += _percent;
                flatSum += _flat;
            }
        }

        [Test]
        public void NoSourcesReturnsBase()
        {
            var sheet = new StatSheet(TestDefinitions.Player());
            Assert.AreEqual(3.0, sheet.Effective(StatId.COLLECTION_RATE, 3.0));
            Assert.AreEqual(4.5, sheet.MoveSpeedMetersPerSecond);
        }

        [Test]
        public void SumsPercentAndFlatFromEverySource()
        {
            var sheet = new StatSheet(TestDefinitions.Player());
            sheet.AddSource(new Modifier(StatId.COLLECTION_RATE, 0.25, 1));
            sheet.AddSource(new Modifier(StatId.COLLECTION_RATE, 0.25, 0.5));
            sheet.AddSource(new Modifier(StatId.MOVE_SPEED, 1, 0));
            Assert.AreEqual((2 * 1.5) + 1.5, sheet.Effective(StatId.COLLECTION_RATE, 2), 1e-9);
            Assert.AreEqual(9.0, sheet.MoveSpeedMetersPerSecond, 1e-9);
        }

        [Test]
        public void ClampsAtZero()
        {
            var sheet = new StatSheet(TestDefinitions.Player());
            sheet.AddSource(new Modifier(StatId.COLLECTION_RANGE, -0.5, -10));
            Assert.AreEqual(0, sheet.Effective(StatId.COLLECTION_RANGE, 2));
        }
    }
}
