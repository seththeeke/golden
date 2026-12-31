namespace Golden.Editor
{
    /// <summary>
    /// A door in one wall of a <see cref="RoomPlan"/> (docs/specs/23-house-graybox.md rule 3.23.4): the baseboard breaks from
    /// <see cref="Center"/> less <see cref="HalfWidth"/> to <see cref="Center"/> plus it, and the crown runs over it.
    /// </summary>
    internal readonly struct RoomDoorGap
    {
        public RoomDoorGap(WallSide side, float center, float halfWidth)
        {
            Side = side;
            Center = center;
            HalfWidth = halfWidth;
        }

        /// <summary>The wall the door stands in.</summary>
        public WallSide Side { get; }

        /// <summary>The door's center along its wall: z for a west or east wall, x for a south or north wall.</summary>
        public float Center { get; }

        /// <summary>Half the width the baseboard leaves open, the casing's outer edge: <see cref="HouseSideWalls.CasingHalfWidth"/> for a door.</summary>
        public float HalfWidth { get; }
    }
}
