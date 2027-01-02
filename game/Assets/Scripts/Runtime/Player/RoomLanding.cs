using UnityEngine;

namespace Golden.Runtime.Player
{
    /// <summary>Where the developer panel's <c>Rooms</c> commands set the player down in one room: this object's position, facing its yaw (docs/specs/30-room-hair.md rule 3.3).</summary>
    public sealed class RoomLanding : MonoBehaviour
    {
        [SerializeField] private string roomId = string.Empty;

        /// <summary>The level room the landing stands in.</summary>
        public string RoomId => roomId;

        /// <summary>Sets the room; for builders and tests.</summary>
        internal void Configure(string room) => roomId = room;

        /// <summary>Moves <paramref name="motor"/> here at rest and turns <paramref name="look"/> to face the landing's yaw, level.</summary>
        public void Land(PlayerMotor motor, PlayerLook? look)
        {
            motor.Teleport(transform.position);
            if (look != null)
            {
                look.SetAim(transform.eulerAngles.y, 0f);
            }
        }
    }
}
