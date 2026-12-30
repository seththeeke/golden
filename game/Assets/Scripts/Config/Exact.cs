namespace Golden.Config
{
    /// <summary>Float to double conversion through decimal (docs/specs/01-architecture-and-data-model.md rule 3.9.1).</summary>
    internal static class Exact
    {
        /// <summary>The float as the double it was typed as, so 1.6f becomes 1.6, not 1.60000002.</summary>
        public static double Of(float value) => (double)(decimal)value;
    }
}
