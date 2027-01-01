using System;
using System.Collections.Generic;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>A level: its id, name, save slot and balance profile.</summary>
    [CreateAssetMenu(menuName = "Golden/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        [SerializeField] private string levelId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private string saveSlot = "";
        [SerializeField] private BalanceProfile? balanceProfile;
        [SerializeField] private RoomEntry[] rooms = Array.Empty<RoomEntry>();
        [SerializeField] private EquipmentConfig? startingEquipment;
        [SerializeField] private ContainerConfig? startingContainer;
        [SerializeField] private float startingCoins;
        [SerializeField] private BossConfig? boss;

        /// <summary>The level's id string.</summary>
        public string LevelId => levelId;

        /// <summary>The level's name shown to the player.</summary>
        public string DisplayName => displayName;

        /// <summary>The save slot name.</summary>
        public string SaveSlot => saveSlot;

        /// <summary>The level's balance values.</summary>
        public BalanceProfile? BalanceProfile => balanceProfile;

        /// <summary>The level's rooms.</summary>
        public IReadOnlyList<RoomEntry> Rooms => rooms;

        /// <summary>The tool a new game owns and equips.</summary>
        public EquipmentConfig? StartingEquipment => startingEquipment;

        /// <summary>The container a new game carries.</summary>
        public ContainerConfig? StartingContainer => startingContainer;

        /// <summary>The balance of a new game.</summary>
        public float StartingCoins => startingCoins;

        /// <summary>The level's final battle, or null (docs/specs/27-final-boss.md section 5).</summary>
        public BossConfig? Boss => boss;

        /// <summary>Sets the final battle; for tests and asset builders.</summary>
        internal void ConfigureBoss(BossConfig? config)
        {
            boss = config;
        }

        /// <summary>Sets the starting coins; for tests and asset builders.</summary>
        internal void ConfigureStartingCoins(float coins)
        {
            startingCoins = coins;
        }

        /// <summary>Sets the starting container; for tests and asset builders.</summary>
        internal void ConfigureStartingContainer(ContainerConfig? container)
        {
            startingContainer = container;
        }

        /// <summary>Sets the starting tool; for tests and asset builders.</summary>
        internal void ConfigureStartingEquipment(EquipmentConfig? tool)
        {
            startingEquipment = tool;
        }

        /// <summary>Sets the rooms; for tests and asset builders.</summary>
        internal void ConfigureRooms(RoomEntry[] entries)
        {
            rooms = entries;
        }

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(string id, string name, string slot, BalanceProfile? balance)
        {
            levelId = id;
            displayName = name;
            saveSlot = slot;
            balanceProfile = balance;
        }
    }
}
