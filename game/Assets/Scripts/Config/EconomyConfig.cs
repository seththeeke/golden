using UnityEngine;

namespace Golden.Config
{
    /// <summary>The economy's values (docs/specs/07-economy-and-disposal.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Economy Config")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [SerializeField] private float hairPerCoin;
        [SerializeField] private string currencyName = "";

        /// <summary>Hair per coin, converted exactly.</summary>
        public double HairPerCoin => Exact.Of(hairPerCoin);

        /// <summary>The currency's name.</summary>
        public string CurrencyName => currencyName;

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(float hairPerCoinValue, string currency)
        {
            hairPerCoin = hairPerCoinValue;
            currencyName = currency;
        }
    }
}
