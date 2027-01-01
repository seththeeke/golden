using System.Collections.Generic;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>
    /// Tells the scene's <see cref="HairField"/> which rooms' hair draws (docs/specs/28-hair-at-scale.md rule 3.1.4): the room the
    /// camera stands in, and every room reached from it through an open door or a doorway with no door, so the whole room the player is
    /// in always shows and the next room's hair is there the moment its door opens. Rooms are the scene's <see cref="HairRoomVolume"/>
    /// volumes; level rooms with none lie outdoors and open onto each other.
    /// </summary>
    public sealed class HairRevealer : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How far apart two room volumes may be, across a wall, and still meet.</summary>
        public const float WallGapMeters = 0.8f;

        /// <summary>How far two meeting volumes must run side by side to share a doorway.</summary>
        public const float SharedWallMeters = 0.6f;

        private const string Outdoors = "";

        private readonly List<HairRoomVolume> _rooms = new List<HairRoomVolume>();
        private readonly Dictionary<string, List<string>> _openLinks = new Dictionary<string, List<string>>();
        private readonly List<(Golden.Core.Ids.DoorId Door, string From, string To)> _doors = new List<(Golden.Core.Ids.DoorId, string, string)>();
        private readonly HashSet<string> _outdoorRooms = new HashSet<string>();
        private readonly HashSet<string> _revealed = new HashSet<string>();
        private readonly Queue<string> _frontier = new Queue<string>();
        private GameSession? _session;
        private HairField? _field;
        private string? _current;

        /// <summary>The room the camera stood in last frame, or null before it first stood in one.</summary>
        public string? CurrentRoom => _current;

        /// <summary>The rooms whose hair draws.</summary>
        public IReadOnlyCollection<string> Revealed => _revealed;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            _rooms.Clear();
            foreach (var room in FindObjectsByType<HairRoomVolume>(FindObjectsInactive.Exclude))
            {
                if (room.gameObject.scene == gameObject.scene)
                {
                    _rooms.Add(room);
                }
            }

            _doors.Clear();
            foreach (var door in session.Definition.Level.Doors.Items)
            {
                _doors.Add((door.Id, door.FromRoom.Value, door.ToRoom.Value));
            }

            _outdoorRooms.Clear();
            foreach (var room in session.Definition.Level.Rooms.Items)
            {
                if (_rooms.TrueForAll(r => r.RoomId != room.Id.Value))
                {
                    _outdoorRooms.Add(room.Id.Value);
                }
            }

            BuildOpenLinks();
            _field = HairField.For(gameObject);
            _current = null;
            Reveal();
        }

        /// <summary>The room whose volume holds <paramref name="point"/>, <see cref="Outdoors"/> outside every volume, or null in a scene with none.</summary>
        internal string? RoomAt(Vector3 point)
        {
            if (_rooms.Count == 0)
            {
                return null;
            }

            foreach (var room in _rooms)
            {
                Bounds(room, out var lo, out var hi);
                if (point.x >= lo.x - 0.25f && point.x <= hi.x + 0.25f && point.z >= lo.z - 0.25f && point.z <= hi.z + 0.25f && point.y >= lo.y - 1f && point.y <= hi.y + 1f)
                {
                    return room.RoomId;
                }
            }

            return Outdoors;
        }

        private void LateUpdate()
        {
            if (_session == null || _field == null)
            {
                return;
            }

            var camera = Camera.main;
            if (camera != null)
            {
                var at = RoomAt(camera.transform.position);
                // In a doorway, between two volumes, the last room still counts.
                if (at != null && (at.Length > 0 || _current == null || _outdoorRooms.Count > 0))
                {
                    _current = at;
                }
            }

            Reveal();
        }

        private void Reveal()
        {
            if (_field == null || _session == null)
            {
                return;
            }

            if (_rooms.Count == 0 || _current == null)
            {
                _field.SetRevealedRooms(null);
                return;
            }

            _revealed.Clear();
            _frontier.Clear();
            if (_current.Length == 0)
            {
                foreach (var room in _outdoorRooms)
                {
                    Visit(room);
                }
            }
            else
            {
                Visit(_current);
            }

            while (_frontier.Count > 0)
            {
                var room = _frontier.Dequeue();
                if (_openLinks.TryGetValue(room, out var links))
                {
                    foreach (var next in links)
                    {
                        Visit(next);
                    }
                }

                foreach (var (door, from, to) in _doors)
                {
                    if ((from == room || to == room) && _session.Doors.IsOpen(door))
                    {
                        Visit(from == room ? to : from);
                    }
                }

                if (_outdoorRooms.Contains(room))
                {
                    foreach (var outdoor in _outdoorRooms)
                    {
                        Visit(outdoor);
                    }
                }
            }

            _field.SetRevealedRooms(_revealed);
        }

        private void Visit(string room)
        {
            if (_revealed.Add(room))
            {
                _frontier.Enqueue(room);
            }
        }

        /// <summary>Rooms whose volumes meet across a wall with no door between them share a doorway or an open span.</summary>
        private void BuildOpenLinks()
        {
            _openLinks.Clear();
            for (var i = 0; i < _rooms.Count; i++)
            {
                for (var j = i + 1; j < _rooms.Count; j++)
                {
                    var a = _rooms[i];
                    var b = _rooms[j];
                    if (a.RoomId == b.RoomId || Doored(a.RoomId, b.RoomId) || !Meet(a, b))
                    {
                        continue;
                    }

                    Link(a.RoomId, b.RoomId);
                    Link(b.RoomId, a.RoomId);
                }
            }
        }

        private bool Doored(string a, string b) => _doors.Exists(d => (d.From == a && d.To == b) || (d.From == b && d.To == a));

        private static bool Meet(HairRoomVolume a, HairRoomVolume b)
        {
            Bounds(a, out var aLo, out var aHi);
            Bounds(b, out var bLo, out var bHi);
            var gapX = Mathf.Max(aLo.x - bHi.x, bLo.x - aHi.x);
            var gapZ = Mathf.Max(aLo.z - bHi.z, bLo.z - aHi.z);
            return (gapX <= WallGapMeters && -gapZ >= SharedWallMeters) || (gapZ <= WallGapMeters && -gapX >= SharedWallMeters);
        }

        private static void Bounds(HairRoomVolume room, out Vector3 lo, out Vector3 hi)
        {
            // The builders write a room's interior in world coordinates.
            var min = room.InteriorMin;
            var max = room.InteriorMax;
            lo = Vector3.Min(min, max);
            hi = Vector3.Max(min, max);
        }

        private void Link(string from, string to)
        {
            if (!_openLinks.TryGetValue(from, out var links))
            {
                links = new List<string>();
                _openLinks[from] = links;
            }

            links.Add(to);
        }
    }
}
