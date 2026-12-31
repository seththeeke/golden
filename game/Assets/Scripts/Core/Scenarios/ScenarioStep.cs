using System.Collections.Generic;

namespace Golden.Core.Scenarios
{
    /// <summary>One step of a scenario.</summary>
    /// <param name="Index">The step's position in the file, from 0.</param>
    /// <param name="Op">What the step does.</param>
    /// <param name="Args">The step's arguments by JSON name; numbers in invariant round-trip form, booleans as <c>true</c> or <c>false</c>.</param>
    public sealed record ScenarioStep(int Index, ScenarioOp Op, IReadOnlyDictionary<string, string> Args);
}
