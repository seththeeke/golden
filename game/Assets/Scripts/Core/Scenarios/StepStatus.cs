namespace Golden.Core.Scenarios
{
    /// <summary>The state of a step or of a whole scenario run.</summary>
    public enum StepStatus
    {
        /// <summary>Not finished yet.</summary>
        RUNNING,

        /// <summary>Finished and passed.</summary>
        PASSED,

        /// <summary>Finished and failed.</summary>
        FAILED,
    }
}
