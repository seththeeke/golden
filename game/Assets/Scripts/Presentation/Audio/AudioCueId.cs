namespace Golden.Presentation.Audio
{
    /// <summary>Every sound the game plays, one per action (docs/specs/12-audio-feedback.md rule 3.1).</summary>
    public enum AudioCueId
    {
        /// <summary>One grounded stride.</summary>
        FOOTSTEP,

        /// <summary>A jump starts.</summary>
        JUMP,

        /// <summary>A landing from above 0.5 m.</summary>
        LAND,

        /// <summary>Any use of a tool, hit or miss.</summary>
        TOOL_SWING,

        /// <summary>A click tool collected hair.</summary>
        COLLECT_USE,

        /// <summary>A hold tool is collecting.</summary>
        COLLECT_LOOP,

        /// <summary>A use was refused.</summary>
        COLLECT_DENIED,

        /// <summary>The container crossed a warning threshold.</summary>
        CONTAINER_WARNING,

        /// <summary>Hair went into the bin.</summary>
        DEPOSIT,

        /// <summary>An offer was bought.</summary>
        PURCHASE,

        /// <summary>A purchase was refused.</summary>
        PURCHASE_DENIED,

        /// <summary>A panel opened.</summary>
        UI_OPEN,

        /// <summary>A panel closed.</summary>
        UI_CLOSE,

        /// <summary>A door opened (docs/specs/13-doors.md rule 3.4.5).</summary>
        DOOR_OPEN,

        /// <summary>Goldie's sign dropped from its hook (docs/specs/27-final-boss.md rule 3.1.6).</summary>
        SIGN_DROP,

        /// <summary>Goldie barked (docs/specs/27-final-boss.md rule 3.4.2).</summary>
        BOSS_BARK,

        /// <summary>Goldie roared as the storm formed (rule 3.4.2).</summary>
        BOSS_ROAR,

        /// <summary>Goldie whimpered, belly up (rule 3.4.2).</summary>
        BOSS_WHIMPER,

        /// <summary>A hairball left Goldie (rule 3.7.2).</summary>
        HAIRBALL_LAUNCH,

        /// <summary>A hairball landed (rule 3.7.4).</summary>
        HAIRBALL_LAND,

        /// <summary>A hairball splatted the player (rule 3.7.4).</summary>
        SPLAT,

        /// <summary>A phase of the final battle was won (rule 3.4.4).</summary>
        BOSS_PHASE_WON,

        /// <summary>The victory's rise to white (rule 3.9.2).</summary>
        VICTORY_RISE,

        /// <summary>A find pops out of the hair (docs/specs/31-hair-finds.md rule 3.6.3).</summary>
        FIND_POP,

        /// <summary>A find is picked up.</summary>
        FIND_PICKUP,
    }
}
