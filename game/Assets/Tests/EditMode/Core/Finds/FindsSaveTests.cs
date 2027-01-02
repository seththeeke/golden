using System.Linq;
using System.Numerics;
using Golden.Core.Finds;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Tests.Persistence;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Golden.Core.Tests.Finds
{
    /// <summary>docs/specs/31-hair-finds.md rules 3.2.3 and 3.3.5: finds in save schema 3.</summary>
    public sealed class FindsSaveTests
    {
        private static ZoneId ZoneB => new ZoneId("zone-b");

        private static SaveValidation Validate(SaveData data) => SaveValidator.Validate(data, SaveFixtures.Definition());

        private static SaveData WithPending(params FindSave[] finds)
        {
            var data = SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt);
            data.Finds.NextId = 10;
            data.Finds.Pending.AddRange(finds);
            return data;
        }

        private static FindSave Saved(int id, string kind = "COIN", string zone = "zone-b", double x = 1, double y = 0, double z = 2) =>
            new FindSave { Id = id, Kind = kind, Zone = zone, X = x, Y = y, Z = z };

        [Test]
        public void PendingFindsProgressAndTheFirstCoinRoundTrip()
        {
            var state = SaveFixtures.PlayedState();
            var session = new Golden.Core.Session.GameSession(SaveFixtures.Definition(), state, Golden.Core.Testing.TestDefinitions.Services());
            state.Finds.FirstCoinGiven = true;
            var coin = session.Finds.DevSpawn(FindKind.COIN, ZoneB);
            var bundle = session.Finds.DevSpawn(FindKind.BUNDLE, ZoneB);
            session.Finds.Land(bundle.Id, new Vector3(1.5f, 0.25f, -2));
            session.Finds.Collect(coin.Id);
            state.Finds.ProgressHair = 17.5;
            state.Finds.FirstCoinProgressHair = 30;
            var text = SaveJson.Serialize(SaveMapper.ToSave(state, SaveFixtures.SavedAt));
            var validation = Validate(SaveJson.ToSaveData(SaveMigrations.Migrate(SaveJson.Parse(text))));
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.IsEmpty(validation.FixLog);
            var loaded = SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition());
            Assert.AreEqual(17.5, loaded.Finds.ProgressHair);
            Assert.AreEqual(30, loaded.Finds.FirstCoinProgressHair);
            Assert.IsTrue(loaded.Finds.FirstCoinGiven);
            Assert.AreEqual(3, loaded.Finds.NextId);
            Assert.AreEqual(1, loaded.Finds.Pending.Count);
            var find = loaded.Finds.Pending[0];
            Assert.AreEqual((bundle.Id, FindKind.BUNDLE, 10m, ZoneB, new Vector3(1.5f, 0.25f, -2)), (find.Id, find.Kind, find.Value, find.ZoneId, find.Position));
            Assert.AreEqual(1m, loaded.Lifetime.CoinsFound);
            Assert.AreEqual(1, loaded.Lifetime.FindsCollected);
        }

        [Test]
        public void SchemaTwoMigratesWithNoFindsAndTheFirstCoinStillToCome()
        {
            var migrated = SaveMigrations.Migrate(SaveJson.Parse(SaveFixtures.ReadFixture("v2.json")));
            Assert.AreEqual(3, (int)migrated["schemaVersion"]!);
            var validation = Validate(SaveJson.ToSaveData(migrated));
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.IsEmpty(validation.FixLog);
            var state = SaveMapper.ToState(validation.Fixed, SaveFixtures.Definition());
            Assert.IsFalse(state.Finds.FirstCoinGiven);
            Assert.AreEqual(0, state.Finds.FirstCoinProgressHair);
            Assert.AreEqual(1, state.Finds.NextId);
            CollectionAssert.IsEmpty(state.Finds.Pending);
            Assert.AreEqual(0m, state.Lifetime.CoinsFound);
        }

        [Test]
        public void ASchemaTwoSaveGetsItsFirstCoinAfterThirtyMoreHair()
        {
            var migrated = SaveMigrations.Migrate(SaveJson.Parse(SaveFixtures.ReadFixture("v2.json")));
            var state = SaveMapper.ToState(Validate(SaveJson.ToSaveData(migrated)).Fixed, SaveFixtures.Definition());
            var session = new Golden.Core.Session.GameSession(SaveFixtures.Definition(), state, Golden.Core.Testing.TestDefinitions.Services() with { Random = new ScriptedRandom() });
            session.Finds.Progress(ZoneB, 29);
            CollectionAssert.IsEmpty(session.Finds.Pending);
            session.Finds.Progress(ZoneB, 1);
            Assert.AreEqual(FindKind.COIN, session.Finds.Pending.Single().Kind);
        }

        [Test]
        public void AFindFromAZoneNoLongerInTheLevelIsDroppedNotRejected()
        {
            var validation = Validate(WithPending(Saved(3), Saved(4, zone: "gone-zone")));
            Assert.IsTrue(validation.IsValid);
            CollectionAssert.AreEqual(new[] { 3 }, validation.Fixed.Finds.Pending.Select(f => f.Id));
            CollectionAssert.Contains(validation.FixLog, "Dropped find 4");
        }

        [TestCase("GEM")]
        [TestCase("coin")]
        [TestCase("1")]
        [TestCase("")]
        public void AFindOfAnUnknownKindIsDropped(string kind)
        {
            var validation = Validate(WithPending(Saved(3, kind)));
            CollectionAssert.IsEmpty(validation.Fixed.Finds.Pending);
            CollectionAssert.Contains(validation.FixLog, "Dropped find 3");
        }

        [TestCase(double.NaN, 0, 0)]
        [TestCase(0, double.PositiveInfinity, 0)]
        [TestCase(0, 0, double.NegativeInfinity)]
        public void AFindAtACoordinateThatIsNotFiniteIsDropped(double x, double y, double z)
        {
            var validation = Validate(WithPending(Saved(3, x: x, y: y, z: z)));
            CollectionAssert.IsEmpty(validation.Fixed.Finds.Pending);
        }

        [Test]
        public void AFindWithAnIdBelowOneOrSeenBeforeIsDropped()
        {
            var validation = Validate(WithPending(Saved(0), Saved(5), Saved(5, "BUNDLE"), null!));
            CollectionAssert.AreEqual(new[] { 5 }, validation.Fixed.Finds.Pending.Select(f => f.Id));
            Assert.AreEqual("COIN", validation.Fixed.Finds.Pending[0].Kind);
            CollectionAssert.Contains(validation.FixLog, "Dropped an empty find");
        }

        [Test]
        public void TheNextIdRisesAboveEveryIdKept()
        {
            var data = WithPending(Saved(12));
            var validation = Validate(data);
            Assert.AreEqual(13, validation.Fixed.Finds.NextId);
            CollectionAssert.Contains(validation.FixLog, "Raised finds.nextId from 10 to 13");
            data.Finds.NextId = 0;
            data.Finds.Pending.Clear();
            Assert.AreEqual(1, Validate(data).Fixed.Finds.NextId);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ProgressThatIsNegativeOrNotFiniteBecomesZero(double value)
        {
            var data = WithPending();
            data.Finds.ProgressHair = value;
            data.Finds.FirstCoinProgressHair = value;
            var validation = Validate(data);
            Assert.AreEqual(0, validation.Fixed.Finds.ProgressHair);
            Assert.AreEqual(0, validation.Fixed.Finds.FirstCoinProgressHair);
            Assert.AreEqual(2, validation.FixLog.Count(line => line.StartsWith("Replaced finds.")));
        }

        [Test]
        public void MissingFindsAndNegativeLifetimeCountsAreRepaired()
        {
            var data = WithPending();
            data.Finds = null!;
            data.Lifetime.CoinsFound = -3;
            data.Lifetime.FindsCollected = -2;
            var validation = Validate(data);
            Assert.IsTrue(validation.IsValid);
            Assert.AreEqual(1, validation.Fixed.Finds.NextId);
            Assert.AreEqual(0m, validation.Fixed.Lifetime.CoinsFound);
            Assert.AreEqual(0, validation.Fixed.Lifetime.FindsCollected);
            CollectionAssert.IsSupersetOf(validation.FixLog, new[] { "Replaced missing finds with none", "Replaced negative lifetime.coinsFound -3 with 0", "Replaced negative lifetime.findsCollected -2 with 0" });
        }

        [Test]
        public void ASchemaTwoDocumentWithNoLifetimeStillMigratesItsFinds()
        {
            var document = SaveJson.Parse(SaveFixtures.ReadFixture("v2.json"));
            document.Remove("lifetime");
            var migrated = SaveMigrations.Migrate(document);
            Assert.IsNull(migrated["lifetime"]);
            Assert.AreEqual(1, (int)migrated["finds"]!["nextId"]!);
            Assert.IsInstanceOf<JArray>(migrated["finds"]!["pending"]);
        }
    }
}
