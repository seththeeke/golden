using Golden.Runtime.Interaction;
using UnityEngine;

namespace Golden.Runtime.Tests.Interaction
{
    /// <summary>A station for tests: counts <see cref="Interact"/> calls, with a settable prompt, result and reason.</summary>
    public sealed class TestInteractable : MonoBehaviour, IInteractable
    {
        /// <inheritdoc/>
        public string Prompt { get; set; } = "Test";

        /// <summary>What <see cref="CanInteract"/> returns.</summary>
        public bool Usable { get; set; } = true;

        /// <summary>The reason <see cref="CanInteract"/> gives when not usable.</summary>
        public string Reason { get; set; } = "Not now";

        /// <summary>How many times <see cref="Interact"/> ran.</summary>
        public int InteractCount { get; private set; }

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            reason = Usable ? string.Empty : Reason;
            return Usable;
        }

        /// <inheritdoc/>
        public void Interact() => InteractCount++;
    }
}
