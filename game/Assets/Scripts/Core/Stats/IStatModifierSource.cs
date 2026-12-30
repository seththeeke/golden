namespace Golden.Core.Stats
{
    /// <summary>Something that changes stats, such as an upgrade or the equipped tool.</summary>
    public interface IStatModifierSource
    {
        /// <summary>Adds this source's percent and flat amounts for <paramref name="stat"/>.</summary>
        void Accumulate(StatId stat, ref double percentSum, ref double flatSum);
    }
}
