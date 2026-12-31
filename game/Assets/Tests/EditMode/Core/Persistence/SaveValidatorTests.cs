using System;
using System.Collections.Generic;
using System.Linq;
using Golden.Core.Persistence;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveValidatorTests
    {
        private SaveData Played() => SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt);

        private SaveValidation Validate(SaveData data) => SaveValidator.Validate(data, SaveFixtures.Definition());

        private void AssertInvalid(SaveData data, string problem)
        {
            var result = Validate(data);
            Assert.IsFalse(result.IsValid);
            CollectionAssert.AreEqual(new[] { problem }, result.Problems);
            CollectionAssert.IsEmpty(result.FixLog);
            Assert.AreSame(data, result.Fixed);
        }

        [Test]
        public void PlayedSaveIsValidUnchanged()
        {
            var data = Played();
            var result = Validate(data);
            Assert.IsTrue(result.IsValid);
            CollectionAssert.IsEmpty(result.Problems);
            CollectionAssert.IsEmpty(result.FixLog);
            Assert.AreNotSame(data, result.Fixed);
            Assert.AreEqual(SaveJson.Serialize(data), SaveJson.Serialize(result.Fixed));
        }

        [Test]
        public void OtherLevelIsInvalid()
        {
            var data = Played();
            data.LevelId = "other-level";
            AssertInvalid(data, "levelId other-level is not test-level");
        }

        [Test]
        public void NegativeBalanceIsInvalid()
        {
            var data = Played();
            data.Wallet.BalanceCoins = -0.01m;
            AssertInvalid(data, "wallet.balanceCoins is below 0");
        }

        [TestCase("")]
        [TestCase("not-a-guid")]
        [TestCase("{0b7c6d0e-3f0a-4b8e-9d55-0b3f8c2f6a11}")]
        public void CampaignIdThatIsNotAGuidIsInvalid(string id)
        {
            var data = Played();
            data.CampaignId = id;
            AssertInvalid(data, $"campaignId {id} is not a GUID");
        }

        private static IEnumerable<TestCaseData> BadAmounts()
        {
            var paths = new[] { "activePlaytimeSeconds", "wallet.carryHair", "container.contentsHair", "lifetime.hairCollected", "lifetime.hairDeposited", "zones.zone-b" };
            foreach (var path in paths)
            {
                foreach (var value in new[] { -0.5, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
                {
                    yield return new TestCaseData(path, value);
                }
            }
        }

        [TestCaseSource(nameof(BadAmounts))]
        public void NegativeNanOrInfiniteAmountIsInvalid(string path, double value)
        {
            var data = Played();
            switch (path)
            {
                case "activePlaytimeSeconds": data.ActivePlaytimeSeconds = value; break;
                case "wallet.carryHair": data.Wallet.CarryHair = value; break;
                case "container.contentsHair": data.Container.ContentsHair = value; break;
                case "lifetime.hairCollected": data.Lifetime.HairCollected = value; break;
                case "lifetime.hairDeposited": data.Lifetime.HairDeposited = value; break;
                default: data.Zones["zone-b"] = value; break;
            }

            AssertInvalid(data, $"{path} {value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)} is negative, NaN or infinite");
        }

        [Test]
        public void EquippedToolNotOwnedIsInvalid()
        {
            var data = Played();
            data.Loadout.Equipped = "handheld-vacuum";
            AssertInvalid(data, "loadout.equipped handheld-vacuum is not owned");
        }

        [Test]
        public void EveryProblemIsListed()
        {
            var data = Played();
            data.LevelId = "other-level";
            data.Wallet.BalanceCoins = -1;
            data.Loadout.Equipped = "handheld-vacuum";
            Assert.AreEqual(3, Validate(data).Problems.Count);
        }

        [Test]
        public void UnknownToolsAreDropped()
        {
            var data = Played();
            data.Loadout.Owned.Add("gold-tweezers");
            data.Loadout.Owned.Add("Not An Id");
            var result = Validate(data);
            Assert.IsTrue(result.IsValid);
            CollectionAssert.AreEqual(new[] { "Dropped unknown tool gold-tweezers", "Dropped unknown tool Not An Id" }, result.FixLog);
            CollectionAssert.AreEqual(new[] { "lint-roller", "tweezers" }, result.Fixed.Loadout.Owned);
        }

        [Test]
        public void DroppedEquippedToolFallsBackToTheStartingTool()
        {
            var data = Played();
            data.Loadout.Owned = new List<string> { "gold-tweezers" };
            data.Loadout.Equipped = "gold-tweezers";
            var result = Validate(data);
            CollectionAssert.AreEqual(
                new[] { "Dropped unknown tool gold-tweezers", "Added starting tool tweezers", "Equipped starting tool tweezers" },
                result.FixLog);
            CollectionAssert.AreEqual(new[] { "tweezers" }, result.Fixed.Loadout.Owned);
            Assert.AreEqual("tweezers", result.Fixed.Loadout.Equipped);
        }

        [Test]
        public void AnUpgradedSaveWithoutTheStartingToolKeepsItRetired()
        {
            var data = Played();
            data.Loadout.Owned = new List<string> { "lint-roller", "lint-roller" };
            data.Loadout.Equipped = "lint-roller";
            var result = Validate(data);
            CollectionAssert.IsEmpty(result.FixLog);
            CollectionAssert.AreEqual(new[] { "lint-roller" }, result.Fixed.Loadout.Owned);
            Assert.AreEqual("lint-roller", result.Fixed.Loadout.Equipped);
        }

        [Test]
        public void ADroppedEquippedToolFallsBackToAnOwnedOneWhenTheStartingToolIsRetired()
        {
            var data = Played();
            data.Loadout.Owned = new List<string> { "gold-tweezers", "lint-roller" };
            data.Loadout.Equipped = "gold-tweezers";
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Dropped unknown tool gold-tweezers", "Equipped owned tool lint-roller" }, result.FixLog);
            Assert.AreEqual("lint-roller", result.Fixed.Loadout.Equipped);
        }

        [Test]
        public void UnknownOffersAreDroppedAndMissingOnesAdded()
        {
            var data = Played();
            data.OfferLevels["golden-broom"] = 1;
            data.OfferLevels.Remove("wide-sweep");
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Dropped unknown offer golden-broom", "Added offer wide-sweep" }, result.FixLog);
            CollectionAssert.AreEqual(new[] { "comfy-slippers", "laundry-sack", "lint-roller", "long-reach", "wide-sweep" }, result.Fixed.OfferLevels.Keys);
            Assert.AreEqual(0, result.Fixed.OfferLevels["wide-sweep"]);
        }

        [Test]
        public void UnknownZonesAreDroppedAndMissingOnesStartFull()
        {
            var data = Played();
            data.Zones["pg-pile-99"] = 3;
            data.Zones.Remove("zone-b");
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Dropped unknown zone pg-pile-99", "Added zone zone-b" }, result.FixLog);
            Assert.AreEqual(200, result.Fixed.Zones["zone-b"]);
            Assert.IsFalse(result.Fixed.Zones.ContainsKey("pg-pile-99"));
        }

        [Test]
        public void UnknownDoorsAreDropped()
        {
            var data = Played();
            data.OpenDoors.Add("pg-door-gone");
            data.OpenDoors.Add("pg-door-west");
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Dropped unknown door pg-door-gone" }, result.FixLog);
            CollectionAssert.AreEqual(new[] { "pg-door-west" }, result.Fixed.OpenDoors);
        }

        [TestCase("golden-bag")]
        [TestCase("Bad Bag")]
        public void UnknownContainerBecomesTheStartingContainer(string id)
        {
            var data = Played();
            data.Container.ContainerId = id;
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { $"Replaced unknown container {id}" }, result.FixLog);
            Assert.AreEqual("small-bag", result.Fixed.Container.ContainerId);
            Assert.AreEqual(18.25, result.Fixed.Container.ContentsHair);
        }

        [Test]
        public void ZoneHairAboveInitialIsClamped()
        {
            var data = Played();
            data.Zones["zone-b"] = 250;
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Clamped zone zone-b from 250 to 200" }, result.FixLog);
            Assert.AreEqual(200, result.Fixed.Zones["zone-b"]);
        }

        [Test]
        public void ContentsAboveCapacityAreClamped()
        {
            var data = Played();
            data.Container.ContentsHair = 120.5;
            var result = Validate(data);
            CollectionAssert.AreEqual(new[] { "Clamped container small-bag contents from 120.5 to 100" }, result.FixLog);
            Assert.AreEqual(100, result.Fixed.Container.ContentsHair);
        }

        [Test]
        public void ContentsOfAReplacedContainerAreClampedToItsCapacity()
        {
            var data = Played();
            data.Container.ContainerId = "huge-bag";
            data.Container.ContentsHair = 400;
            var result = Validate(data);
            CollectionAssert.AreEqual(
                new[] { "Replaced unknown container huge-bag", "Clamped container small-bag contents from 400 to 100" },
                result.FixLog);
        }

        [Test]
        public void OfferLevelsAreClampedToTheirRange()
        {
            var data = Played();
            data.OfferLevels["long-reach"] = 7;
            data.OfferLevels["comfy-slippers"] = -2;
            var result = Validate(data);
            CollectionAssert.AreEqual(
                new[] { "Clamped offer comfy-slippers level from -2 to 0", "Clamped offer long-reach level from 7 to 3" },
                result.FixLog.OrderBy(line => line, StringComparer.Ordinal));
            Assert.AreEqual(3, result.Fixed.OfferLevels["long-reach"]);
            Assert.AreEqual(0, result.Fixed.OfferLevels["comfy-slippers"]);
        }

        [Test]
        public void ValidationNeverChangesTheInput()
        {
            var data = Played();
            data.Zones["zone-b"] = 250;
            data.Loadout.Owned.Add("gold-tweezers");
            var before = SaveJson.Serialize(data);
            Validate(data);
            Assert.AreEqual(before, SaveJson.Serialize(data));
        }
    }
}
