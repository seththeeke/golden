using System.Collections.Generic;
using Golden.DevTools.Commands;

namespace Golden.DevTools.Panel
{
    /// <summary>Every developer command in panel order (docs/specs/10-hud-and-devtools.md rule 3.3.4); legs append to the initializer.</summary>
    public static class DevCommandCatalog
    {
        /// <summary>The commands, built once.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly IReadOnlyList<IDevCommand> Commands = new IDevCommand[]
        {
            new RefillAllZonesCommand(),
            new OpenAllDoorsCommand(),
            new ClearAimedZoneCommand(),
            new GrantAllToolsCommand(),
            new FillContainerCommand(),
            new EmptyContainerCommand(),
            new NextContainerCommand(),
            new AddCoinsCommand(100m, "Add 100 coins"),
            new AddCoinsCommand(1000m, "Add 1,000 coins"),
            new SetCoinsToZeroCommand(),
            new TimeScaleCommand(0.25f, "Time scale 0.25"),
            new TimeScaleCommand(1f, "Time scale 1"),
            new TimeScaleCommand(4f, "Time scale 4"),
            new SaveNowCommand(),
            new ReloadCommand(),
            new DeleteSaveCommand(),
            new OpenSavesFolderCommand(),
            new GrantEverythingCommand(),
            new ToggleZoneLabelsCommand(),
            new ToggleStateInspectorCommand(),
            new ToggleServiceListCommand(),
            new ToggleFpsCommand(),
            new TogglePresentationCommand(),
            new GoToGoldiesRoomCommand(),
            new FightFromPhaseCommand(1),
            new FightFromPhaseCommand(2),
            new FightFromPhaseCommand(3),
            new WinPhaseCommand(),
            new LosePhaseCommand(),
            new SetCleanlinessCommand(),
            new CompleteCampaignCommand(),
        };

        /// <summary>The commands in panel order.</summary>
        public static IReadOnlyList<IDevCommand> All => Commands;
    }
}
