using Golden.Core.Session;
using Golden.Runtime.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Golden.Runtime.Collection
{
    /// <summary>Equips tools from the number keys and the mouse wheel (docs/specs/05-collection-and-equipment.md rule 3.5.7).</summary>
    public sealed class EquipmentSwitcher : MonoBehaviour, IGameRootConsumer
    {
        [SerializeField] private PlayerInputReader? input;

        private GameSession? _session;
        private InputAction[]? _slots;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Sets the input reader; for tests and the playground builder.</summary>
        internal void Configure(PlayerInputReader? reader) => input = reader;

        private void Update()
        {
            if (_session == null || input == null || _session.Paused || input.HasUiOwner)
            {
                return;
            }

            var gameplay = input.Input.Gameplay;
            var slots = _slots ??= new[]
            {
                gameplay.EquipSlot1, gameplay.EquipSlot2, gameplay.EquipSlot3, gameplay.EquipSlot4,
                gameplay.EquipSlot5, gameplay.EquipSlot6, gameplay.EquipSlot7, gameplay.EquipSlot8,
            };
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].WasPressedThisFrame())
                {
                    _session.Loadout.EquipSlot(i + 1);
                    return;
                }
            }

            if (gameplay.EquipNext.WasPressedThisFrame())
            {
                _session.Loadout.EquipNext();
            }
            else if (gameplay.EquipPrevious.WasPressedThisFrame())
            {
                _session.Loadout.EquipPrevious();
            }
        }
    }
}
