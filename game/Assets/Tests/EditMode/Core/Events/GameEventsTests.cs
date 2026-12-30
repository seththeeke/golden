using System;
using System.Collections.Generic;
using Golden.Core.Events;
using Golden.Core.Services.Fakes;
using NUnit.Framework;

namespace Golden.Core.Tests.Events
{
    public sealed class GameEventsTests
    {
        private sealed class Ping
        {
            public Ping(int n)
            {
                N = n;
            }

            public int N { get; }
        }

        private class Base
        {
        }

        private sealed class Derived : Base
        {
        }

        private RecordingGameLog _log = new RecordingGameLog();
        private GameEvents _events = new GameEvents(new RecordingGameLog());

        [SetUp]
        public void Create()
        {
            _log = new RecordingGameLog();
            _events = new GameEvents(_log);
        }

        [Test]
        public void DeliversInSubscriptionOrder()
        {
            var calls = new List<string>();
            _events.Subscribe<Ping>(p => calls.Add("a" + p.N));
            _events.Subscribe<Ping>(p => calls.Add("b" + p.N));
            _events.Publish(new Ping(1));
            CollectionAssert.AreEqual(new[] { "a1", "b1" }, calls);
        }

        [Test]
        public void DeliversExactTypeOnly()
        {
            var baseCalls = 0;
            _events.Subscribe<Base>(_ => baseCalls++);
            _events.Publish(new Derived());
            _events.Publish(new Ping(0));
            Assert.AreEqual(0, baseCalls);
            _events.Publish(new Base());
            Assert.AreEqual(1, baseCalls);
        }

        [Test]
        public void DisposeRemovesAndTwiceDoesNothing()
        {
            var calls = 0;
            var subscription = _events.Subscribe<Ping>(_ => calls++);
            _events.Subscribe<Ping>(_ => calls += 10);
            subscription.Dispose();
            subscription.Dispose();
            _events.Publish(new Ping(0));
            Assert.AreEqual(10, calls);
        }

        [Test]
        public void ChangesDuringPublishTakeEffectNextPublish()
        {
            var calls = new List<string>();
            IDisposable? second = null;
            _events.Subscribe<Ping>(p =>
            {
                calls.Add("first" + p.N);
                if (p.N == 1)
                {
                    _events.Subscribe<Ping>(q => calls.Add("late" + q.N));
                    second?.Dispose();
                }
            });
            second = _events.Subscribe<Ping>(p => calls.Add("second" + p.N));

            _events.Publish(new Ping(1));
            _events.Publish(new Ping(2));
            CollectionAssert.AreEqual(new[] { "first1", "second1", "first2", "late2" }, calls);
        }

        [Test]
        public void ThrowingHandlerIsLoggedAndNextHandlerRuns()
        {
            var ran = false;
            _events.Subscribe<Ping>(_ => throw new InvalidOperationException("boom"));
            _events.Subscribe<Ping>(_ => ran = true);
            _events.Publish(new Ping(0));
            Assert.IsTrue(ran);
            Assert.AreEqual(new[] { new LogEntry(LogLevel.ERROR, "Events", "Ping handler threw: boom") }, _log.Entries);
        }

        [Test]
        public void PublishWithNoHandlersDoesNothing()
        {
            _events.Publish(new Ping(0));
            var subscription = _events.Subscribe<Ping>(_ => { });
            subscription.Dispose();
            _events.Publish(new Ping(0));
            CollectionAssert.IsEmpty(_log.Entries);
        }
    }
}
