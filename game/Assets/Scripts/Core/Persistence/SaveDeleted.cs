namespace Golden.Core.Persistence
{
    /// <summary>The slot's save and backup were deleted by Start Over (docs/specs/09-persistence.md rule 3.6.6).</summary>
    public sealed record SaveDeleted(string Slot);
}
