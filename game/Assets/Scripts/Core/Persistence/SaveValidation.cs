using System.Collections.Generic;

namespace Golden.Core.Persistence
{
    /// <summary>The result of <see cref="SaveValidator.Validate"/>.</summary>
    /// <param name="IsValid">False when the document breaks a rule that is never repaired (docs/specs/09-persistence.md rule 3.3.1).</param>
    /// <param name="Problems">Why the document is invalid; empty for a valid one.</param>
    /// <param name="FixLog">One line per drop, replacement, addition and clamp, in the order applied; empty for an invalid document.</param>
    /// <param name="Fixed">A fixed copy of a valid document; the unchanged input for an invalid one.</param>
    public sealed record SaveValidation(bool IsValid, IReadOnlyList<string> Problems, IReadOnlyList<string> FixLog, SaveData Fixed);
}
