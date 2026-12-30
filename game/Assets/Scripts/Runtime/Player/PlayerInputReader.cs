using System.Collections.Generic;
using Golden.Runtime.Input;
using UnityEngine;

namespace Golden.Runtime.Player
{
    /// <summary>Owns the player's input and decides which action map is live (docs/specs/02-player-controller.md section 3.2).</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private readonly HashSet<object> _uiOwners = new HashSet<object>();
        private GoldenInput? _input;

        /// <summary>The generated input class; created on first use.</summary>
        public GoldenInput Input => _input ??= new GoldenInput();

        /// <summary>True while any UI owner holds input.</summary>
        public bool HasUiOwner => _uiOwners.Count > 0;

        /// <summary>Hands input to a UI owner; adding one already present does nothing.</summary>
        public void OpenUi(object owner)
        {
            if (_uiOwners.Add(owner))
            {
                Apply();
            }
        }

        /// <summary>Takes input back from a UI owner; removing one absent does nothing.</summary>
        public void CloseUi(object owner)
        {
            if (_uiOwners.Remove(owner))
            {
                Apply();
            }
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            Input.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy() => _input?.Dispose();

        private void Apply()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (HasUiOwner)
            {
                Input.Gameplay.Disable();
                Input.UI.Enable();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Input.UI.Disable();
                Input.Gameplay.Enable();
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
