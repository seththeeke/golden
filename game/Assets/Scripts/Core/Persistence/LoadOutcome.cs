namespace Golden.Core.Persistence
{
    /// <summary>What <see cref="SaveLoader.Load"/> found (docs/specs/09-persistence.md rule 3.5).</summary>
    public enum LoadOutcome
    {
        /// <summary>The main save was read.</summary>
        LOADED,

        /// <summary>There was no main save; a new game started.</summary>
        NEW_GAME,

        /// <summary>The main save was damaged and the backup was read.</summary>
        RESTORED_BACKUP,

        /// <summary>The main save was damaged and no backup could be read; a new game started.</summary>
        NEW_AFTER_CORRUPTION,
    }
}
