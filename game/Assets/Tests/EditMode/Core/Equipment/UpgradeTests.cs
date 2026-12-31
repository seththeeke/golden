using System;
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
    /// <summary>docs/specs/16-equipment-tiers.md rule 3.1.3: an upgrade owns the new utensil and the zone-clearing tools, and nothing else.</summary>
    public sealed class UpgradeTests
    {
        private readonly EquipmentId _tweezers = new EquipmentId("tweezers");
        private readonly EquipmentId _lintRoller = new EquipmentId("lint-roller");
        private readonly EquipmentId _broom = new EquipmentId("broom");
        private readonly EquipmentId _mjolnir = new EquipmentId("mjolnir");
        private GameSession _session = null!;
        private EventRecorder _events = null!;
        private int _changes;

        private Loadout Loadout => _session.Loadout;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session(TestDefinitions.TierGame());
            _events = new EventRecorder(_session.Events).Track<EquipmentEquipped>();
            _changes = 0;
            Loadout.EquippedChanged += () => _changes++;
        }

        [Test]
        public void UpgradeOwnsOnlyTheNewToolAndMjolnir()
        {
            Loadout.Grant(_mjolnir);
            Loadout.Grant(_lintRoller);
            Loadout.Upgrade(_broom);
            CollectionAssert.AreEquivalent(new[] { _broom, _mjolnir }, _session.State.Loadout.Owned);
            CollectionAssert.AreEqual(new[] { _broom, _mjolnir }, Loadout.OwnedInTierOrder.Select(tool => tool.Id));
            Assert.IsFalse(Loadout.Owns(_tweezers));
            Assert.IsFalse(Loadout.Owns(_lintRoller));
        }

        [Test]
        public void UpgradeEquipsTheNewTool()
        {
            Loadout.Grant(_mjolnir);
            _events.Clear();
            _changes = 0;
            Loadout.Upgrade(_broom);
            Assert.AreEqual(_broom, Loadout.Equipped.Id);
            Assert.AreEqual(1, _changes);
            CollectionAssert.AreEqual(new object[] { new EquipmentEquipped(_broom) }, _events.Recorded);
            Assert.AreEqual(EquipResult.EQUIPPED, Loadout.Equip(_mjolnir));
            Assert.AreEqual(EquipResult.NOT_OWNED, Loadout.Equip(_tweezers));
        }

        [Test]
        public void UpgradingToTheOnlyOwnedToolChangesNothing()
        {
            Loadout.Upgrade(_tweezers);
            CollectionAssert.AreEquivalent(new[] { _tweezers }, _session.State.Loadout.Owned);
            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void UpgradeOfAnUnknownIdThrows()
        {
            Assert.Throws<KeyNotFoundException>(() => Loadout.Upgrade(new EquipmentId("rake")));
            CollectionAssert.AreEquivalent(new[] { _tweezers }, _session.State.Loadout.Owned);
        }

        [Test]
        public void UpgradeToAZoneClearingToolThrows()
        {
            Loadout.Grant(_lintRoller);
            Assert.Throws<InvalidOperationException>(() => Loadout.Upgrade(_mjolnir));
            CollectionAssert.AreEquivalent(new[] { _tweezers, _lintRoller }, _session.State.Loadout.Owned);
            Assert.AreEqual(_lintRoller, Loadout.Equipped.Id);
        }

        [Test]
        public void GrantStillKeepsOldTools()
        {
            Loadout.Grant(_lintRoller);
            Loadout.Grant(_broom);
            CollectionAssert.AreEquivalent(new[] { _tweezers, _lintRoller, _broom }, _session.State.Loadout.Owned);
            Assert.AreEqual(_broom, Loadout.Equipped.Id);
        }

        [Test]
        public void ClimbingTheWholeLineOwnsOnlyTheLastUtensil()
        {
            foreach (var tool in TestDefinitions.Utensils())
            {
                Loadout.Upgrade(tool.Id);
                CollectionAssert.AreEqual(new[] { tool.Id }, Loadout.OwnedInTierOrder.Select(owned => owned.Id));
            }

            Assert.AreEqual(new EquipmentId("pocket-black-holes"), Loadout.Equipped.Id);
        }
    }
}
