namespace Golden.Core.Equipment
{
    /// <summary>How a tool is used.</summary>
    public enum Activation
    {
        /// <summary>One use per press, with a cooldown.</summary>
        CLICK,

        /// <summary>Continuous while held.</summary>
        HOLD,
    }
}
