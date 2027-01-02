using System.Linq;
using Golden.Core.Market;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    /// <summary>docs/specs/29-pantry-menu.md section 3.1: the pantry grid's columns and cells.</summary>
    public sealed class MarketColumnTests
    {
        private static ProbeOffer Offer(string id, string category, int order, decimal[] costs, params Golden.Core.Market.Prerequisite[] needs) =>
            new ProbeOffer(CommonOf(id, order, costs, needs) with { Category = category, DisplayName = "Name " + id });

        private static ProbeOffer DevOffer(string id, string category) =>
            new ProbeOffer(CommonOf(id, 0, Costs(0)) with { Category = category, DevOnly = true });

        private static string Cells(MarketColumn column) =>
            string.Join(",", column.Cells.Select(c => $"{c.OfferId.Value}:{c.Level}:{c.State}"));

        [Test]
        public void ASameCategoryChainIsOneColumnTopToBottom()
        {
            var session = SessionWith(
                Offer("a", "Tools", 1, Costs(1)),
                Offer("b", "Tools", 2, Costs(2), Needs("a")),
                Offer("c", "Tools", 3, Costs(3), Needs("b")));
            var columns = session.Market.Columns();
            Assert.AreEqual(1, columns.Count);
            Assert.AreEqual("Tools", columns[0].Title);
            Assert.AreEqual("Tools", columns[0].Category);
            Assert.AreEqual("a:1:NEXT,b:1:LOCKED,c:1:LOCKED", Cells(columns[0]));
        }

        [Test]
        public void OffersWithNoPrerequisiteStartColumnsNamedByTheirFirstOffer()
        {
            var session = SessionWith(
                Offer("speed", "Upgrades", 1, Costs(1, 2, 3)),
                Offer("range", "Upgrades", 2, Costs(1, 2)),
                Offer("bag", "Bags", 0, Costs(1)));
            var columns = session.Market.Columns();
            CollectionAssert.AreEqual(new[] { "Bags", "Name speed", "Name range" }, columns.Select(c => c.Title));
            CollectionAssert.AreEqual(new[] { "Bags", "Upgrades", "Upgrades" }, columns.Select(c => c.Category));
            Assert.AreEqual("speed:1:NEXT,speed:2:LOCKED,speed:3:LOCKED", Cells(columns[1]));
            Assert.AreEqual("range:1:NEXT,range:2:LOCKED", Cells(columns[2]));
        }

        [Test]
        public void ADevOnlyOfferSitsAtTheTopOfTheFirstColumnAndNeverNamesIt()
        {
            var game = TestDefinitions.Game() with
            {
                Market = TestDefinitions.Market(DevOffer("hammer", "Upgrades"), Offer("speed", "Upgrades", 1, Costs(1)), Offer("range", "Upgrades", 2, Costs(1))),
            };
            var session = TestDefinitions.Session(game);
            CollectionAssert.AreEqual(new[] { "Name speed", "Name range" }, session.Market.Columns().Select(c => c.Title));
            session.Market.DevMarketEnabled = true;
            var columns = session.Market.Columns();
            CollectionAssert.AreEqual(new[] { "Name speed", "Name range" }, columns.Select(c => c.Title));
            Assert.AreEqual("hammer:1:NEXT,speed:1:NEXT", Cells(columns[0]));
        }

        [Test]
        public void ACategoryOfOnlyDevOnlyOffersIsOneColumnNamedByItsCategory()
        {
            var game = TestDefinitions.Game() with { Market = TestDefinitions.Market(DevOffer("hammer", "Dev")) };
            var session = TestDefinitions.Session(game);
            CollectionAssert.IsEmpty(session.Market.Columns());
            session.Market.DevMarketEnabled = true;
            var columns = session.Market.Columns();
            Assert.AreEqual(1, columns.Count);
            Assert.AreEqual("Dev", columns[0].Title);
        }

        [Test]
        public void CellStatesFollowLevelsStatusAndPrerequisites()
        {
            var unavailable = Offer("c", "Tools", 3, Costs(1));
            unavailable.Refusal = OfferRefusal.ALREADY_OWNED;
            var session = SessionWith(
                Offer("a", "Tools", 1, Costs(1, 5)),
                Offer("b", "Tools", 2, Costs(1), Needs("a", 2)),
                unavailable);
            Assert.AreEqual("a:1:NEXT,a:2:LOCKED,b:1:LOCKED", Cells(session.Market.Columns()[0]));
            Assert.AreEqual("c:1:LOCKED", Cells(session.Market.Columns()[1]), "an unavailable offer is locked");

            session.Economy.DevAddCoins(1m);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("a")).Outcome);
            Assert.AreEqual("a:1:OWNED,a:2:NEXT,b:1:LOCKED", Cells(session.Market.Columns()[0]), "a too expensive next level is NEXT");

            session.Economy.DevAddCoins(5m);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("a")).Outcome);
            Assert.AreEqual("a:1:OWNED,a:2:OWNED,b:1:NEXT", Cells(session.Market.Columns()[0]));
        }
    }
}
