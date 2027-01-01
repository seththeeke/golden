namespace Golden.Core.Boss
{
    /// <summary>Why an attempt does not begin (docs/specs/27-final-boss.md rule 3.4.1).</summary>
    public enum BossRefusal
    {
        /// <summary>The attempt begins.</summary>
        NONE,

        /// <summary>The level has no boss.</summary>
        NO_BOSS,

        /// <summary>An attempt already runs.</summary>
        RUNNING,

        /// <summary>The campaign is complete.</summary>
        COMPLETE,

        /// <summary>The player is farther than the reach from the bed's edge.</summary>
        TOO_FAR,
    }
}
