using System;
using System.Globalization;

namespace Golden.Core.Economy
{
    /// <summary>Coin amounts as the player reads them (docs/specs/07-economy-and-disposal.md rule 3.1.4).</summary>
    public static class CoinFormat
    {
        /// <summary>Rounded down to one decimal place with thousands separators, then the currency name: <c>1,204.0 coins</c>.</summary>
        public static string Format(decimal coins, string currencyName) => FormatAmount(coins) + " " + currencyName;

        /// <summary>Rounded down to one decimal place with thousands separators: <c>9.5</c>.</summary>
        public static string FormatAmount(decimal coins) =>
            (Math.Floor(coins * 10) / 10).ToString("#,##0.0", CultureInfo.InvariantCulture);
    }
}
