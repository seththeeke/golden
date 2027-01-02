using System;
using System.Collections.Generic;
using System.Linq;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Finds;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Persistence
{
    /// <summary>Converts between <see cref="GameState"/> and <see cref="SaveData"/> (docs/specs/09-persistence.md rule 3.1.4).</summary>
    public static class SaveMapper
    {
        /// <summary>The save document of <paramref name="state"/>, written at <paramref name="lastSavedAtUtc"/>.</summary>
        public static SaveData ToSave(GameState state, DateTimeOffset lastSavedAtUtc)
        {
            var data = new SaveData
            {
                SchemaVersion = SaveMigrations.CurrentSchemaVersion,
                CampaignId = state.CampaignId,
                LevelId = state.LevelId.Value,
                CreatedAtUtc = state.CreatedAtUtc,
                LastSavedAtUtc = lastSavedAtUtc,
                ActivePlaytimeSeconds = state.ActivePlaytimeSeconds,
                Wallet = new WalletSave { BalanceCoins = state.Wallet.BalanceCoins, CarryHair = state.Wallet.CarryHair },
                Loadout = new LoadoutSave { Owned = Sorted(state.Loadout.Owned.Select(id => id.Value)), Equipped = state.Loadout.Equipped.Value },
                Container = new ContainerSave { ContainerId = state.Container.ContainerId.Value, ContentsHair = state.Container.ContentsHair },
                OpenDoors = Sorted(state.OpenDoors.Select(id => id.Value)),
                Boss = new BossSave { Attempts = state.Boss.Attempts, CampaignComplete = state.Boss.CampaignComplete },
                Lifetime = new LifetimeSave
                {
                    HairCollected = state.Lifetime.HairCollected,
                    HairDeposited = state.Lifetime.HairDeposited,
                    CoinsEarned = state.Lifetime.CoinsEarned,
                    CoinsSpent = state.Lifetime.CoinsSpent,
                    Deposits = state.Lifetime.Deposits,
                    BossHairCollected = state.Lifetime.BossHairCollected,
                    CoinsFound = state.Lifetime.CoinsFound,
                    FindsCollected = state.Lifetime.FindsCollected,
                },
                Finds = new FindsSave
                {
                    ProgressHair = state.Finds.ProgressHair,
                    FirstCoinProgressHair = state.Finds.FirstCoinProgressHair,
                    FirstCoinGiven = state.Finds.FirstCoinGiven,
                    NextId = state.Finds.NextId,
                    Pending = state.Finds.Pending.Select(find => new FindSave
                    {
                        Id = find.Id,
                        Kind = find.Kind.ToString(),
                        Zone = find.ZoneId.Value,
                        X = find.Position.X,
                        Y = find.Position.Y,
                        Z = find.Position.Z,
                    }).ToList(),
                },
            };
            foreach (var pair in state.OfferLevels)
            {
                data.OfferLevels[pair.Key.Value] = pair.Value;
            }

            foreach (var pair in state.Zones)
            {
                data.Zones[pair.Key.Value] = pair.Value.RemainingHair;
            }

            return data;
        }

        /// <summary>The state held by <paramref name="validData"/>, the <see cref="SaveValidation.Fixed"/> data of a valid document; zones and offers follow the definition's order.</summary>
        public static GameState ToState(SaveData validData, GameDefinition definition)
        {
            var zones = definition.Level.Zones.Items.ToDictionary(zone => zone.Id, zone => new ZoneState(validData.Zones[zone.Id.Value]));
            var offerLevels = definition.Market.Items.ToDictionary(offer => offer.Common.Id, offer => validData.OfferLevels[offer.Common.Id.Value]);
            var state = new GameState(
                validData.CampaignId,
                new LevelId(validData.LevelId),
                validData.CreatedAtUtc,
                zones,
                new LoadoutState(validData.Loadout.Owned.Select(id => new EquipmentId(id)), new EquipmentId(validData.Loadout.Equipped)),
                new ContainerState(new ContainerId(validData.Container.ContainerId), validData.Container.ContentsHair),
                new WalletState(validData.Wallet.BalanceCoins, validData.Wallet.CarryHair),
                offerLevels,
                new SortedSet<DoorId>(validData.OpenDoors.Select(id => new DoorId(id))))
            {
                ActivePlaytimeSeconds = validData.ActivePlaytimeSeconds,
            };
            state.Lifetime.HairCollected = validData.Lifetime.HairCollected;
            state.Lifetime.HairDeposited = validData.Lifetime.HairDeposited;
            state.Lifetime.CoinsEarned = validData.Lifetime.CoinsEarned;
            state.Lifetime.CoinsSpent = validData.Lifetime.CoinsSpent;
            state.Lifetime.Deposits = validData.Lifetime.Deposits;
            state.Lifetime.BossHairCollected = validData.Lifetime.BossHairCollected ?? 0;
            state.Boss.Attempts = validData.Boss.Attempts ?? 0;
            state.Boss.CampaignComplete = validData.Boss.CampaignComplete;
            state.Lifetime.CoinsFound = validData.Lifetime.CoinsFound;
            state.Lifetime.FindsCollected = validData.Lifetime.FindsCollected;
            var finds = state.Finds;
            finds.ProgressHair = validData.Finds.ProgressHair;
            finds.FirstCoinProgressHair = validData.Finds.FirstCoinProgressHair;
            finds.FirstCoinGiven = validData.Finds.FirstCoinGiven;
            finds.NextId = validData.Finds.NextId;
            foreach (var saved in validData.Finds.Pending)
            {
                var kind = (FindKind)Enum.Parse(typeof(FindKind), saved.Kind, false);
                var value = kind == FindKind.BUNDLE ? definition.Finds.BundleValue : definition.Finds.CoinValue;
                var position = new System.Numerics.Vector3((float)saved.X, (float)saved.Y, (float)saved.Z);
                finds.MutablePending.Add(new Find(saved.Id, kind, value, new ZoneId(saved.Zone), position));
            }

            return state;
        }

        private static List<string> Sorted(IEnumerable<string> values)
        {
            var list = values.ToList();
            list.Sort(string.CompareOrdinal);
            return list;
        }
    }
}
