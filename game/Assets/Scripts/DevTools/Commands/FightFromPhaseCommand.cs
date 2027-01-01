using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>
    /// Boss / Fight from Phase &lt;n&gt;: ends any running attempt, moves the player beside the bed and starts an attempt at that
    /// phase's opening step with no intro, whatever the level's cleanliness (docs/specs/27-final-boss.md rule 7.6.2).
    /// </summary>
    public sealed class FightFromPhaseCommand : IDevCommand
    {
        private readonly int _phase;

        /// <summary>The command for <paramref name="phase"/>, 1 to 3.</summary>
        public FightFromPhaseCommand(int phase)
        {
            _phase = phase;
        }

        /// <summary>The phase the fight starts at.</summary>
        public int Phase => _phase;

        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Fight from Phase " + _phase.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var driver = BossCommands.Driver();
            context.Session.Boss.DevBegin(_phase);
            driver.TeleportBesideBed(_phase == 3);
        }
    }
}
