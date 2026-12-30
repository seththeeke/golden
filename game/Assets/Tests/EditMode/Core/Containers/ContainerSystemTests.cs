using System;
using System.Collections.Generic;
using Golden.Core.Containers;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Containers
{
    public sealed class ContainerSystemTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private ContainerSystem Container => _session.Container;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<ContainerChanged>();
        }

        [Test]
        public void NewGameCarriesAnEmptySmallBag()
        {
            Assert.AreEqual("small-bag", Container.Current.Id.Value);
            Assert.AreEqual(0, Container.ContentsHair);
            Assert.AreEqual(100, Container.CapacityHair);
            Assert.AreEqual(100, Container.SpaceHair);
            Assert.AreEqual(0, Container.FillFraction);
        }

        [Test]
        public void AddAcceptsUpToSpace()
        {
            Assert.AreEqual(60, Container.Add(60));
            Assert.AreEqual(40, Container.Add(60));
            Assert.AreEqual(0, Container.Add(5));
            Assert.AreEqual(1, Container.FillFraction);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidAddThrows(double amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Container.Add(amount));
        }

        [Test]
        public void EmptyReturnsTheContents()
        {
            Container.Add(37.5);
            Assert.AreEqual(37.5, Container.Empty());
            Assert.AreEqual(0, Container.ContentsHair);
            Assert.AreEqual(0, Container.Empty());
        }

        [Test]
        public void ReplaceKeepsContentsAndClampsToASmallerCapacity()
        {
            Container.Replace(new ContainerId("laundry-sack"));
            Container.Add(300);
            Container.Replace(new ContainerId("small-bag"));
            Assert.AreEqual(100, Container.ContentsHair);
            Container.Replace(new ContainerId("laundry-sack"));
            Assert.AreEqual(100, Container.ContentsHair);
            Assert.AreEqual(500, Container.CapacityHair);
        }

        [Test]
        public void ReplaceWithAnUnknownIdThrows()
        {
            Assert.Throws<KeyNotFoundException>(() => Container.Replace(new ContainerId("bucket")));
        }

        [Test]
        public void ContainerChangedOnEachChangeAndNoneForNothing()
        {
            Container.Add(0);
            Container.Empty();
            Container.Replace(new ContainerId("small-bag"));
            CollectionAssert.IsEmpty(_events.Recorded);
            Container.Add(25);
            Container.DevFill();
            Container.Empty();
            CollectionAssert.AreEqual(
                new object[]
                {
                    new ContainerChanged(new ContainerId("small-bag"), 25, 100, 0.25),
                    new ContainerChanged(new ContainerId("small-bag"), 100, 100, 1),
                    new ContainerChanged(new ContainerId("small-bag"), 0, 100, 0),
                },
                _events.Recorded);
        }
    }
}
