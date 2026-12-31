using System.Collections.Generic;

namespace Golden.Presentation.Equipment
{
    /// <summary>The rigs <see cref="HeldToolView"/> builds (docs/specs/16-equipment-tiers.md rule 3.5.1).</summary>
    public static class ToolRigs
    {
        /// <summary>One new rig of each rig kind.</summary>
        public static IReadOnlyList<ToolRig> CreateAll() => new ToolRig[]
        {
            new BroomRig(),
            new HandVacuumRig(),
            new ShopVacuumRig(),
            new SuctionCannonRig(ToolModelKind.EXPERIMENT_G1),
            new SuctionCannonRig(ToolModelKind.FURIMINATOR),
            new SuctionCannonRig(ToolModelKind.PARTICLE_OBLITERATOR),
            new BlackHoleLauncherRig(),
        };
    }
}
