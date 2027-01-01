namespace Golden.Core.Persistence
{
    /// <summary>Why a save was written (docs/specs/09-persistence.md rules 3.6 and 3.7).</summary>
    public enum SaveTrigger
    {
        /// <summary>Hair was deposited.</summary>
        DEPOSIT,

        /// <summary>An offer was bought.</summary>
        PURCHASE,

        /// <summary>A tool was equipped.</summary>
        EQUIP,

        /// <summary>The autosave interval passed.</summary>
        AUTOSAVE,

        /// <summary>The game was paused.</summary>
        PAUSE,

        /// <summary>The window lost focus.</summary>
        FOCUS_LOST,

        /// <summary>The game is quitting.</summary>
        QUIT,

        /// <summary>A developer command asked for it.</summary>
        MANUAL,

        /// <summary>Goldie conceded: the campaign is complete (docs/specs/27-final-boss.md rule 3.9.1).</summary>
        VICTORY,
    }
}
