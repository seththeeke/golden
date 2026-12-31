namespace Golden.Core.Persistence
{
    /// <summary>Saving's values (docs/specs/09-persistence.md section 5).</summary>
    /// <param name="AutosaveIntervalSeconds">Seconds of unpaused play between autosaves.</param>
    public sealed record PersistenceDefinition(double AutosaveIntervalSeconds);
}
