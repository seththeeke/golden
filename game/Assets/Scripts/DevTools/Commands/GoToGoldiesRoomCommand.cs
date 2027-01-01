using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Boss / Go to Goldie's room: moves the player into the arena at its entrance, facing the bed, whatever the level's cleanliness (docs/specs/27-final-boss.md rule 7.6.1).</summary>
    public sealed class GoToGoldiesRoomCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Go to Goldie's room";

        /// <inheritdoc/>
        public void Execute(DevContext context) => BossCommands.Driver().TeleportToArena();
    }
}
