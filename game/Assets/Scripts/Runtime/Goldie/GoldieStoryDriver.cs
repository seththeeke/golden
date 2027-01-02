using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Runtime.Architecture;
using UnityEngine;

namespace Golden.Runtime.Goldie
{
    /// <summary>
    /// Feeds <see cref="Golden.Core.Goldie.GoldieStory"/> (docs/specs/20-goldie-story.md): hands it the scene's spots at bind, and every frame
    /// the room the player stands in, read from the scene's <see cref="RoomAuthoring"/> volumes. Outside every volume, or in a doorway between
    /// two, the player stands in no room and she stays put. A spot's blocker stops the player only while she is there.
    /// </summary>
    public sealed class GoldieStoryDriver : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How far past a volume's walls the player still stands in its room.</summary>
        public const float WallMarginMeters = 0.2f;

        [SerializeField] private Transform? player;
        private readonly List<RoomAuthoring> _rooms = new List<RoomAuthoring>();
        private readonly List<GoldieSpotAuthoring> _spots = new List<GoldieSpotAuthoring>();
        private readonly List<GoldieRoomArea> _areas = new List<GoldieRoomArea>();
        private GameSession? _session;

        /// <summary>The room the player stood in last frame, or null.</summary>
        public string? PlayerRoom { get; private set; }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            _rooms.Clear();
            _rooms.AddRange(FindObjectsByType<RoomAuthoring>(FindObjectsInactive.Exclude));
            _areas.Clear();
            _areas.AddRange(FindObjectsByType<GoldieRoomArea>(FindObjectsInactive.Exclude));
            _spots.Clear();
            _spots.AddRange(GetComponentsInChildren<GoldieSpotAuthoring>(true));
            var definitions = new List<Golden.Core.Goldie.GoldieSpotDefinition>();
            foreach (var spot in _spots)
            {
                definitions.Add(spot.ToDefinition());
            }

            session.Goldie.SetSpots(definitions);
            Tick();
        }

        /// <summary>Sets the player; for tests and the builders.</summary>
        internal void Configure(Transform? playerRoot) => player = playerRoot;

        /// <summary>The room whose volume holds <paramref name="point"/>, or null.</summary>
        internal string? RoomAt(Vector3 point)
        {
            foreach (var room in _rooms)
            {
                var lo = Vector3.Min(room.InteriorMin, room.InteriorMax);
                var hi = Vector3.Max(room.InteriorMin, room.InteriorMax);
                if (point.x >= lo.x - WallMarginMeters && point.x <= hi.x + WallMarginMeters && point.z >= lo.z - WallMarginMeters
                    && point.z <= hi.z + WallMarginMeters && point.y >= lo.y - 1f && point.y <= hi.y + 1f)
                {
                    return room.RoomId;
                }
            }

            foreach (var area in _areas)
            {
                if (area.Holds(point))
                {
                    return area.RoomId;
                }
            }

            return null;
        }

        private void Update() => Tick();

        private void Tick()
        {
            if (_session == null || player == null)
            {
                return;
            }

            PlayerRoom = RoomAt(player.position);
            _session.Goldie.EnterRoom(PlayerRoom != null ? new RoomId(PlayerRoom) : null);
            var current = _session.Goldie.Current?.Id;
            foreach (var spot in _spots)
            {
                if (spot.Blocker != null)
                {
                    spot.Blocker.enabled = false;
                }
            }

            // A blocker shared by two spots stands while she is at either.
            foreach (var spot in _spots)
            {
                if (spot.Blocker != null && spot.SpotId == current)
                {
                    spot.Blocker.enabled = true;
                }
            }
        }
    }
}
