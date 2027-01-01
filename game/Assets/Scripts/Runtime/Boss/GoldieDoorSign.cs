using Golden.Runtime.Doors;
using Golden.Runtime.Interaction;
using UnityEngine;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// Goldie's sign on its rope hook: looking at it answers for Goldie's door, so while the door refuses with <c>HOUSE_NOT_CLEAN</c>
    /// the prompt shows the sign's two lines and E does nothing, and once the gate is reached E opens the door
    /// (docs/specs/27-final-boss.md rules 3.1.5 and 3.1.6).
    /// </summary>
    public sealed class GoldieDoorSign : MonoBehaviour, IInteractable
    {
        [SerializeField] private DoorStation? door;

        /// <summary>The door the sign hangs on.</summary>
        public DoorStation? Door => door;

        /// <inheritdoc/>
        public string Prompt => door != null ? door.Prompt : string.Empty;

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            if (door == null)
            {
                reason = string.Empty;
                return false;
            }

            return door.CanInteract(out reason);
        }

        /// <inheritdoc/>
        public void Interact()
        {
            if (door != null)
            {
                door.Interact();
            }
        }

        /// <summary>Sets the door; for tests and the builders.</summary>
        internal void Configure(DoorStation? station) => door = station;
    }
}
