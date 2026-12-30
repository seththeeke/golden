using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Session;
using Golden.Core.Stats;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class StatUpgradeOfferTests
    {
        private static void GrantTimes(GameSession session, string id, int times)
        {
            for (var i = 0; i < times; i++)
            {
                session.Market.DevGrantFree(IdOf(id));
            }
        }

        private static StatUpgradeOffer Upgrade(string id, string label, EquipmentId? scope, params StatModifier[] modifiers) =>
            new StatUpgradeOffer(CommonOf(id, 0, Costs(1, 1, 1)), label, modifiers, scope);

        [Test]
        public void LevelZeroAddsNothing()
        {
            var session = TestDefinitions.Session();
            Assert.AreEqual(4.5, session.Stats.MoveSpeedMetersPerSecond, 1e-12);
            Assert.AreEqual(3.0, session.Collection.EffectiveRangeMeters, 1e-12);
            Assert.AreEqual(2, session.Collection.EffectiveAmountPerUse, 1e-12);
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            Assert.AreEqual(0.5, session.Collection.EffectiveRadiusMeters, 1e-12);
        }

        [Test]
        public void ComfySlippersAtThreeGiveMoveSpeedFivePointEightFive()
        {
            var session = TestDefinitions.Session();
            GrantTimes(session, "comfy-slippers", 3);
            Assert.AreEqual(5.85, session.Stats.MoveSpeedMetersPerSecond, 1e-9);
        }

        [Test]
        public void LongReachAtOneGivesTweezersThreePointSixMeters()
        {
            var session = TestDefinitions.Session();
            session.Economy.DevAddCoins(1);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("long-reach")).Outcome);
            Assert.AreEqual(3.6, session.Collection.EffectiveRangeMeters, 1e-9);
        }

        [Test]
        public void WideSweepAtTwoGivesTheLintRollerPointSevenFiveMeters()
        {
            var session = TestDefinitions.Session();
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            GrantTimes(session, "wide-sweep", 2);
            Assert.AreEqual(0.75, session.Collection.EffectiveRadiusMeters, 1e-9);
        }

        [Test]
        public void FlatAddsToTheFlatSum()
        {
            var flat = Upgrade("flat-speed", "Speed", null, new StatModifier(StatId.MOVE_SPEED, ModifierKind.FLAT, 0.5));
            var session = TestDefinitions.Session(TestDefinitions.Game() with
            {
                Market = TestDefinitions.Market(TestDefinitions.ComfySlippers(), flat),
            });
            GrantTimes(session, "flat-speed", 2);
            Assert.AreEqual(5.5, session.Stats.MoveSpeedMetersPerSecond, 1e-9);
            GrantTimes(session, "comfy-slippers", 1);
            Assert.AreEqual((4.5 * 1.1) + 1.0, session.Stats.MoveSpeedMetersPerSecond, 1e-9);
        }

        [Test]
        public void EveryModifierCountsForItsOwnStatOnly()
        {
            var both = Upgrade(
                "both", "Both", null,
                new StatModifier(StatId.COLLECTION_RANGE, ModifierKind.PERCENT, 0.5),
                new StatModifier(StatId.COLLECTION_RATE, ModifierKind.FLAT, 1));
            var session = SessionWith(both);
            GrantTimes(session, "both", 1);
            Assert.AreEqual(4.5, session.Collection.EffectiveRangeMeters, 1e-9);
            Assert.AreEqual(3, session.Collection.EffectiveAmountPerUse, 1e-9);
            Assert.AreEqual(4.5, session.Stats.MoveSpeedMetersPerSecond, 1e-9);
        }

        [Test]
        public void BiggerTweezersMakeAPinchTakeFourAndLeaveTheLintRollerAtSix()
        {
            var game = TestDefinitions.Game();
            var session = TestDefinitions.Session(game with
            {
                Market = TestDefinitions.Market(game.Market.Items.Append(TestDefinitions.BiggerTweezers()).ToArray()),
            });
            session.Market.DevGrantFree(IdOf("bigger-tweezers"));
            var request = new CollectionRequest(RequestKind.USE, 0, new ZoneId("zone-a"), 1.0, Vector3.Zero);
            Assert.AreEqual(4, session.Collection.Collect(request).CollectedHair, 1e-9);
            session.Loadout.Grant(new EquipmentId("lint-roller"));
            Assert.AreEqual(6, session.Collection.EffectiveAmountPerUse, 1e-9);
            session.Loadout.Equip(new EquipmentId("tweezers"));
            Assert.AreEqual(4, session.Collection.EffectiveAmountPerUse, 1e-9);
        }

        [Test]
        public void PercentEffectGoesFromLevelToNextLevelTimesOneHundred()
        {
            var session = TestDefinitions.Session();
            var before = session.Market.Describe(IdOf("comfy-slippers")).Effect;
            Assert.AreEqual(EffectUnit.PERCENT, before.Unit);
            Assert.AreEqual("Move speed", before.Label);
            Assert.AreEqual(0, before.Before, 1e-9);
            Assert.AreEqual(10, before.After, 1e-9);
            GrantTimes(session, "comfy-slippers", 1);
            var after = session.Market.Describe(IdOf("comfy-slippers")).Effect;
            Assert.AreEqual(10, after.Before, 1e-9);
            Assert.AreEqual(20, after.After, 1e-9);
        }

        [Test]
        public void FlatEffectGoesFromLevelToNextLevelTimesTheValue()
        {
            var session = SessionWith(TestDefinitions.BiggerTweezers());
            var before = session.Market.Describe(IdOf("bigger-tweezers")).Effect;
            Assert.AreEqual(EffectUnit.FLAT, before.Unit);
            Assert.AreEqual("Hair per pinch", before.Label);
            Assert.AreEqual(0, before.Before, 1e-9);
            Assert.AreEqual(2, before.After, 1e-9);
            GrantTimes(session, "bigger-tweezers", 1);
            var after = session.Market.Describe(IdOf("bigger-tweezers")).Effect;
            Assert.AreEqual(2, after.Before, 1e-9);
            Assert.AreEqual(4, after.After, 1e-9);
        }

        [Test]
        public void NeverRefusesAndExposesItsValues()
        {
            var offer = TestDefinitions.BiggerTweezers();
            var session = SessionWith(offer);
            Assert.AreEqual(OfferRefusal.NONE, offer.CanApply(session.Market.Context));
            Assert.AreEqual(new EquipmentId("tweezers"), offer.Scope);
            Assert.AreEqual("Hair per pinch", offer.EffectLabel);
            CollectionAssert.AreEqual(new[] { new StatModifier(StatId.COLLECTION_RATE, ModifierKind.FLAT, 2) }, offer.Modifiers);
            Assert.IsNull(TestDefinitions.ComfySlippers().Scope);
        }

        [Test]
        public void ValidateNeedsModifiersFiniteValuesALabelAndAKnownScope()
        {
            var empty = Upgrade("empty", "", new EquipmentId("rake"));
            var infinite = Upgrade(
                "infinite", "Label", null,
                new StatModifier(StatId.MOVE_SPEED, ModifierKind.PERCENT, double.NaN),
                new StatModifier(StatId.MOVE_SPEED, ModifierKind.FLAT, double.PositiveInfinity));
            var problems = new List<ConfigProblem>();
            var game = TestDefinitions.Game();
            empty.Validate(game, "Market[empty]", problems);
            infinite.Validate(game, "Market[infinite]", problems);
            CollectionAssert.AreEqual(
                new[]
                {
                    "Market[empty]: has no modifier",
                    "Market[empty]: effect label is empty",
                    "Market[empty]: unknown scope rake",
                    "Market[infinite]: modifier 0 value must be finite",
                    "Market[infinite]: modifier 1 value must be finite",
                },
                problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
