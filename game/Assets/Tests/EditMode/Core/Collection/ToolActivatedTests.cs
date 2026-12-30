using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    public sealed class ToolActivatedTests
    {
        private readonly EquipmentId _tweezers = new EquipmentId("tweezers");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = NewSession(TestDefinitions.Zone("pile", 120));
            _events = new EventRecorder(_session.Events).Track<ToolActivated>();
        }

        [Test]
        public void EveryUseActivatesWhateverTheOutcome()
        {
            _session.Collection.Collect(UseNothing());
            _session.Collection.Collect(Use("pile", 9));
            _session.Collection.Collect(Use("pile"));
            _session.Collection.Collect(Use("pile"));
            _session.Tick(1);
            _session.Container.DevFill();
            _session.Collection.Collect(Use("pile"));
            Assert.AreEqual(5, _events.Of<ToolActivated>().Count);
            Assert.AreEqual(new ToolActivated(_tweezers), _events.Recorded[0]);
        }

        [Test]
        public void PausedUseDoesNotActivate()
        {
            _session.Paused = true;
            _session.Collection.Collect(Use("pile"));
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void AHoldActivatesOncePerPress()
        {
            _session.Loadout.Grant(new EquipmentId("handheld-vacuum"));
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.Collect(Hold("pile", 0.1, distance: 9));
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Collection.EndHold();
            _session.Collection.Collect(Hold("pile", 0.1));
            Assert.AreEqual(2, _events.Of<ToolActivated>().Count);
        }

        [Test]
        public void EquippingStartsANewPress()
        {
            var vacuum = new EquipmentId("handheld-vacuum");
            _session.Loadout.Grant(vacuum);
            _session.Collection.Collect(Hold("pile", 0.1));
            _session.Loadout.Grant(new EquipmentId("backpack-vacuum"));
            _session.Collection.Collect(Hold("pile", 0.1));
            Assert.AreEqual(2, _events.Of<ToolActivated>().Count);
        }
    }
}
