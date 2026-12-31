namespace Golden.Core.Doors
{
    /// <summary>Why a door does not open (docs/specs/13-doors.md rule 3.2.1).</summary>
    public enum DoorRefusal
    {
        /// <summary>The door opens.</summary>
        NONE,

        /// <summary>The door is already open.</summary>
        ALREADY_OPEN,

        /// <summary>The door's blocking zone still blocks.</summary>
        BLOCKED_BY_HAIR,
    }
}
