using UnityEngine;

namespace Golden.Config
{
    /// <summary>Every balance value of a level, grouped by system.</summary>
    [CreateAssetMenu(menuName = "Golden/Balance Profile")]
    public sealed class BalanceProfile : ScriptableObject
    {
        [SerializeField] private PlayerConfig? player;
        [SerializeField] private HairWorldConfig? hairWorld;

        /// <summary>The player's values.</summary>
        public PlayerConfig? Player => player;

        /// <summary>The hair world's rules.</summary>
        public HairWorldConfig? HairWorld => hairWorld;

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
