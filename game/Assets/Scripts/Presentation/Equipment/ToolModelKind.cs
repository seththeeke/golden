namespace Golden.Presentation.Equipment
{
    /// <summary>The placeholder model a held tool shows (docs/specs/05-collection-and-equipment.md rule 3.6.3).</summary>
    public enum ToolModelKind
    {
        /// <summary>Two thin arms that pinch shut on each use.</summary>
        TWEEZERS,

        /// <summary>A handle and a drum that rolls forward and back on each use and turns golden with hair.</summary>
        LINT_ROLLER,

        /// <summary>Mjolnir, a Norse war hammer that swings down on each use (docs/specs/05-collection-and-equipment.md rule 3.6.9).</summary>
        MJOLNIR,

        /// <summary>A hand broom and a dustpan; each use sweeps into the pan (docs/specs/16-equipment-tiers.md rule 3.5.4).</summary>
        BROOM,

        /// <summary>A compact vacuum with a clear dust cup (rule 3.5.5).</summary>
        HAND_VACUUM,

        /// <summary>A handle and a hanging hose (rule 3.5.6).</summary>
        SHOP_VACUUM,

        /// <summary>A bulky experimental suction cannon that throws sparks (rule 3.5.7.1).</summary>
        EXPERIMENT_G1,

        /// <summary>A sleek suction cannon with a vortex (rule 3.5.7.2).</summary>
        FURIMINATOR,

        /// <summary>A heavy suction cannon that dissolves hair into coins (rule 3.5.7.3).</summary>
        PARTICLE_OBLITERATOR,

        /// <summary>A palm emitter that throws black holes (rule 3.5.8).</summary>
        POCKET_BLACK_HOLES,
    }
}
