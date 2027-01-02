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
            new GoToRoomCommand("house-great-room", "Go to Great Room"),
            new GoToRoomCommand("house-kitchen", "Go to Kitchen"),
            new GoToRoomCommand("house-garage", "Go to Garage"),
            new GoToRoomCommand("house-garden", "Go to Garden"),
            new GoToRoomCommand("house-pool", "Go to Pool"),
            new GoToRoomCommand("house-game-room", "Go to Game Room"),
            new GoToRoomCommand("house-gym", "Go to Weight Room"),
            new GoToRoomCommand("house-kid-girl", "Go to Girl's Room"),
            new GoToRoomCommand("house-kid-boy", "Go to Boy's Room"),
            new GoToRoomCommand("house-kids-bath", "Go to Kids' Bath"),
            new GoToRoomCommand("house-master-bedroom", "Go to Master Bedroom"),
            new GoToRoomCommand("house-master-bath", "Go to Master Bath"),
            new GoToRoomCommand("house-master-closet", "Go to Master Closet"),
            new GoToRoomCommand("house-hall-west", "Go to West Hall"),
            new GoToRoomCommand("house-hall-pool", "Go to Pool Hall"),
            new GoToRoomCommand("house-hall-east", "Go to East Hall"),
            new GoToRoomCommand("house-hall-north", "Go to North Hall"),
            new GoToRoomCommand("house-hall-kids", "Go to Kids' Hall"),
            new PopFindCommand(Golden.Core.Finds.FindKind.COIN, "Pop a coin"),
            new PopFindCommand(Golden.Core.Finds.FindKind.BUNDLE, "Pop a coin bundle"),
            new CollectEveryFindCommand(),
        };

        /// <summary>The commands in panel order.</summary>
        public static IReadOnlyList<IDevCommand> All => Commands;
    }
}
