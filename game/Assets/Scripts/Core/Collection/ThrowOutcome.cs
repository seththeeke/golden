namespace Golden.Core.Collection
{
    /// <summary>The result of <see cref="BlackHoleSystem.TryThrow"/> (docs/specs/16-equipment-tiers.md rule 3.3.3).</summary>
    public enum ThrowOutcome
    {
        /// <summary>A body was thrown.</summary>
        THROWN,

        /// <summary>The session is paused.</summary>
        PAUSED,

        /// <summary>The time between throws has not passed.</summary>
        COOLING_DOWN,

        /// <summary>The most bodies are already alive.</summary>
        LIMIT_REACHED,

        /// <summary>The equipped tool is not thrown.</summary>
        NOT_A_THROWER,
    }
}
