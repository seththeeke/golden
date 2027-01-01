using Golden.Core.Session;
using Golden.Runtime.Interaction;
using Golden.Runtime.Pantry;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Stations
{
    /// <summary>The cabinet that opens the pantry panel (docs/specs/08-pantry-and-upgrades.md rule 3.3.1).</summary>
    public sealed class PantryStation : MonoBehaviour, IInteractable, IGameRootConsumer
    {
        [SerializeField] private PantryPanel? panel;

        /// <summary>The panel this station opens; null until wired.</summary>
        public PantryPanel? Panel => panel;

        /// <summary>The scenario id of this station (docs/specs/11-playground.md rule 3.3.5).</summary>
        public string StationId => "pantry";

        /// <inheritdoc/>
        public string Prompt => GameText.OpenPantry;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
        }

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            reason = string.Empty;
            return true;
        }

        /// <inheritdoc/>
        public void Interact()
        {
            if (panel != null)
            {
                panel.Open();
            }
        }
    }
}
