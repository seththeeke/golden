using System;
using System.Collections.Generic;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>Every balance value of a level, grouped by system.</summary>
    [CreateAssetMenu(menuName = "Golden/Balance Profile")]
    public sealed class BalanceProfile : ScriptableObject
    {
        [SerializeField] private PlayerConfig? player;
        [SerializeField] private HairWorldConfig? hairWorld;
        [SerializeField] private EquipmentConfig[] equipment = Array.Empty<EquipmentConfig>();
        [SerializeField] private ContainerConfig[] containers = Array.Empty<ContainerConfig>();
        [SerializeField] private float[] containerWarningThresholds = Array.Empty<float>();
        [SerializeField] private EconomyConfig? economy;
        [SerializeField] private MarketOfferConfig[] market = Array.Empty<MarketOfferConfig>();
        [SerializeField] private int devMarketPriceCoins = 1;
        [SerializeField] private PersistenceConfig? persistence;
        [SerializeField] private FindsConfig? finds;

        /// <summary>The player's values.</summary>
        public PlayerConfig? Player => player;

        /// <summary>The hair world's rules.</summary>
        public HairWorldConfig? HairWorld => hairWorld;

        /// <summary>Every tool of the level.</summary>
        public IReadOnlyList<EquipmentConfig> Equipment => equipment;

        /// <summary>Every container of the level.</summary>
        public IReadOnlyList<ContainerConfig> Containers => containers;

        /// <summary>Ascending fill fractions that warn.</summary>
        public IReadOnlyList<float> ContainerWarningThresholds => containerWarningThresholds;

        /// <summary>Sets the containers and thresholds; for tests and asset builders.</summary>
        internal void ConfigureContainers(ContainerConfig[] items, float[] thresholds)
        {
            containers = items;
            containerWarningThresholds = thresholds;
        }

        /// <summary>The economy's values.</summary>
        public EconomyConfig? Economy => economy;

        /// <summary>Every offer the pantry sells.</summary>
        public IReadOnlyList<MarketOfferConfig> Market => market;

        /// <summary>The price of every level of every offer that is not dev-only while the development market is on (docs/specs/08-pantry-and-upgrades.md rule 3.4).</summary>
        public int DevMarketPriceCoins => devMarketPriceCoins;

        /// <summary>Sets the development market price; for tests and asset builders.</summary>
        internal void ConfigureDevMarketPrice(int coins)
        {
            devMarketPriceCoins = coins;
        }

        /// <summary>Sets the market offers; for tests and asset builders.</summary>
        internal void ConfigureMarket(params MarketOfferConfig[] offers)
        {
            market = offers;
        }

        /// <summary>Saving's values.</summary>
        public PersistenceConfig? Persistence => persistence;

        /// <summary>Sets the persistence reference; for tests and asset builders.</summary>
        internal void ConfigurePersistence(PersistenceConfig? persistenceConfig)
        {
            persistence = persistenceConfig;
        }

        /// <summary>The finds in the hair.</summary>
        public FindsConfig? Finds => finds;

        /// <summary>Sets the finds reference; for tests and asset builders.</summary>
        internal void ConfigureFinds(FindsConfig? findsConfig)
        {
            finds = findsConfig;
        }

        /// <summary>Sets the economy; for tests and asset builders.</summary>
        internal void ConfigureEconomy(EconomyConfig? economyConfig)
        {
            economy = economyConfig;
        }

        /// <summary>Sets the tools; for tests and asset builders.</summary>
        internal void ConfigureEquipment(EquipmentConfig[] tools)
        {
            equipment = tools;
        }

        /// <summary>Sets the player reference; for tests and asset builders.</summary>
        internal void Configure(PlayerConfig? playerConfig)
        {
            player = playerConfig;
        }

        /// <summary>Sets the hair world reference; for tests and asset builders.</summary>
        internal void ConfigureHair(HairWorldConfig? hairWorldConfig)
        {
            hairWorld = hairWorldConfig;
        }
    }
}
