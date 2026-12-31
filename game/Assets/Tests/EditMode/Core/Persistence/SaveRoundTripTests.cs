using System;
using System.Linq;
using Golden.Core.Persistence;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.State;
using Golden.Core.Testing;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveRoundTripTests
    {
        [Test]
        public void PlayedStateRoundTripsThroughTheMapper()
        {
            var state = SaveFixtures.PlayedState();
            var copy = SaveMapper.ToState(SaveMapper.ToSave(state, SaveFixtures.SavedAt), SaveFixtures.Definition());
            SaveFixtures.AssertEqual(state, copy);
        }

        [Test]
        public void PlayedStateRoundTripsThroughJson()
        {
            var state = SaveFixtures.PlayedState();
            var text = SaveJson.Serialize(SaveMapper.ToSave(state, SaveFixtures.SavedAt));
            var data = SaveJson.ToSaveData(SaveMigrations.Migrate(SaveJson.Parse(text)));
            var validation = SaveValidator.Validate(data, SaveFixtures.Definition());
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.IsEmpty(validation.FixLog);
            SaveFixtures.AssertEqual(state, SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition()));
            Assert.AreEqual(SaveFixtures.SavedAt, data.LastSavedAtUtc);
        }

        [Test]
        public void SerializedTextEqualsTheCommittedFixture()
        {
            var text = SaveJson.Serialize(SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt));
            Assert.AreEqual(SaveFixtures.ReadFixture("v1.json"), text);
        }

        [Test]
        public void NewStateRoundTrips()
        {
            var definition = SaveFixtures.Definition();
            var state = GameState.CreateNew(definition, new FixedClock(TestDefinitions.Epoch), new SeededRandom(7));
            var text = SaveJson.Serialize(SaveMapper.ToSave(state, TestDefinitions.Epoch));
            var data = SaveValidator.Validate(SaveJson.ToSaveData(SaveJson.Parse(text)), definition).Fixed;
            SaveFixtures.AssertEqual(state, SaveMapper.ToState(data, definition));
        }

        [Test]
        public void AwkwardDoublesAndTimesRoundTripExactly()
        {
            var state = SaveFixtures.PlayedState();
            state.Wallet.CarryHair = 0.1 + 0.2;
            state.Container.ContentsHair = 1.0 / 3.0;
            state.ActivePlaytimeSeconds = 12345.678901234567;
            state.Lifetime.HairCollected = 1e20;
            var data = SaveMapper.ToSave(state, SaveFixtures.SavedAt.AddTicks(1234567));
            var read = SaveJson.ToSaveData(SaveJson.Parse(SaveJson.Serialize(data)));
            Assert.AreEqual(0.1 + 0.2, read.Wallet.CarryHair);
            Assert.AreEqual(1.0 / 3.0, read.Container.ContentsHair);
            Assert.AreEqual(12345.678901234567, read.ActivePlaytimeSeconds);
            Assert.AreEqual(1e20, read.Lifetime.HairCollected);
            Assert.AreEqual(SaveFixtures.SavedAt.AddTicks(1234567), read.LastSavedAtUtc);
        }

        [Test]
        public void CoinsKeepTwoDecimalsAndReadBackAsDecimal()
        {
            var text = SaveJson.Serialize(SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt));
            StringAssert.Contains("\"balanceCoins\": 42.35,", text);
            var read = SaveJson.ToSaveData(SaveJson.Parse(text));
            Assert.AreEqual(42.35m, read.Wallet.BalanceCoins);
            Assert.AreEqual("42.35", read.Wallet.BalanceCoins.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual(49.4m, read.Lifetime.CoinsEarned);
        }

        [Test]
        public void KeysAndListsAreSortedOrdinally()
        {
            var data = SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt);
            data.Loadout.Owned = new[] { "tweezers", "b-tool", "a-tool" }.ToList();
            data.OpenDoors = new[] { "z-door", "a-door" }.ToList();
            data.OfferLevels = new System.Collections.Generic.SortedDictionary<string, int>(StringComparer.Ordinal) { ["b"] = 1, ["a"] = 2, ["B"] = 3 };
            var document = SaveJson.Parse(SaveJson.Serialize(data));
            CollectionAssert.AreEqual(new[] { "a-tool", "b-tool", "tweezers" }, ((JArray)document["loadout"]!["owned"]!).Select(t => (string)t!));
            CollectionAssert.AreEqual(new[] { "a-door", "z-door" }, ((JArray)document["openDoors"]!).Select(t => (string)t!));
            CollectionAssert.AreEqual(new[] { "B", "a", "b" }, ((JObject)document["offerLevels"]!).Properties().Select(p => p.Name));
            CollectionAssert.AreEqual(new[] { "pg-pile-06", "zone-a", "zone-b" }, ((JObject)document["zones"]!).Properties().Select(p => p.Name));
        }

        [Test]
        public void TimesAreWrittenInUtc()
        {
            var data = SaveMapper.ToSave(SaveFixtures.PlayedState(), new DateTimeOffset(2026, 12, 30, 20, 12, 30, TimeSpan.FromHours(2)));
            StringAssert.Contains("\"lastSavedAtUtc\": \"2026-12-30T18:12:30+00:00\"", SaveJson.Serialize(data));
        }

        [Test]
        public void TheDataDefaultsAreEmpty()
        {
            var data = new SaveData();
            Assert.AreEqual("", data.CampaignId);
            Assert.AreEqual("", data.Loadout.Equipped);
            Assert.AreEqual("", data.Container.ContainerId);
            CollectionAssert.IsEmpty(data.OfferLevels);
            CollectionAssert.IsEmpty(data.OpenDoors);
            Assert.AreEqual(0, data.Lifetime.Deposits);
            Assert.AreEqual(0m, data.Wallet.BalanceCoins);
        }

        [Test]
        public void SaveFileKindsAreMainAndBackup()
        {
            CollectionAssert.AreEqual(new[] { SaveFileKind.MAIN, SaveFileKind.BACKUP }, Enum.GetValues(typeof(SaveFileKind)));
        }
    }
}
