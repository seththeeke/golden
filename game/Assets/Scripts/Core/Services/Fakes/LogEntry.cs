namespace Golden.Core.Services.Fakes
{
    /// <summary>One recorded log call.</summary>
    /// <param name="Level">The call's level.</param>
    /// <param name="Category">The call's category.</param>
    /// <param name="Message">The call's message.</param>
    public sealed record LogEntry(LogLevel Level, string Category, string Message);
}
