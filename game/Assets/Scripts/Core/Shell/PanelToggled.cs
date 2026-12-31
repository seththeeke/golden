namespace Golden.Core.Shell
{
    /// <summary>A shell panel opened or closed (docs/specs/12-audio-feedback.md rule 3.3.3).</summary>
    /// <param name="Panel">The panel name: <c>pantry</c>, <c>dev</c> or <c>pause</c>.</param>
    /// <param name="IsOpen">True when the panel opened.</param>
    public sealed record PanelToggled(string Panel, bool IsOpen);
}
