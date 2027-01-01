namespace Golden.Core.Boss
{
    /// <summary>What made a boss pile (docs/specs/27-final-boss.md rule 3.3.1).</summary>
    public enum BossPileKind
    {
        /// <summary>A clump Goldie drops while she runs; never blocks.</summary>
        CLUMP,

        /// <summary>A hole Goldie digs, welling up with hair; never blocks.</summary>
        HOLE,

        /// <summary>A mound from an overflowing hole or a landed hairball; blocks while its remaining fraction is at or above the blocking threshold.</summary>
        MOUND,
    }
}
