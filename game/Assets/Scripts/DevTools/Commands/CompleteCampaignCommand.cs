using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Boss / Complete campaign: <c>Boss.DevCompleteCampaign()</c> runs the victory of rule 3.9 at once (docs/specs/27-final-boss.md rule 7.6.5).</summary>
    public sealed class CompleteCampaignCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Complete campaign";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Boss.DevCompleteCampaign();
    }
}
