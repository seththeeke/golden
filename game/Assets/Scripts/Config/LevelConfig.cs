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

        /// <summary>The level's id string.</summary>
        public string LevelId => levelId;

        /// <summary>The level's name shown to the player.</summary>
        public string DisplayName => displayName;

        /// <summary>The save slot name.</summary>
        public string SaveSlot => saveSlot;

        /// <summary>The level's balance values.</summary>
        public BalanceProfile? BalanceProfile => balanceProfile;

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
