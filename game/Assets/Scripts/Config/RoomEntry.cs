using System;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One room of a level.</summary>
    [Serializable]
    public sealed class RoomEntry
    {
        [SerializeField] private string roomId = "";
        [SerializeField] private string displayName = "";

        /// <summary>An empty entry, for serialization.</summary>
        public RoomEntry()
        {
        }

        /// <summary>An entry with both fields.</summary>
        public RoomEntry(string id, string name)
        {
            roomId = id;
            displayName = name;
        }

        /// <summary>The room's id string.</summary>
        public string RoomId => roomId;

        /// <summary>The room's name shown to the player.</summary>
        public string DisplayName => displayName;
    }
}
