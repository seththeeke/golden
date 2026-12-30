using System;
using Golden.Core.Containers;
using Golden.Core.Session;
using Golden.Runtime.Hud;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Containers
{
    /// <summary>Shows a message for each container threshold the player crosses (docs/specs/06-container.md rule 10).</summary>
    public sealed class ContainerMessages : MonoBehaviour, IGameRootConsumer
    {
        [SerializeField] private HudController? hud;

        private IDisposable? _subscription;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _subscription?.Dispose();
            _subscription = session.Events.Subscribe<ContainerThresholdReached>(OnThreshold);
        }

        /// <summary>Sets the HUD; for tests and the playground builder.</summary>
        internal void Configure(HudController? hudController) => hud = hudController;

        private void OnThreshold(ContainerThresholdReached reached)
        {
            if (hud != null)
            {
                hud.ShowMessage(GameText.ContainerWarning(reached.Threshold));
            }
        }

        private void OnDestroy() => _subscription?.Dispose();
    }
}
