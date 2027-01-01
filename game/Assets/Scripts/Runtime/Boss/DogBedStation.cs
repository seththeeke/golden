using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Runtime.Interaction;
using Golden.Runtime.Text;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Boss
{
    /// <summary>The giant dog bed: E begins the final battle, and during a skippable intro E skips it (docs/specs/27-final-boss.md rules 3.2.6, 3.4.1 and 3.4.3).</summary>
    public sealed class DogBedStation : MonoBehaviour, IInteractable, IGameRootConsumer
    {
        [SerializeField] private Transform? player;

        private GameSession? _session;

        /// <summary>The scenario id of this station.</summary>
        public string StationId => "dog-bed";

        /// <inheritdoc/>
        public string Prompt => _session != null && _session.Boss.CanSkipIntro ? GameText.Skip : GameText.BeginFinalBattle;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            reason = string.Empty;
            if (_session == null)
            {
                return false;
            }

            var boss = _session.Boss;
            return boss.CanSkipIntro || boss.Check(PlayerPosition()) == BossRefusal.NONE;
        }

        /// <inheritdoc/>
        public void Interact()
        {
            if (_session == null)
            {
                return;
            }

            var boss = _session.Boss;
            if (boss.CanSkipIntro)
            {
                boss.SkipIntro();
            }
            else
            {
                boss.TryBegin(PlayerPosition());
            }
        }

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(Transform? playerTransform) => player = playerTransform;

        private Numerics.Vector3 PlayerPosition()
        {
            var position = player != null ? player.position : transform.position;
            return new Numerics.Vector3(position.x, position.y, position.z);
        }
    }
}
