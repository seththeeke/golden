namespace Golden.Core.Definitions
{
    /// <summary>Everything a session is built from. Built once per session and never changed.</summary>
    /// <param name="Level">The level being played.</param>
    /// <param name="Player">The player's values.</param>
    public sealed record GameDefinition(LevelDefinition Level, PlayerDefinition Player);
}
