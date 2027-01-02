namespace Golden.Core.Goldie
{
    /// <summary>How Goldie holds herself at a spot (docs/specs/20-goldie-story.md section 2).</summary>
    public enum GoldieSpotPose
    {
        /// <summary>Standing or sitting in the open, watching the player.</summary>
        STAND,

        /// <summary>Up on her hind legs with her face squashed against glass, like a goofy dog.</summary>
        PRESS_GLASS,

        /// <summary>Hanging upside down from above a high window, peering in and down at the player.</summary>
        HANG_PEEK,

        /// <summary>Reared up behind a hedge, front paws and head over its top.</summary>
        PEEK_OVER,

        /// <summary>Sprawled belly up on a bed, legs in the air, tongue out, tail thumping.</summary>
        SPRAWL,

        /// <summary>Bouncing on a bed, ears flying.</summary>
        BOUNCE,

        /// <summary>Walking backwards on a running treadmill, casual as anything.</summary>
        MOONWALK,

        /// <summary>Running back and forth behind a row of windows to stay level with the player.</summary>
        RUN_ALONG,

        /// <summary>Peeking around a corner, leaning out to her left.</summary>
        PEEK_LEFT,

        /// <summary>Peeking around a corner, leaning out to her right.</summary>
        PEEK_RIGHT,
    }
}
