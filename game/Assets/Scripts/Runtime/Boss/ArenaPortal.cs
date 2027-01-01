using Golden.Runtime.Player;
using UnityEngine;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// A portal at the end of Goldie's passage or behind the arena's entrance: walking into its box fades to black over 0.3 s, moves the
    /// player to <see cref="Destination"/> facing its forward, and fades back in over 0.3 s; ignored while its gate is closed
    /// (docs/specs/27-final-boss.md rules 3.2.1 and 3.2.7).
    /// </summary>
    /// <remarks>Tests the player's position against the box each frame rather than relying on trigger messages, so a teleport never re-enters it by accident.</remarks>
    public sealed class ArenaPortal : MonoBehaviour
    {
        /// <summary>The fade out and the fade back in, each (rule 3.2.1).</summary>
        public const float FadeSeconds = 0.3f;

        [SerializeField] private BoxCollider? area;
        [SerializeField] private Transform? destination;
        [SerializeField] private PlayerMotor? motor;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private ScreenFader? fader;

        private bool _travelling;

        /// <summary>Where the portal sends the player; its forward is the facing on arrival.</summary>
        public Transform? Destination => destination;

        /// <summary>True while an attempt runs and the portal's gate is shut; set by <see cref="BossDriver"/>.</summary>
        public bool GateClosed { get; set; }

        /// <summary>True from the moment the player enters until the fade back in starts.</summary>
        public bool IsTravelling => _travelling;

        /// <summary>Moves the player to <see cref="Destination"/> at once, facing its forward, with no fade.</summary>
        public void SendPlayer()
        {
            if (destination == null || motor == null)
            {
                return;
            }

            motor.Teleport(destination.position);
            if (look != null)
            {
                look.SetAim(destination.eulerAngles.y, 0f);
            }
        }

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(BoxCollider? box, Transform? target, PlayerMotor? playerMotor, PlayerLook? playerLook, ScreenFader? screenFader)
        {
            area = box;
            destination = target;
            motor = playerMotor;
            look = playerLook;
            fader = screenFader;
        }

        private void Update()
        {
            if (_travelling || GateClosed || area == null || motor == null || destination == null || !PlayerInside(motor.transform.position))
            {
                return;
            }

            _travelling = true;
            if (fader == null)
            {
                Arrive();
                return;
            }

            fader.Cover(Color.black, FadeSeconds, Arrive, FadeSeconds);
        }

        private bool PlayerInside(Vector3 position)
        {
            var local = area!.transform.InverseTransformPoint(position) - area.center;
            var half = area.size / 2f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void Arrive()
        {
            _travelling = false;
            if (!GateClosed)
            {
                SendPlayer();
            }
        }
    }
}
