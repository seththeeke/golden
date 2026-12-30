using System;
using Golden.Core.Session;
using Golden.Runtime.Hud;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Interaction
{
    /// <summary>Finds the station the player looks at, highlights it, shows its prompt and calls it on E (docs/specs/03-interaction.md rules 1 to 6).</summary>
    public sealed class InteractionScanner : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The <c>Environment</c> layer (docs/specs/00-foundation.md, FND-1).</summary>
        public const int EnvironmentLayer = 6;

        /// <summary>The <c>Station</c> layer (docs/specs/00-foundation.md, FND-1).</summary>
        public const int StationLayer = 7;

        private const int FocusMask = (1 << EnvironmentLayer) | (1 << StationLayer);

        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private HudController? hud;

        private GameSession? _session;
        private IInteractable? _focused;
        private InteractableHighlight? _focusedHighlight;
        private string? _promptSource;
        private string _promptText = string.Empty;

        /// <summary>Raised with the new focus, or null, whenever the focus changes.</summary>
        public event Action<IInteractable?>? FocusChanged;

        /// <summary>The station in focus, or null.</summary>
        public IInteractable? Focused => _focused;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        private void Update()
        {
            if (_session == null || input == null)
            {
                return;
            }

            SetFocus(_session.Paused || input.HasUiOwner ? null : Scan(_session));
            UpdatePrompt();

            if (_focused != null && input.Input.Gameplay.Interact.WasPressedThisFrame() && _focused.CanInteract(out _))
            {
                _focused.Interact();
            }
        }

        private void OnDisable() => SetFocus(null);

        private IInteractable? Scan(GameSession session)
        {
            if (look == null)
            {
                return null;
            }

            var view = look.ViewCamera;
            if (view == null)
            {
                return null;
            }

            var origin = view.transform;
            var reach = (float)session.Definition.Player.InteractDistanceMeters;
            if (!Physics.Raycast(origin.position, origin.forward, out var hit, reach, FocusMask, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            return hit.collider.gameObject.layer == StationLayer ? hit.collider.GetComponentInParent<IInteractable>() : null;
        }

        private void SetFocus(IInteractable? next)
        {
            if (ReferenceEquals(next, _focused))
            {
                return;
            }

            if (_focusedHighlight != null)
            {
                _focusedHighlight.SetHighlighted(false);
            }

            _focused = next;
            _focusedHighlight = next is Component component ? component.GetComponent<InteractableHighlight>() : null;
            if (_focusedHighlight != null)
            {
                _focusedHighlight.SetHighlighted(true);
            }

            FocusChanged?.Invoke(next);
        }

        private void UpdatePrompt()
        {
            if (hud == null)
            {
                return;
            }

            if (_focused == null)
            {
                hud.SetPrompt(null, false);
            }
            else if (_focused.CanInteract(out var reason))
            {
                hud.SetPrompt(InteractPrompt(_focused.Prompt), true);
            }
            else
            {
                hud.SetPrompt(reason, false);
            }
        }

        /// <summary>Builds the prompt string only when the station's prompt changes, so a steady focus allocates nothing per frame.</summary>
        private string InteractPrompt(string prompt)
        {
            if (!string.Equals(prompt, _promptSource, StringComparison.Ordinal))
            {
                _promptSource = prompt;
                _promptText = GameText.InteractPrompt(prompt);
            }

            return _promptText;
        }

        /// <summary>Sets the serialized references; for tests.</summary>
        internal void Configure(PlayerInputReader? reader, PlayerLook? playerLook, HudController? hudController)
        {
            input = reader;
            look = playerLook;
            hud = hudController;
        }
    }
}
