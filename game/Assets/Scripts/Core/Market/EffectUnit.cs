namespace Golden.Core.Market
{
    /// <summary>How an offer's effect numbers read.</summary>
    public enum EffectUnit
    {
        /// <summary>The offer shows no effect line.</summary>
        NONE,

        /// <summary>Percentages, such as +10% to +20%.</summary>
        PERCENT,

        /// <summary>Flat additions, such as +2 to +4.</summary>
        FLAT,

        /// <summary>Plain amounts, such as 100 to 500.</summary>
        COUNT,
    }
}
