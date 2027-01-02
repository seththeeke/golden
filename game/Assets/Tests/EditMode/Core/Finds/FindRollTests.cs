using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Collection;
using Golden.Core.Finds;
using Golden.Core.Ids;
using Golden.Core.Tests.Support;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Finds.FindFixture;

namespace Golden.Core.Tests.Finds
{
    /// <summary>docs/specs/31-hair-finds.md rule 3.1.</summary>
    public sealed class FindRollTests
    {
        private static ZoneId ZoneA => new ZoneId("zone-a");

        [Test]
        public void FortyNineHairRollNothingAndFiftyRollOnce()
        {
            var random = new ScriptedRandom();
            var session = RollsOnly(random);
            session.Finds.Progress(ZoneA, 49);
            Assert.AreEqual(0, random.Rolls);
            session.Finds.Progress(ZoneA, 1);
            Assert.AreEqual(1, random.Rolls);
            Assert.AreEqual(0, session.State.Finds.ProgressHair, 1e-12);
        }

        [Test]
        public void OneCallOfAHundredAndTwentyHairRollsTwiceAndKeepsTwenty()
        {
            var random = new ScriptedRandom(0.02, 0.005);
            var session = RollsOnly(random);
            var events = new EventRecorder(session.Events).Track<FindSpawned>();
            session.Finds.Progress(ZoneA, 120);
            Assert.AreEqual(2, random.Rolls);
            Assert.AreEqual(20, session.State.Finds.ProgressHair, 1e-12);
            CollectionAssert.AreEqual(new[] { FindKind.COIN, FindKind.BUNDLE }, events.Of<FindSpawned>().ConvertAll(e => e.Find.Kind));
        }

        [TestCase(0.0, FindKind.BUNDLE)]
        [TestCase(0.0099, FindKind.BUNDLE)]
        [TestCase(0.01, FindKind.COIN)]
        [TestCase(0.0499, FindKind.COIN)]
        public void ARollBelowTheBundleChanceGivesABundleAndBelowBothAddedACoin(double roll, FindKind kind)
        {
            var session = RollsOnly(new ScriptedRandom(roll));
            session.Finds.Progress(ZoneA, 50);
            Assert.AreEqual(1, session.Finds.Pending.Count);
            Assert.AreEqual(kind, session.Finds.Pending[0].Kind);
            Assert.AreEqual(kind == FindKind.BUNDLE ? 10m : 1m, session.Finds.Pending[0].Value);
        }

        [Test]
        public void ARollAtTheSumOfTheChancesGivesNothing()
        {
            var session = RollsOnly(new ScriptedRandom(0.05));
            session.Finds.Progress(ZoneA, 50);
            CollectionAssert.IsEmpty(session.Finds.Pending);
        }

        [TestCase(0.0)]
        [TestCase(-5.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void AnAmountThatIsNotAPositiveFiniteNumberDoesNothing(double hair)
        {
            var random = new ScriptedRandom();
            var session = NewSession(random);
            session.Finds.Progress(ZoneA, hair);
            Assert.AreEqual(0, random.Rolls);
            Assert.AreEqual(0, session.State.Finds.ProgressHair);
            Assert.AreEqual(0, session.State.Finds.FirstCoinProgressHair);
        }

        [Test]
        public void ASpawnedFindStartsAtItsZonesCenterWithTheNextId()
        {
            var session = RollsOnly(new ScriptedRandom(0.02, 0.02));
            session.Finds.Progress(new ZoneId("zone-b"), 100);
            Assert.AreEqual(new[] { 1, 2 }, new[] { session.Finds.Pending[0].Id, session.Finds.Pending[1].Id });
            Assert.AreEqual(new Vector3(4, 0, 5), session.Finds.Pending[0].Position);
            Assert.AreEqual(new ZoneId("zone-b"), session.Finds.Pending[0].ZoneId);
            Assert.AreEqual(3, session.State.Finds.NextId);
        }

        [Test]
        public void ClearingAZoneFromTheDeveloperPanelNeverRolls()
        {
            var random = new ScriptedRandom();
            var session = NewSession(random);
            session.Hair.DevClear(ZoneA);
            Assert.AreEqual(0, random.Rolls);
            Assert.AreEqual(0, session.State.Finds.FirstCoinProgressHair);
        }

        [Test]
        public void AToolsHoldRollsForTheHairItTakes()
        {
            var random = new ScriptedRandom(0.02);
            var session = RollsOnly(random, TestDefinitions.Game());
            session.Loadout.Grant(new EquipmentId("handheld-vacuum"));
            session.Loadout.Equip(new EquipmentId("handheld-vacuum"));
            session.Collection.Collect(new CollectionRequest(RequestKind.HOLD_FRAME, 2, ZoneA, 1, Vector3.Zero));
            Assert.AreEqual(1, random.Rolls, "60 hair taken");
            Assert.AreEqual(10, session.State.Finds.ProgressHair, 1e-9);
            Assert.AreEqual(FindKind.COIN, session.Finds.Pending[0].Kind);
        }

        [Test]
        public void AToolThatClearsAZoneRollsForItsHair()
        {
            var random = new ScriptedRandom();
            var session = RollsOnly(random, TestDefinitions.DevGame());
            session.Loadout.Grant(new EquipmentId("mjolnir"));
            session.Loadout.Equip(new EquipmentId("mjolnir"));
            session.Collection.Collect(new CollectionRequest(RequestKind.USE, 0, ZoneA, 1, new Vector3(0, 0, 5)));
            Assert.AreEqual(2, random.Rolls, "100 hair cleared");
        }

        [Test]
        public void ABlackHoleRollsForLevelHairAndBossHairNeverRolls()
        {
            var random = new ScriptedRandom();
            var session = RollsOnly(random, TestDefinitions.BossGame());
            var holes = new EquipmentId("pocket-black-holes");
            session.Loadout.Grant(holes);
            var arena = new Vector3(0, -200, 45);
            session.BossHair.Add(BossPileKind.CLUMP, arena, 0.4, 100);
            session.BlackHoles.TryThrow(arena, out var inArena);
            session.BlackHoles.Land(inArena, arena);
            session.BlackHoles.Tick(0.001);
            Assert.AreEqual(0, random.Rolls, "boss hair");
            Assert.AreEqual(0, session.State.Finds.ProgressHair);

            var level = RollsOnly(random, TestDefinitions.BossGame());
            level.Loadout.Grant(holes);
            var atZone = new Vector3(0, 0, 5);
            level.BlackHoles.TryThrow(atZone, out var second);
            level.BlackHoles.Land(second, atZone);
            level.BlackHoles.Tick(0.001);
            Assert.Greater(level.State.Lifetime.HairCollected, 0);
            Assert.AreEqual(level.State.Lifetime.HairCollected, level.State.Finds.ProgressHair + (random.Rolls * 50), 1e-6, "level hair rolls");
        }

        [Test]
        public void BossHairUnderAnAreaToolNeverRolls()
        {
            var random = new ScriptedRandom();
            var session = RollsOnly(random, TestDefinitions.BossGame());
            var obliterator = new EquipmentId("particle-obliterator");
            session.Loadout.Grant(obliterator);
            var arena = new Vector3(0, -200, 45);
            session.BossHair.Add(BossPileKind.CLUMP, arena, 0.4, 100);
            session.Collection.Collect(new CollectionRequest(RequestKind.HOLD_FRAME, 0.001, null, 0, arena));
            Assert.AreEqual(0, session.State.Finds.ProgressHair);
        }
    }
}
