using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Session;
using Golden.Core.Testing;

namespace Golden.Core.Tests.Market
{
    /// <summary>Sessions and offer values for market tests.</summary>
    public static class MarketFixture
    {
        public static CatalogItemId IdOf(string id) => new CatalogItemId(id);

        public static OfferCommon CommonOf(string id, int order, decimal[] costs, params Prerequisite[] prerequisites) =>
            new OfferCommon(IdOf(id), "Name " + id, "Description " + id, "Tests", order, costs, prerequisites);

        public static ProbeOffer Probe(string id, params decimal[] costs) => new ProbeOffer(CommonOf(id, 0, costs));

        public static Prerequisite Needs(string id, int level = 1) => new Prerequisite(IdOf(id), level);

        public static GameSession SessionWith(params IMarketOffer[] offers) =>
            TestDefinitions.Session(TestDefinitions.Game() with { Market = TestDefinitions.Market(offers) });

        public static decimal[] Costs(params decimal[] costs) => costs;
    }
}
