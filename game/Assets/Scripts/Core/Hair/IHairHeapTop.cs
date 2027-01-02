namespace Golden.Core.Hair
{
    /// <summary>The peak of the heap a pile zone draws, so its target reaches as high as the hair the player sees (docs/specs/04-hair-world.md rule 3.6.2.1).</summary>
    public interface IHairHeapTop
    {
        /// <summary>The heap's peak above the floor, in world meters.</summary>
        float TopMeters { get; }
    }
}
