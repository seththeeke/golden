namespace Golden.Core.Equipment
{
    /// <summary>How a tool is used.</summary>
    public enum Activation
    {
        /// <summary>One use per press, with a cooldown.</summary>
        CLICK,

        /// <summary>Continuous while held.</summary>
        HOLD,

        /// <summary>Throws a body that collects where it lands (docs/specs/16-equipment-tiers.md rule 3.3).</summary>
        THROW,
    }
}
