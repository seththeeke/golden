using System.Linq;
using Golden.Core.Persistence;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Tests.Persistence;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.10: save schema 2 holds the boss's attempts, completion and boss hair.</summary>
    public sealed class SaveSchemaTwoTests
    {
        private static JObject V1() => SaveJson.Parse(SaveFixtures.ReadFixture("v1.json"));

        /// <summary>The current schema's fixture, which keeps schema 2's boss values.</summary>
        private static JObject V2() => SaveJson.Parse(SaveFixtures.ReadFixture("v3.json"));

        private static SaveValidation Validate(JObject document) => SaveValidator.Validate(SaveJson.ToSaveData(document), SaveFixtures.Definition());

        [Test]
        public void TheCurrentSchemaIsThreeWhichKeepsTheBossValues()
        {
            Assert.AreEqual(3, SaveMigrations.CurrentSchemaVersion);
            Assert.AreEqual(3, SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt).SchemaVersion);
        }

        [Test]
        public void SchemaOneMigratesWithDefaults()
        {
            var migrated = SaveMigrations.Migrate(V1());
            Assert.AreEqual(3, (int)migrated["schemaVersion"]!);
            Assert.AreEqual(0, (int)migrated["boss"]!["attempts"]!);
            Assert.AreEqual(false, (bool)migrated["boss"]!["campaignComplete"]!);
            Assert.AreEqual(0.0, (double)migrated["lifetime"]!["bossHairCollected"]!);
            var validation = Validate(migrated);
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.IsEmpty(validation.FixLog);
            var state = SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition());
            Assert.AreEqual(0, state.Boss.Attempts);
            Assert.IsFalse(state.Boss.CampaignComplete);
            Assert.AreEqual(0, state.Lifetime.BossHairCollected);
        }

        [Test]
        public void ASchemaOneDocumentWithNoLifetimeStillMigrates()
        {
            var document = V1();
            document.Remove("lifetime");
            var migrated = SaveMigrations.Migrate(document);
            Assert.IsNull(migrated["lifetime"]);
            Assert.Throws<SaveFormatException>(() => SaveJson.ToSaveData(migrated));
        }

        [Test]
        public void SchemaTwoRoundTripsAttemptsCompletionAndBossHair()
        {
            var state = SaveFixtures.PlayedState();
            state.Boss.Attempts = 7;
            state.Boss.CampaignComplete = true;
            state.Lifetime.BossHairCollected = 1234.5678;
            var text = SaveJson.Serialize(SaveMapper.ToSave(state, SaveFixtures.SavedAt));
            StringAssert.Contains("\"attempts\": 7", text);
            StringAssert.Contains("\"campaignComplete\": true", text);
            StringAssert.Contains("\"bossHairCollected\": 1234.5678", text);
            var validation = Validate(SaveMigrations.Migrate(SaveJson.Parse(text)));
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.IsEmpty(validation.FixLog);
            var copy = SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition());
            SaveFixtures.AssertEqual(state, copy);
            Assert.AreEqual(7, copy.Boss.Attempts);
            Assert.IsTrue(copy.Boss.CampaignComplete);
            Assert.AreEqual(1234.5678, copy.Lifetime.BossHairCollected);
        }

        [Test]
        public void MissingValuesAreRepairedWithALog()
        {
            var document = V2();
            ((JObject)document["boss"]!).Remove("attempts");
            ((JObject)document["lifetime"]!).Remove("bossHairCollected");
            var data = SaveJson.ToSaveData(document);
            Assert.IsNull(data.Boss.Attempts);
            Assert.IsNull(data.Lifetime.BossHairCollected);
            var validation = SaveValidator.Validate(data, SaveFixtures.Definition());
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.AreEqual(
                new[] { "Replaced missing boss.attempts with 0", "Replaced missing lifetime.bossHairCollected with 0" },
                validation.FixLog);
            Assert.AreEqual(0, validation.Fixed.Boss.Attempts);
            Assert.AreEqual(0, validation.Fixed.Lifetime.BossHairCollected);
        }

        [Test]
        public void NegativeValuesAreRepairedWithALog()
        {
            var document = V2();
            document["boss"]!["attempts"] = -2;
            document["lifetime"]!["bossHairCollected"] = -3.5;
            var validation = Validate(document);
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.AreEqual(
                new[] { "Replaced negative boss.attempts -2 with 0", "Replaced negative lifetime.bossHairCollected -3.5 with 0" },
                validation.FixLog);
            var state = SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition());
            Assert.AreEqual(0, state.Boss.Attempts);
            Assert.AreEqual(0, state.Lifetime.BossHairCollected);
        }

        [Test]
        public void AnInfiniteBossHairIsRepaired()
        {
            var data = SaveJson.ToSaveData(V2());
            data.Lifetime.BossHairCollected = double.PositiveInfinity;
            var validation = SaveValidator.Validate(data, SaveFixtures.Definition());
            Assert.AreEqual("Replaced invalid lifetime.bossHairCollected Infinity with 0", validation.FixLog.Single());
        }

        [Test]
        public void AMissingValueIsLeftOutOfTheText()
        {
            var data = SaveJson.ToSaveData(V2());
            data.Boss.Attempts = null;
            data.Lifetime.BossHairCollected = null;
            var text = SaveJson.Serialize(data);
            StringAssert.DoesNotContain("attempts", text);
            StringAssert.DoesNotContain("bossHairCollected", text);
            StringAssert.Contains("campaignComplete", text);
        }

        [Test]
        public void TheLoaderLogsEachRepairAsAWarning()
        {
            var storage = new InMemorySaveStorage();
            var document = V2();
            document["boss"]!["attempts"] = -1;
            storage.WriteAtomic("test-level", document.ToString());
            var log = new RecordingGameLog();
            var result = SaveLoader.Load(SaveFixtures.Definition(), storage, new FixedClock(SaveFixtures.SavedAt), new SeededRandom(1), log);
            Assert.AreEqual(LoadOutcome.LOADED, result.Outcome);
            Assert.AreEqual(0, result.State.Boss.Attempts);
            Assert.IsTrue(log.Entries.Any(e => e.Level == LogLevel.WARN && e.Message == "Replaced negative boss.attempts -1 with 0"));
        }
    }
}
