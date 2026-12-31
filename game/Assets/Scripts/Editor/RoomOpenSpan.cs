namespace Golden.Editor
{
    /// <summary>
    /// A stretch of one wall of a <see cref="RoomPlan"/> with no wall, open to another room (docs/specs/23-house-graybox.md rules 3.22.2
    /// and 3.23.3): neither trim runs along it, and it counts toward the room's open length.
    /// </summary>
    internal readonly struct RoomOpenSpan
    {
        public RoomOpenSpan(WallSide side, float from, float to)
        {
            Side = side;
            From = from;
            To = to;
        }

        /// <summary>The wall the opening lies in.</summary>
        public WallSide Side { get; }

        /// <summary>Where the opening starts along its wall: z for a west or east wall, x for a south or north wall.</summary>
        public float From { get; }

        /// <summary>Where the opening ends along its wall.</summary>
        public float To { get; }
    }
}
