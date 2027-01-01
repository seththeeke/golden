using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Boss / Win phase: <c>Boss.DevWinPhase()</c> clears boss hair and wins the running phase (docs/specs/27-final-boss.md rule 7.6.3).</summary>
    public sealed class WinPhaseCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Win phase";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Boss.DevWinPhase();
    }
}
