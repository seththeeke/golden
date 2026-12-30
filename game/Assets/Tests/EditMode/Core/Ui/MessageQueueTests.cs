using System;
using System.Linq;
using Golden.Core.Ui;
using NUnit.Framework;

namespace Golden.Core.Tests.Ui
{
    /// <summary>docs/specs/10-hud-and-devtools.md rule 3.1.5.</summary>
    public sealed class MessageQueueTests
    {
        private static string[] Texts(MessageQueue queue) => queue.Messages.Select(m => m.Text).ToArray();

        [Test]
        public void AddsUpToTheMaximumAndDropsTheOldest()
        {
            var queue = new MessageQueue(3, 3.0);
            queue.Add("one", 0.0);
            queue.Add("two", 0.1);
            queue.Add("three", 0.2);
            CollectionAssert.AreEqual(new[] { "one", "two", "three" }, Texts(queue));

            queue.Add("four", 0.3);
            CollectionAssert.AreEqual(new[] { "two", "three", "four" }, Texts(queue));
        }

        [Test]
        public void ARepeatRefreshesInsteadOfStacking()
        {
            var queue = new MessageQueue(3, 3.0);
            queue.Add("one", 0.0);
            queue.Add("two", 1.0);
            queue.Add("one", 2.0);

            CollectionAssert.AreEqual(new[] { "one", "two" }, Texts(queue));
            Assert.AreEqual(5.0, queue.Messages[0].ExpiresAtSeconds, 1e-9);
            Assert.AreEqual(4.0, queue.Messages[1].ExpiresAtSeconds, 1e-9);
        }

        [Test]
        public void PruneRemovesExpiredMessagesOnly()
        {
            var queue = new MessageQueue(3, 3.0);
            queue.Add("one", 0.0);
            queue.Add("two", 1.0);
            queue.Add("three", 2.0);

            queue.Prune(4.5);

            CollectionAssert.AreEqual(new[] { "three" }, Texts(queue));
        }

        [Test]
        public void AMessageExpiresAtExactlyMessageSeconds()
        {
            var queue = new MessageQueue(3, 3.0);
            queue.Add("one", 1.0);

            queue.Prune(3.999);
            Assert.AreEqual(1, queue.Messages.Count);

            queue.Prune(4.0);
            Assert.AreEqual(0, queue.Messages.Count);
        }

        [Test]
        public void AMessageExpiresMessageSecondsAfterItsLastAdd()
        {
            var queue = new MessageQueue(3, 3.0);
            queue.Add("one", 0.0);
            queue.Add("one", 2.0);

            queue.Prune(4.0);
            Assert.AreEqual(1, queue.Messages.Count);

            queue.Prune(5.0);
            Assert.AreEqual(0, queue.Messages.Count);
        }

        [Test]
        public void InvalidArgumentsThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MessageQueue(0, 3.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MessageQueue(3, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MessageQueue(3, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MessageQueue(3, double.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => new MessageQueue(3, 3.0).Add(null!, 0.0));
        }
    }
}
