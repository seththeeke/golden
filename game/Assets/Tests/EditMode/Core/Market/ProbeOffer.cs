using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Market;

namespace Golden.Core.Tests.Market
{
    /// <summary>A test plug-in: records attaches and applies; its refusal, effect and validation problem are settable.</summary>
    public sealed class ProbeOffer : IMarketOffer
    {
        private readonly List<string>? _attachLog;

        public ProbeOffer(OfferCommon common, List<string>? attachLog = null)
        {
            Common = common;
            _attachLog = attachLog;
        }

        public OfferCommon Common { get; }

        public OfferRefusal Refusal { get; set; }

        public OfferEffect Effect { get; set; } = OfferEffect.None;

        public string? Problem { get; set; }

        public List<int> Applied { get; } = new List<int>();

        public List<MarketContext> Attached { get; } = new List<MarketContext>();

        public void Validate(GameDefinition definition, string path, List<ConfigProblem> problems)
        {
            if (Problem != null)
            {
                problems.Add(new ConfigProblem(path, Problem));
            }
        }

        public void Attach(MarketContext context)
        {
            Attached.Add(context);
            _attachLog?.Add(Common.Id.Value);
        }

        public OfferRefusal CanApply(MarketContext context) => Refusal;

        public void Apply(MarketContext context, int newLevel) => Applied.Add(newLevel);

        public OfferEffect Describe(MarketContext context) => Effect;
    }
}
