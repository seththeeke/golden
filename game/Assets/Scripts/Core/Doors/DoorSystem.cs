using System.Collections.Generic;
using System.Linq;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Doors
{
    /// <summary>Opens the level's doors and keeps them open (docs/specs/13-doors.md rules 3.1 and 3.2), and holds gated doors shut until the level is clean enough (docs/specs/27-final-boss.md rule 3.1).</summary>
    public sealed class DoorSystem
    {
        private readonly GameDefinition _definition;
        private readonly GameState _state;
        private readonly HairWorld _hair;
        private readonly IGameEvents _events;
        private readonly List<DoorDefinition> _gatesWaiting = new List<DoorDefinition>();

        /// <summary>Creates the system over <paramref name="state"/>; a closed gated door already reached when the session starts never publishes <see cref="DoorGateReached"/>.</summary>
        public DoorSystem(GameDefinition definition, GameState state, HairWorld hair, IGameEvents events)
        {
            _definition = definition;
            _state = state;
            _hair = hair;
            _events = events;
            var cleanliness = hair.OverallCleanliness;
            foreach (var door in definition.Level.Doors.Items.OrderBy(d => d.Id))
            {
                if (door.RequiredCleanliness > 0 && !state.MutableOpenDoors.Contains(door.Id) && cleanliness < door.RequiredCleanliness)
                {
                    _gatesWaiting.Add(door);
                }
            }

            if (_gatesWaiting.Count > 0)
            {
                events.Subscribe<HairCollected>(_ => CheckGates());
            }
        }

        /// <summary>True when <paramref name="door"/> is open; throws <see cref="KeyNotFoundException"/> for an unknown door.</summary>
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

            if (definition.BlockedBy is ZoneId zone && _hair.IsBlocking(zone))
            {
                return DoorRefusal.BLOCKED_BY_HAIR;
            }

            return definition.RequiredCleanliness > 0 && _hair.OverallCleanliness < definition.RequiredCleanliness ? DoorRefusal.HOUSE_NOT_CLEAN : DoorRefusal.NONE;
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

        /// <summary>Opens every closed door in ordinal id order, whatever its hair or gate.</summary>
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

        private void CheckGates()
        {
            if (_gatesWaiting.Count == 0)
            {
                return;
            }

            var cleanliness = _hair.OverallCleanliness;
            for (var i = 0; i < _gatesWaiting.Count; i++)
            {
                var door = _gatesWaiting[i];
                if (cleanliness >= door.RequiredCleanliness)
                {
                    _gatesWaiting.RemoveAt(i--);
                    if (!_state.MutableOpenDoors.Contains(door.Id))
                    {
                        _events.Publish(new DoorGateReached(door.Id));
                    }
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
