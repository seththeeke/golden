using System.Linq;
using Golden.Core.Containers;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Containers
{
    public sealed class ContainerThresholdTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<ContainerThresholdReached>();
        }

        private double[] Reached() => _events.Of<ContainerThresholdReached>().Select(e => e.Threshold).ToArray();

        [Test]
        public void Adding80PublishesThreeQuarters()
        {
            _session.Container.Add(80);
            CollectionAssert.AreEqual(new[] { 0.75 }, Reached());
        }

        [Test]
        public void FillingAnEmptyBagPublishesAllThreeInOrder()
        {
            _session.Container.Add(100);
            CollectionAssert.AreEqual(new[] { 0.75, 0.90, 1.00 }, Reached());
        }

        [Test]
        public void NoRepeatWhileAbove()
        {
            _session.Container.Add(80);
            _session.Container.Add(5);
            CollectionAssert.AreEqual(new[] { 0.75 }, Reached());
        }

        [Test]
        public void EmptyRearmsAllThree()
        {
            _session.Container.Add(100);
            _session.Container.Empty();
            _events.Clear();
            _session.Container.Add(100);
            CollectionAssert.AreEqual(new[] { 0.75, 0.90, 1.00 }, Reached());
        }

        [Test]
        public void ConstructionWith95ContentsArmsOnlyFull()
        {
            _session.Container.Add(95);
            var reloaded = new ContainerSystem(_session.Definition, _session.State, _session.Events);
            _events.Clear();
            reloaded.Add(5);
            CollectionAssert.AreEqual(new[] { 1.00 }, Reached());
        }

        [Test]
        public void ReplaceWithALargerContainerRearmsThresholdsAboveTheFill()
        {
            _session.Container.Add(100);
            _session.Container.Replace(new ContainerId("laundry-sack"));
            _events.Clear();
            _session.Container.Add(400);
            CollectionAssert.AreEqual(new[] { 0.75, 0.90, 1.00 }, Reached());
        }
    }
}
