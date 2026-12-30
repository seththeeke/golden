using System;
using Golden.Core.Ui;
using NUnit.Framework;

namespace Golden.Core.Tests.Ui
{
    /// <summary>docs/specs/10-hud-and-devtools.md rule 3.1.4.</summary>
    public sealed class PlaytimeFormatTests
    {
        [TestCase(0.0, "0:00:00")]
        [TestCase(59.9, "0:00:59")]
        [TestCase(60.0, "0:01:00")]
        [TestCase(3599.0, "0:59:59")]
        [TestCase(3600.0, "1:00:00")]
        [TestCase(3725.9, "1:02:05")]
        public void FormatsWholeSecondsRoundedDown(double seconds, string expected)
        {
            Assert.AreEqual(expected, PlaytimeFormat.Format(seconds));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidSecondsThrow(double seconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlaytimeFormat.Format(seconds));
        }
    }
}
