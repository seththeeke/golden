namespace Golden.Core.Boss
{
    /// <summary>The steps of a final battle attempt, in order (docs/specs/27-final-boss.md rule 3.4.2).</summary>
    public enum BossStep
    {
        /// <summary>No attempt runs.</summary>
        IDLE,

        /// <summary>Goldie strolls in, looks at the player and barks; the player cannot move.</summary>
        INTRO,

        /// <summary>Phase 1: Goldie runs routes and drops clumps.</summary>
        RUN,

        /// <summary>Goldie walks to the center and grows; the player cannot move.</summary>
        GROW,

        /// <summary>Phase 2: Goldie digs holes that well up with hair.</summary>
        DIG,

        /// <summary>Goldie grows again and the storm cloud forms; the player cannot move.</summary>
        RAGE,

        /// <summary>Phase 3: Goldie hurls waves of hairballs from the storm cloud.</summary>
        STORM,

        /// <summary>Goldie shrinks, rolls over and concedes; the player cannot move.</summary>
        CONCEDE,
    }
}
