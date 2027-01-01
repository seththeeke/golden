using System.Collections.Generic;

namespace Golden.Core.Scenarios
{
    /// <summary>A parsed scenario file (docs/specs/11-playground.md rule 3.1.1).</summary>
    /// <param name="Name">The scenario's name.</param>
    /// <param name="Steps">The steps in file order.</param>
    public sealed record Scenario(string Name, IReadOnlyList<ScenarioStep> Steps);
}
