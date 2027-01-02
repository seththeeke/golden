using System;
using Golden.Core.Finds;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>The finds in the hair (docs/specs/31-hair-finds.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Finds Config")]
    public sealed class FindsConfig : ScriptableObject
    {
        [SerializeField] private float hairPerRoll = 50f;
        [SerializeField] private float coinChance = 0.04f;
        [SerializeField] private float bundleChance = 0.01f;
        [SerializeField] private float coinValue = 1f;
        [SerializeField] private float bundleValue = 10f;
        [SerializeField] private float firstCoinHair = 30f;
        [SerializeField] private float popSeconds = 0.9f;
        [SerializeField] private float magnetMeters = 1.5f;

        /// <summary>The values as a definition; coin values are rounded down to 0.01.</summary>
        public FindsDefinition ToDefinition() => new FindsDefinition(
            Exact.Of(hairPerRoll), Exact.Of(coinChance), Exact.Of(bundleChance),
            Coins(coinValue), Coins(bundleValue), Exact.Of(firstCoinHair),
            Exact.Of(popSeconds), Exact.Of(magnetMeters));

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(float perRoll, float coin, float bundle, float coinWorth, float bundleWorth, float firstCoin, float pop, float magnet)
        {
            hairPerRoll = perRoll;
            coinChance = coin;
            bundleChance = bundle;
            coinValue = coinWorth;
            bundleValue = bundleWorth;
            firstCoinHair = firstCoin;
            popSeconds = pop;
            magnetMeters = magnet;
        }

        private static decimal Coins(float value) => Math.Floor((decimal)Exact.Of(value) * 100) / 100;
    }
}
