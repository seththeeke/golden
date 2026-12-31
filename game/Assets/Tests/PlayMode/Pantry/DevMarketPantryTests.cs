using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Runtime.Pantry;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Pantry
{
    /// <summary>docs/specs/08-pantry-and-upgrades.md section 8: the development market in the playground pantry.</summary>
    public sealed class DevMarketPantryTests : InputTestFixture
    {
        private PlayerTestSupport _player = new PlayerTestSupport();
        private PantryPanel _panel = null!;

        private static CatalogItemId Mjolnir => new CatalogItemId("mjolnir");

        private static CatalogItemId LintRoller => new CatalogItemId("lint-roller");

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            DevMarket.Enabled = false;
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator LoadAndOpen(bool devMarket)
        {
            DevMarket.Enabled = devMarket;
            yield return _player.Load();
            _panel = Object.FindAnyObjectByType<PantryPanel>();
            Assert.IsNotNull(_panel, "the playground has no PantryPanel");
            _panel.Open();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WithTheFlagOnMjolnirIsFreeAndEveryOtherOfferCostsOneCoin()
        {
            yield return LoadAndOpen(true);
            Assert.IsTrue(_player.Session.Market.DevMarketEnabled);
            Assert.AreEqual("Utensils", _panel.SelectedCategory);
            CollectionAssert.AreEqual(new[] { "Utensils", "Bags", "Upgrades" }, _panel.TabNames);
            StringAssert.Contains("Mjolnir", _panel.RowText(Mjolnir));
            StringAssert.Contains("Free", _panel.RowText(Mjolnir));
            StringAssert.Contains("1 coin", _panel.RowText(LintRoller));
            var offers = _player.Session.Market.DescribeAll();
            Assert.AreEqual(Mjolnir, offers[0].Id, "Mjolnir is not listed first");
            foreach (var offer in offers)
            {
                Assert.AreEqual(offer.Id == Mjolnir ? 0m : 1m, offer.NextCostCoins, offer.Id.Value);
            }
        }

        [UnityTest]
        public IEnumerator BuyingMjolnirWithNoCoinsEquipsIt()
        {
            yield return LoadAndOpen(true);
            Assert.AreEqual(0m, _player.Session.Economy.BalanceCoins);
            _panel.ClickBuy(Mjolnir);
            Assert.AreEqual(new EquipmentId("mjolnir"), _player.Session.Loadout.Equipped.Id);
            StringAssert.Contains("Owned", _panel.RowText(Mjolnir));
            Assert.AreEqual("0.0 coins", _panel.BalanceText);
        }

        [UnityTest]
        public IEnumerator WithTheFlagOffMjolnirIsAbsent()
        {
            yield return LoadAndOpen(false);
            Assert.IsFalse(_player.Session.Market.DevMarketEnabled);
            Assert.AreEqual(string.Empty, _panel.RowText(Mjolnir));
            Assert.IsFalse(_player.Session.Market.DescribeAll().Any(offer => offer.Id == Mjolnir));
            StringAssert.Contains("1 coin", _panel.RowText(LintRoller));
            Assert.IsFalse(_player.Session.Loadout.Owns(new EquipmentId("mjolnir")));
        }

        [Test]
        public void TheDevMarketArgumentTurnsItOnInTheEditor()
        {
            DevMarket.Enabled = false;
            Assert.IsTrue(DevMarket.Allowed, "the Editor counts as a development build");
            DevMarket.ApplyArguments(new[] { "Golden", "-no-hair" });
            Assert.IsFalse(DevMarket.Enabled);
            DevMarket.ApplyArguments(new[] { "Golden", DevMarket.DevMarketArgument });
            Assert.IsTrue(DevMarket.Enabled);
        }
    }
}
