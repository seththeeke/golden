using Golden.Core.Session;
using Golden.Runtime.Interaction;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Stations
{
    /// <summary>The bin the player deposits hair into for coins (docs/specs/07-economy-and-disposal.md rules 3.4.1 and 3.4.2).</summary>
    public sealed class GarbageBinStation : MonoBehaviour, IInteractable, IGameRootConsumer
    {
        private GameSession? _session;

        /// <summary>The scenario id of this station (docs/specs/11-playground.md rule 3.3.5).</summary>
        public string StationId => "garbage-bin";

        /// <inheritdoc/>
        public string Prompt => GameText.DepositPrompt(_session == null ? 0 : _session.Container.ContentsHair);

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            if (_session == null || !(_session.Container.ContentsHair > 0))
            {
                reason = GameText.ContainerEmpty;
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <inheritdoc/>
        public void Interact() => _session?.Economy.Deposit();
    }
}
