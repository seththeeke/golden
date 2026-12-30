using System.Collections.Generic;

namespace Golden.Core.Containers
{
    /// <summary>Rules shared by every container.</summary>
    /// <param name="WarningThresholds">Ascending fill fractions that publish a warning when reached.</param>
    public sealed record ContainerRules(IReadOnlyList<double> WarningThresholds);
}
