using System;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using NUnit.Framework;

namespace Golden.Core.Tests.Services
{
    public sealed class FakeServiceTests
    {
        private static readonly DateTimeOffset _start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        [Test]
        public void FixedClockSetsAndAdvances()
        {
            var clock = new FixedClock(_start);
            Assert.AreEqual(_start, clock.UtcNow);
            clock.Advance(TimeSpan.FromSeconds(90));
            Assert.AreEqual(_start.AddSeconds(90), clock.UtcNow);
            clock.Set(_start.AddDays(2));
            Assert.AreEqual(_start.AddDays(2), clock.UtcNow);
            Assert.AreEqual(ServiceStatus.Available("FixedClock"), clock.Status);
        }

        [Test]
        public void RecordingLogRecordsEveryCall()
        {
            var log = new RecordingGameLog();
            log.Info("A", "one");
            log.Warn("B", "two");
            log.Error("C", "three");
            Assert.AreEqual(new[]
            {
                new LogEntry(LogLevel.INFO, "A", "one"),
                new LogEntry(LogLevel.WARN, "B", "two"),
                new LogEntry(LogLevel.ERROR, "C", "three"),
            }, log.Entries);
            Assert.AreEqual(ServiceStatus.Available("RecordingGameLog"), log.Status);
        }

        [Test]
        public void ServiceStatusFactories()
        {
            Assert.AreEqual(new ServiceStatus(true, "x"), ServiceStatus.Available("x"));
            Assert.AreEqual(new ServiceStatus(false, "y"), ServiceStatus.Unavailable("y"));
        }
    }
}
