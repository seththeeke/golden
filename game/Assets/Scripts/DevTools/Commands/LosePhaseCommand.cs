using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Boss / Lose phase: <c>Boss.DevLosePhase()</c> sets the running phase's timer to 0 (docs/specs/27-final-boss.md rule 7.6.3).</summary>
    public sealed class LosePhaseCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Lose phase";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Boss.DevLosePhase();
    }
}
