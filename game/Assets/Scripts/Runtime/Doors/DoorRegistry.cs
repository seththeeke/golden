using System;
using System.Collections.Generic;
using Golden.Core.Doors;
using UnityEngine;

namespace Golden.Runtime.Doors
{
    /// <summary>Every door in the scene, for the composition root (docs/specs/13-doors.md section 6).</summary>
    public sealed class DoorRegistry : MonoBehaviour
    {
        [SerializeField] private DoorAuthoring[] doors = Array.Empty<DoorAuthoring>();

        /// <summary>The authored doors.</summary>
        public IReadOnlyList<DoorAuthoring> Doors => doors;

        /// <summary>The definition of every authored door; with <paramref name="hair"/> false every <c>BlockedBy</c> is dropped (docs/specs/04-hair-world.md rule 3.9.3) and every required cleanliness kept, which a level with no zones meets at once.</summary>
        public IReadOnlyList<DoorDefinition> CollectDefinitions(bool hair)
        {
            var definitions = new List<DoorDefinition>(doors.Length);
            foreach (var door in doors)
            {
                if (door == null)
                {
                    continue;
                }

                var definition = door.ToDefinition();
                definitions.Add(hair
                    ? definition
                    : new DoorDefinition(definition.Id, definition.DisplayName, definition.FromRoom, definition.ToRoom, null, definition.RequiredCleanliness));
            }

            return definitions;
        }

        /// <summary>Sets the doors; for tests and the playground builder.</summary>
        internal void SetDoors(DoorAuthoring[] authored) => doors = authored;
    }
}
