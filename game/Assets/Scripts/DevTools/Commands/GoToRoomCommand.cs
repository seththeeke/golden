using System;
using Golden.DevTools.Panel;
using Golden.Runtime.Player;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>Rooms / Go to a room: sets the player down at the room's <see cref="RoomLanding"/>, past its door and clear of its hair, whatever its doors and hair (docs/specs/30-room-hair.md rule 3.3).</summary>
    public sealed class GoToRoomCommand : IDevCommand
    {
        /// <summary>The panel section of the room commands.</summary>
        public const string RoomsGroup = "Rooms";

        private readonly string _room;

        /// <summary>A command for <paramref name="room"/>, labelled <paramref name="label"/>.</summary>
        public GoToRoomCommand(string room, string label)
        {
            _room = room;
            Name = label;
        }

        /// <inheritdoc/>
        public string Group => RoomsGroup;

        /// <inheritdoc/>
        public string Name { get; }

        /// <summary>The level room the command lands in.</summary>
        public string Room => _room;

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            RoomLanding? landing = null;
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<RoomLanding>(FindObjectsInactive.Exclude))
            {
                if (candidate.RoomId == _room)
                {
                    landing = candidate;
                    break;
                }
            }

            if (landing == null)
            {
                throw new InvalidOperationException($"the scene has no landing in {_room}");
            }

            var motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            if (motor == null)
            {
                throw new InvalidOperationException("the scene has no PlayerMotor");
            }

            landing.Land(motor, UnityEngine.Object.FindAnyObjectByType<PlayerLook>());
        }
    }
}
