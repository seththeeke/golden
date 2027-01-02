using Golden.Core.Session;
using Golden.Runtime.Player;
using UnityEngine;

namespace Golden.Runtime.Finds
{
    /// <summary>Pulls each settled find within reach of the player to them and picks it up (docs/specs/32-hair-finds.md rule 3.5).</summary>
    public sealed class FindPickup : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The largest height between the player's feet and a find it pulls in.</summary>
        public const float MagnetHeightMeters = 1.5f;

        [SerializeField] private FindSpawner? spawner;
        [SerializeField] private PlayerInputReader? input;

        private readonly System.Collections.Generic.List<FindVisual> _starting = new System.Collections.Generic.List<FindVisual>();
        private GameSession? _session;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Sets every reference; for the scene builders and tests.</summary>
        internal void Configure(FindSpawner? findSpawner, PlayerInputReader? reader)
        {
            spawner = findSpawner;
            input = reader;
        }

        private void Update()
        {
            var session = _session;
            var player = spawner != null ? spawner.Player : null;
            if (session == null || spawner == null || player == null || session.Paused || (input != null && input.HasUiOwner))
            {
                return;
            }

            var reach = (float)session.Definition.Finds.MagnetMeters;
            var feet = player.position;
            _starting.Clear();
            foreach (var visual in spawner.Visuals.Values)
            {
                if (visual == null || !visual.Pickable)
                {
                    continue;
                }

                var offset = visual.transform.position - feet;
                var height = Mathf.Abs(offset.y);
                offset.y = 0f;
                if (offset.magnitude <= reach && height <= MagnetHeightMeters)
                {
                    _starting.Add(visual);
                }
            }

            foreach (var visual in _starting)
            {
                var id = visual.Id;
                var rest = visual.RestPoint;
                visual.Fly(player, () =>
                {
                    if (!session.Finds.Collect(id) && visual != null)
                    {
                        visual.Drop(rest);
                    }
                });
            }
        }
    }
}
