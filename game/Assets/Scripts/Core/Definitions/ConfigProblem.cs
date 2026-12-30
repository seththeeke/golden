namespace Golden.Core.Definitions
{
    /// <summary>One problem with configuration: where it is and what is wrong.</summary>
    /// <param name="Path">The asset and field, or the definition member, holding the problem.</param>
    /// <param name="Message">What is wrong.</param>
    public sealed record ConfigProblem(string Path, string Message);
}
