using System;
using System.Collections.Generic;
using Golden.Core.Persistence;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveMigrationTests
    {
        private JObject Fixture() => SaveJson.Parse(SaveFixtures.ReadFixture("v3.json"));

        private JObject FixtureV1() => SaveJson.Parse(SaveFixtures.ReadFixture("v1.json"));

        [Test]
        public void V1MigratesToTheV3Fixture()
        {
            var after = SaveMigrations.Migrate(FixtureV1());
            Assert.IsTrue(JToken.DeepEquals(SaveJson.Parse(SaveFixtures.ReadFixture("v3.json")), after), after.ToString());
            Assert.AreEqual(3, SaveMigrations.CurrentSchemaVersion);
        }

        [Test]
        public void V2MigratesToTheV3Fixture()
        {
            var after = SaveMigrations.Migrate(SaveJson.Parse(SaveFixtures.ReadFixture("v2.json")));
            Assert.IsTrue(JToken.DeepEquals(SaveJson.Parse(SaveFixtures.ReadFixture("v3.json")), after), after.ToString());
        }

        [Test]
        public void V3MigratesToItself()
        {
            var before = SaveJson.Parse(SaveFixtures.ReadFixture("v3.json"));
            var after = SaveMigrations.Migrate(SaveJson.Parse(SaveFixtures.ReadFixture("v3.json")));
            Assert.IsTrue(JToken.DeepEquals(before, after));
        }

        [Test]
        public void V1ConvertsToThePlayedState()
        {
            var data = SaveJson.ToSaveData(SaveMigrations.Migrate(FixtureV1()));
            var validation = SaveValidator.Validate(data, SaveFixtures.Definition());
            Assert.IsTrue(validation.IsValid);
            SaveFixtures.AssertEqual(SaveFixtures.PlayedState(), SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition()));
        }

        [Test]
        public void MissingVersionThrows()
        {
            var document = Fixture();
            document.Remove("schemaVersion");
            var error = Assert.Throws<SaveFormatException>(() => SaveMigrations.Migrate(document));
            StringAssert.Contains("no schemaVersion", error!.Message);
        }

        [TestCase("1.0")]
        [TestCase("\"1\"")]
        [TestCase("null")]
        [TestCase("[1]")]
        public void NonIntegerVersionThrows(string version)
        {
            var document = SaveJson.Parse("{\"schemaVersion\": " + version + "}");
            var error = Assert.Throws<SaveFormatException>(() => SaveMigrations.Migrate(document));
            StringAssert.Contains("not an integer", error!.Message);
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("4")]
        [TestCase("99999999999999999999999999")]
        public void UnsupportedVersionThrows(string version)
        {
            var document = SaveJson.Parse("{\"schemaVersion\": " + version + "}");
            var error = Assert.Throws<SaveFormatException>(() => SaveMigrations.Migrate(document));
            StringAssert.Contains("not supported", error!.Message);
        }

        [Test]
        public void MigrationsRunInOrderFromTheDocumentVersion()
        {
            var ran = new List<string>();
            var steps = new List<Func<JObject, JObject>>
            {
                d => { ran.Add("1to2"); d["schemaVersion"] = 2; return d; },
                d => { ran.Add("2to3"); d["schemaVersion"] = 3; return d; },
            };
            var fromOne = SaveMigrations.Migrate(SaveJson.Parse("{\"schemaVersion\": 1}"), steps);
            CollectionAssert.AreEqual(new[] { "1to2", "2to3" }, ran);
            Assert.AreEqual(3, (int)fromOne["schemaVersion"]!);
            ran.Clear();
            SaveMigrations.Migrate(SaveJson.Parse("{\"schemaVersion\": 2}"), steps);
            CollectionAssert.AreEqual(new[] { "2to3" }, ran);
            ran.Clear();
            SaveMigrations.Migrate(SaveJson.Parse("{\"schemaVersion\": 3}"), steps);
            CollectionAssert.IsEmpty(ran);
            Assert.Throws<SaveFormatException>(() => SaveMigrations.Migrate(SaveJson.Parse("{\"schemaVersion\": 4}"), steps));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("42")]
        [TestCase("\"text\"")]
        [TestCase("{} {}")]
        [TestCase("{\"a\": 1} x")]
        [TestCase("{\"a\": }")]
        public void MalformedJsonThrows(string text)
        {
            Assert.Throws<SaveFormatException>(() => SaveJson.Parse(text));
        }

        [Test]
        public void TrailingCommentsAreAllowed()
        {
            Assert.AreEqual(1, (int)SaveJson.Parse("{\"a\": 1} // written by hand\n/* and more */")["a"]!);
        }

        [Test]
        public void ParseKeepsDatesAsTextAndNumbersAsDecimals()
        {
            var document = SaveJson.Parse("{\"when\": \"2026-12-30T18:00:00+02:00\", \"coins\": 0.1}");
            Assert.AreEqual(JTokenType.String, document["when"]!.Type);
            Assert.AreEqual(0.1m, ((JValue)document["coins"]!).Value);
        }

        private static IEnumerable<string> RequiredPaths() => new[]
        {
            "schemaVersion", "campaignId", "levelId", "createdAtUtc", "lastSavedAtUtc", "activePlaytimeSeconds",
            "wallet", "wallet.balanceCoins", "wallet.carryHair",
            "loadout", "loadout.owned", "loadout.equipped",
            "container", "container.containerId", "container.contentsHair",
            "offerLevels", "zones", "openDoors", "boss", "boss.campaignComplete",
            "lifetime", "lifetime.hairCollected", "lifetime.hairDeposited", "lifetime.coinsEarned", "lifetime.coinsSpent", "lifetime.deposits",
        };

        [TestCaseSource(nameof(RequiredPaths))]
        public void MissingPropertyThrows(string path)
        {
            var document = Fixture();
            Find(document, path).Parent!.Remove();
            var error = Assert.Throws<SaveFormatException>(() => SaveJson.ToSaveData(document));
            Assert.AreEqual($"The save has no property {path}.", error!.Message);
        }

        private static IEnumerable<TestCaseData> WrongTypes() => new[]
        {
            new TestCaseData("schemaVersion", "1.5", "an integer"),
            new TestCaseData("schemaVersion", "99999999999", "out of range"),
            new TestCaseData("campaignId", "5", "a string"),
            new TestCaseData("levelId", "null", "a string"),
            new TestCaseData("createdAtUtc", "\"yesterday\"", "a date and time"),
            new TestCaseData("lastSavedAtUtc", "17", "a string"),
            new TestCaseData("activePlaytimeSeconds", "\"750\"", "a number"),
            new TestCaseData("wallet", "[]", "an object"),
            new TestCaseData("wallet.balanceCoins", "true", "a number"),
            new TestCaseData("wallet.carryHair", "{}", "a number"),
            new TestCaseData("loadout.owned", "\"tweezers\"", "an array"),
            new TestCaseData("loadout.owned", "[\"tweezers\", 3]", "an array of strings"),
            new TestCaseData("loadout.equipped", "[]", "a string"),
            new TestCaseData("container.contentsHair", "null", "a number"),
            new TestCaseData("offerLevels", "[]", "an object"),
            new TestCaseData("offerLevels.long-reach", "2.5", "an integer"),
            new TestCaseData("zones", "3", "an object"),
            new TestCaseData("zones.zone-b", "\"lots\"", "a number"),
            new TestCaseData("openDoors", "{}", "an array"),
            new TestCaseData("lifetime.coinsSpent", "\"15\"", "a number"),
            new TestCaseData("lifetime.deposits", "6.0", "an integer"),
            new TestCaseData("boss", "[]", "an object"),
            new TestCaseData("boss.attempts", "\"3\"", "an integer"),
            new TestCaseData("boss.attempts", "1.5", "an integer"),
            new TestCaseData("boss.campaignComplete", "1", "true or false"),
            new TestCaseData("lifetime.bossHairCollected", "\"12\"", "a number"),
        };

        [TestCaseSource(nameof(WrongTypes))]
        public void WrongTypeThrows(string path, string json, string expected)
        {
            var document = Fixture();
            Find(document, path).Replace(JToken.Parse(json));
            var error = Assert.Throws<SaveFormatException>(() => SaveJson.ToSaveData(document));
            StringAssert.Contains(path, error!.Message);
            StringAssert.Contains(expected, error.Message);
        }

        [Test]
        public void NumbersBeyondDecimalRangeThrow()
        {
            var document = Fixture();
            document["wallet"] = new JObject { ["balanceCoins"] = new JValue(1e300), ["carryHair"] = 0 };
            var error = Assert.Throws<SaveFormatException>(() => SaveJson.ToSaveData(document));
            StringAssert.Contains("wallet.balanceCoins is out of range", error!.Message);
        }

        [Test]
        public void IntegersAndDoubleValuesConvert()
        {
            var document = Fixture();
            document["wallet"]!["balanceCoins"] = 42;
            document["wallet"]!["carryHair"] = new JValue(0.25);
            document["activePlaytimeSeconds"] = 750;
            var data = SaveJson.ToSaveData(document);
            Assert.AreEqual(42m, data.Wallet.BalanceCoins);
            Assert.AreEqual(0.25, data.Wallet.CarryHair);
            Assert.AreEqual(750, data.ActivePlaytimeSeconds);
        }

        [Test]
        public void DatesWithoutAnOffsetAreUtc()
        {
            var document = Fixture();
            document["createdAtUtc"] = "2026-12-30T18:00:00";
            Assert.AreEqual(SaveFixtures.CreatedAt, SaveJson.ToSaveData(document).CreatedAtUtc);
            Assert.AreEqual(TimeSpan.Zero, SaveJson.ToSaveData(document).CreatedAtUtc.Offset);
        }

        private static JToken Find(JObject document, string path)
        {
            var dot = path.IndexOf('.');
            return dot < 0 ? document[path]! : document[path.Substring(0, dot)]![path.Substring(dot + 1)]!;
        }
    }
}
