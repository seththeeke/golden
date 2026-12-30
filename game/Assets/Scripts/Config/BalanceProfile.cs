using UnityEngine;

namespace Golden.Config
{
    /// <summary>Every balance value of a level, grouped by system.</summary>
    [CreateAssetMenu(menuName = "Golden/Balance Profile")]
    public sealed class BalanceProfile : ScriptableObject
    {
        [SerializeField] private PlayerConfig? player;

        /// <summary>The player's values.</summary>
        public PlayerConfig? Player => player;

        /// <summary>Sets the references; for tests and asset builders.</summary>
        internal void Configure(PlayerConfig? playerConfig)
        {
            player = playerConfig;
        }
    }
}
