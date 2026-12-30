using System;
using Golden.Core.Market;
using Golden.Runtime.Text;
using NUnit.Framework;

namespace Golden.Runtime.Tests.Pantry
{
    /// <summary>The pantry strings of docs/specs/08-pantry-and-upgrades.md rules 3.3.4, 3.3.7 and 3.3.8.</summary>
    public sealed class PantryTextTests
    {
        private static PurchaseResult Result(PurchaseOutcome outcome, OfferRefusal refusal = OfferRefusal.NONE, decimal shortfall = 0m) =>
            new PurchaseResult(outcome, 1m, refusal, null, shortfall);

        [Test]
        public void EffectLinesFormatEachUnitWithUpToOneDecimal()
        {
            Assert.AreEqual("Move speed +0% to +10%", GameText.EffectLine(new OfferEffect(EffectUnit.PERCENT, "Move speed", 0.0, 10.0)));
            Assert.AreEqual("Area +30% to +40%", GameText.EffectLine(new OfferEffect(EffectUnit.PERCENT, "Area", 0.1 * 3 * 100, 0.1 * 4 * 100)));
            Assert.AreEqual("Hair per pinch +2 to +4", GameText.EffectLine(new OfferEffect(EffectUnit.FLAT, "Hair per pinch", 2.0, 4.0)));
            Assert.AreEqual("Reach +0.5 to +1.5", GameText.EffectLine(new OfferEffect(EffectUnit.FLAT, "Reach", 0.5, 1.5)));
            Assert.AreEqual("Capacity 100 to 500", GameText.EffectLine(new OfferEffect(EffectUnit.COUNT, "Capacity", 100.0, 500.0)));
            Assert.AreEqual(string.Empty, GameText.EffectLine(OfferEffect.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameText.EffectLine(new OfferEffect((EffectUnit)99, "x", 0.0, 0.0)));
            Assert.Throws<ArgumentNullException>(() => GameText.EffectLine(null!));
        }

        [Test]
        public void RefusalsHaveTheirText()
        {
            Assert.AreEqual(string.Empty, GameText.Refusal(OfferRefusal.NONE));
            Assert.AreEqual("Already owned.", GameText.Refusal(OfferRefusal.ALREADY_OWNED));
            Assert.AreEqual("Your bag is already this big.", GameText.Refusal(OfferRefusal.NOT_AN_UPGRADE));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameText.Refusal((OfferRefusal)99));
        }

        [Test]
        public void PurchaseFailuresHaveTheirText()
        {
            Assert.AreEqual(string.Empty, GameText.PurchaseFailure(Result(PurchaseOutcome.PURCHASED), string.Empty));
            Assert.AreEqual("Already at max level.", GameText.PurchaseFailure(Result(PurchaseOutcome.MAX_LEVEL), string.Empty));
            Assert.AreEqual("Already owned.", GameText.PurchaseFailure(Result(PurchaseOutcome.NOT_APPLICABLE, OfferRefusal.ALREADY_OWNED), string.Empty));
            Assert.AreEqual("Requires Long Reach.", GameText.PurchaseFailure(Result(PurchaseOutcome.PREREQUISITE_MISSING), "Long Reach"));
            Assert.AreEqual("Need 1.0 more coins.", GameText.PurchaseFailure(Result(PurchaseOutcome.INSUFFICIENT_FUNDS, shortfall: 1m), string.Empty));
            Assert.AreEqual("Need 0.5 more coins.", GameText.PurchaseFailure(Result(PurchaseOutcome.INSUFFICIENT_FUNDS, shortfall: 0.5m), string.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameText.PurchaseFailure(Result((PurchaseOutcome)99), string.Empty));
        }

        [Test]
        public void PricesAndLevelsRead()
        {
            Assert.AreEqual("1 coin", GameText.Price(1m));
            Assert.AreEqual("2 coins", GameText.Price(2m));
            Assert.AreEqual("0.5 coins", GameText.Price(0.5m));
            Assert.AreEqual("Level 1/3", GameText.LevelLine(1, 3));
            Assert.AreEqual("Requires Lint Roller", GameText.Requires("Lint Roller"));
            Assert.AreEqual("Open pantry", GameText.OpenPantry);
            Assert.AreEqual("Esc or E to close", GameText.PantryClose);
        }
    }
}
