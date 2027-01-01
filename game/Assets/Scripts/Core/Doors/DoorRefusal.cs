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

        /// <summary>A gated door waits for the level's overall cleanliness to reach its required fraction (docs/specs/27-final-boss.md rule 3.1.2).</summary>
        HOUSE_NOT_CLEAN,
    }
}
