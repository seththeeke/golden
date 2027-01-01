namespace Golden.Runtime.Boss
{
    /// <summary>Where the end of the game stands (docs/specs/27-final-boss.md rules 3.9.2 to 3.9.6).</summary>
    public enum EndStage
    {
        /// <summary>The campaign is not complete.</summary>
        NONE,

        /// <summary>The screen fades to white.</summary>
        FADING,

        /// <summary>The final shot shows, before the title card.</summary>
        FINAL_SHOT,

        /// <summary>The title card fades in and out.</summary>
        TITLE,

        /// <summary>The credits roll.</summary>
        CREDITS,

        /// <summary>The end screen shows its title, stats and buttons.</summary>
        END_SCREEN,
    }
}
