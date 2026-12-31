using System.Collections.Generic;
using System.Linq;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Equipment
{
    public sealed class LoadoutTests
    {
        private readonly EquipmentId _tweezers = new EquipmentId("tweezers");
        private readonly EquipmentId _lintRoller = new EquipmentId("lint-roller");
        private readonly EquipmentId _handheld = new EquipmentId("handheld-vacuum");
        private readonly EquipmentId _backpack = new EquipmentId("backpack-vacuum");
        private GameSession _session = null!;
        private EventRecorder _events = null!;
        private int _changes;

        private Loadout Loadout => _session.Loadout;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<EquipmentEquipped>();
            _changes = 0;
            Loadout.EquippedChanged += () => _changes++;
        }

        [Test]
        public void NewGameOwnsAndEquipsTweezers()
        {
            Assert.AreEqual(_tweezers, Loadout.Equipped.Id);
            CollectionAssert.AreEquivalent(new[] { _tweezers }, _session.State.Loadout.Owned);
            Assert.IsTrue(Loadout.Owns(_tweezers));
            Assert.IsFalse(Loadout.Owns(_lintRoller));
        }

        [Test]
        public void EquipUnownedAndEquippedChangeNothing()
        {
            Assert.AreEqual(EquipResult.NOT_OWNED, Loadout.Equip(_lintRoller));
            Assert.AreEqual(EquipResult.ALREADY_EQUIPPED, Loadout.Equip(_tweezers));
            Assert.AreEqual(0, _changes);
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void GrantAddsEquipsRaisesAndPublishes()
        {
            Loadout.Grant(_lintRoller);
            Assert.AreEqual(_lintRoller, Loadout.Equipped.Id);
            Assert.IsTrue(Loadout.Owns(_lintRoller));
            Assert.AreEqual(1, _changes);
            CollectionAssert.AreEqual(new object[] { new EquipmentEquipped(_lintRoller) }, _events.Recorded);
            Assert.AreEqual(EquipResult.EQUIPPED, Loadout.Equip(_tweezers));
        }

        [Test]
        public void GrantOfAnUnknownIdThrows()
        {
            Assert.Throws<KeyNotFoundException>(() => Loadout.Grant(new EquipmentId("rake")));
        }

        [Test]
        public void EquipSlotByTier()
        {
            Loadout.Grant(_backpack);
            Loadout.Grant(_lintRoller);
            Assert.AreEqual(EquipResult.EQUIPPED, Loadout.EquipSlot(5));
            Assert.AreEqual(_backpack, Loadout.Equipped.Id);
            Assert.AreEqual(EquipResult.NOT_OWNED, Loadout.EquipSlot(3));
            Assert.AreEqual(EquipResult.EQUIPPED, Loadout.EquipSlot(1));
        }

        [Test]
        public void NextAndPreviousWrapInTierOrder()
        {
            Loadout.Grant(_backpack);
            Loadout.Grant(_handheld);
            Loadout.Grant(_lintRoller);
            Loadout.Equip(_tweezers);
            CollectionAssert.AreEqual(new[] { _tweezers, _lintRoller, _handheld, _backpack }, Loadout.OwnedInTierOrder.Select(t => t.Id));
            var forward = new List<EquipmentId>();
            for (var i = 0; i < 4; i++)
            {
                Loadout.EquipNext();
                forward.Add(Loadout.Equipped.Id);
            }

            CollectionAssert.AreEqual(new[] { _lintRoller, _handheld, _backpack, _tweezers }, forward);
            Loadout.EquipPrevious();
            Assert.AreEqual(_backpack, Loadout.Equipped.Id);
        }

        [Test]
        public void OneOwnedToolIsAlreadyEquipped()
        {
            Assert.AreEqual(EquipResult.ALREADY_EQUIPPED, Loadout.EquipNext());
            Assert.AreEqual(EquipResult.ALREADY_EQUIPPED, Loadout.EquipPrevious());
        }
    }
}
