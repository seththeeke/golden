namespace Golden.Core.Boss
{
    /// <summary>What Goldie is doing, for the scene's pose (docs/specs/27-final-boss.md rule 3.4.2).</summary>
    public enum GoldieAction
    {
        /// <summary>Not in the arena.</summary>
        HIDDEN,

        /// <summary>Walking.</summary>
        STROLL,

        /// <summary>Standing and facing the player.</summary>
        LOOK,

        /// <summary>Barking.</summary>
        BARK,

        /// <summary>Running a route.</summary>
        RUN,

        /// <summary>Panting by the bed.</summary>
        PANT,

        /// <summary>Growing.</summary>
        GROW,

        /// <summary>Bounding to a hole.</summary>
        BOUND,

        /// <summary>Digging a hole.</summary>
        DIG,

        /// <summary>Roaring.</summary>
        ROAR,

        /// <summary>Hurling hairballs.</summary>
        HURL,

        /// <summary>Shrinking back to normal.</summary>
        SHRINK,

        /// <summary>Lying belly up.</summary>
        BELLY_UP,

        /// <summary>Asleep in her bed.</summary>
        ASLEEP,
    }
}
