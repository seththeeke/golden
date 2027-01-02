namespace Golden.Core.Goldie
{
    /// <summary>How Goldie holds herself at a spot (docs/specs/20-goldie-store.md section 2).</summary>
    public enum GoldieSpotPose
    {
        /// <summary>Standing or sitting in the open, watching the player.</summary>
        STAND,

        /// <summary>Up on her hind legs with her face squashed against glass, like a goofy dog.</summary>
        PRESS_GLASS,

        /// <summary>Hanging upside down from above a high window, peering in and down at the player.</summary>
        HANG_PEEK,
    }
}
