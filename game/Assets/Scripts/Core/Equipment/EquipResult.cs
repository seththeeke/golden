namespace Golden.Core.Equipment
{
    /// <summary>The outcome of an equip request.</summary>
    public enum EquipResult
    {
        /// <summary>The tool is now equipped.</summary>
        EQUIPPED,

        /// <summary>The tool was already equipped.</summary>
        ALREADY_EQUIPPED,

        /// <summary>The tool is not owned.</summary>
        NOT_OWNED,
    }
}
