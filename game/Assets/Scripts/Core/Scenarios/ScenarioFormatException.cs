using System;

namespace Golden.Core.Scenarios
{
    /// <summary>A scenario file that does not follow docs/specs/11-playground.md rule 3.1; the message names the step index and the problem.</summary>
    public sealed class ScenarioFormatException : Exception
    {
        /// <summary>Creates the exception for step <paramref name="stepIndex"/> (-1 for the file itself).</summary>
        public ScenarioFormatException(int stepIndex, string message)
            : base($"Step {stepIndex}: {message}")
        {
            StepIndex = stepIndex;
        }

        /// <summary>The step the problem is in, from 0; -1 for the file itself.</summary>
        public int StepIndex { get; }
    }
}
