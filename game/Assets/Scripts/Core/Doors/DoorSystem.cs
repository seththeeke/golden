using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Doors
{
    /// <summary>Opens the level's doors and keeps them open (docs/specs/13-doors.md rules 3.1 and 3.2).</summary>
    public sealed class DoorSystem
    {
        private readonly GameDefinition _definition;
        private readonly GameState _state;
        private readonly HairWorld _hair;
        private readonly IGameEvents _events;

        /// <summary>Creates the system over <paramref name="state"/>.</summary>
        public DoorSystem(GameDefinition definition, GameState state, HairWorld hair, IGameEvents events)
        {
            _definition = definition;
            _state = state;
            _hair = hair;
            _events = events;
        }

        /// <summary>True when <paramref name="door"/> is open; throws <see cref="System.Collections.Generic.KeyNotFoundException"/> for an unknown door.</summary>
        public bool IsOpen(DoorId door)
        {
            _ = Door(door);
            return _state.MutableOpenDoors.Contains(door);
        }

        /// <summary>Why <paramref name="door"/> would not open now, or <see cref="DoorRefusal.NONE"/>.</summary>
        public DoorRefusal Check(DoorId door)
        {
            var definition = Door(door);
            if (_state.MutableOpenDoors.Contains(door))
            {
                return DoorRefusal.ALREADY_OPEN;
            }

            return definition.BlockedBy is ZoneId zone && _hair.IsBlocking(zone) ? DoorRefusal.BLOCKED_BY_HAIR : DoorRefusal.NONE;
        }

        /// <summary>Opens <paramref name="door"/> when <see cref="Check"/> allows it; returns the refusal either way.</summary>
        public DoorRefusal Open(DoorId door)
        {
            var refusal = Check(door);
            if (refusal == DoorRefusal.NONE)
            {
                OpenNow(door);
            }

            return refusal;
        }

        /// <summary>Opens every closed door in ordinal id order, whatever its hair.</summary>
        public void DevOpenAll()
        {
            foreach (var door in _definition.Level.Doors.Items.Select(d => d.Id).OrderBy(id => id))
            {
                if (!_state.MutableOpenDoors.Contains(door))
                {
                    OpenNow(door);
                }
            }
        }

        private void OpenNow(DoorId door)
        {
            _state.MutableOpenDoors.Add(door);
            _events.Publish(new DoorOpened(door));
        }

        private DoorDefinition Door(DoorId door) => _definition.Level.Doors[door];
    }
}
