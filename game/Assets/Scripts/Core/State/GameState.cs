using System;
using System.Collections.Generic;
using System.Linq;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Services;

namespace Golden.Core.State
{
    /// <summary>Every value that changes during play and that a save needs, and nothing derived.</summary>
    public sealed class GameState
    {
        private readonly Dictionary<CatalogItemId, int> _offerLevels;
        private readonly SortedSet<DoorId> _openDoors;

        internal GameState(
            string campaignId, LevelId levelId, DateTimeOffset createdAtUtc, IReadOnlyDictionary<ZoneId, ZoneState> zones,
            LoadoutState loadout, ContainerState container, WalletState wallet, Dictionary<CatalogItemId, int> offerLevels,
            SortedSet<DoorId> openDoors)
        {
            Wallet = wallet;
            Container = container;
            Zones = zones;
            Loadout = loadout;
            CampaignId = campaignId;
            LevelId = levelId;
            CreatedAtUtc = createdAtUtc;
            Lifetime = new LifetimeStats();
            Boss = new BossState();
            Finds = new Golden.Core.Finds.FindsState();
            _offerLevels = offerLevels;
            _openDoors = openDoors;
        }

        /// <summary>The campaign's id, a GUID in "D" format.</summary>
        public string CampaignId { get; }

        /// <summary>The level this state belongs to.</summary>
        public LevelId LevelId { get; }

        /// <summary>When the campaign started.</summary>
        public DateTimeOffset CreatedAtUtc { get; }

        /// <summary>Seconds of unpaused play.</summary>
        public double ActivePlaytimeSeconds { get; internal set; }

        /// <summary>Each zone's state, by id.</summary>
        public IReadOnlyDictionary<ZoneId, ZoneState> Zones { get; }

        /// <summary>Owned and equipped tools.</summary>
        public LoadoutState Loadout { get; }

        /// <summary>The carried container.</summary>
        public ContainerState Container { get; }

        /// <summary>Coins and carried hair.</summary>
        public WalletState Wallet { get; }

        /// <summary>Campaign totals.</summary>
        public LifetimeStats Lifetime { get; }

        /// <summary>The final battle's attempts and the campaign's completion (docs/specs/27-final-boss.md rule 3.10).</summary>
        public BossState Boss { get; }

        /// <summary>The finds in the hair: roll progress, the first coin and the finds waiting on the floor.</summary>
        public Golden.Core.Finds.FindsState Finds { get; }

        /// <summary>Each market offer's level, by id: the number of times it was bought.</summary>
        public IReadOnlyDictionary<CatalogItemId, int> OfferLevels => _offerLevels;

        internal Dictionary<CatalogItemId, int> MutableOfferLevels => _offerLevels;

        /// <summary>The open doors, in ordinal id order; a door never closes once open (docs/specs/13-doors.md rule 3.1.3).</summary>
        public IReadOnlyCollection<DoorId> OpenDoors => _openDoors;

        internal SortedSet<DoorId> MutableOpenDoors => _openDoors;

        /// <summary>The starting state for <paramref name="definition"/>.</summary>
        public static GameState CreateNew(GameDefinition definition, IClock clock, IRandom random) =>
            new GameState(
                random.NextGuid().ToString("D"),
                definition.Level.Id,
                clock.UtcNow,
                definition.Level.Zones.Items.ToDictionary(zone => zone.Id, zone => new ZoneState(zone.InitialHair)),
                new LoadoutState(new[] { definition.Level.StartingEquipmentId }, definition.Level.StartingEquipmentId),
                new ContainerState(definition.Level.StartingContainerId, 0),
                new WalletState(definition.Economy.StartingCoins, 0),
                definition.Market.Items.ToDictionary(offer => offer.Common.Id, offer => 0),
                new SortedSet<DoorId>());
    }
}
