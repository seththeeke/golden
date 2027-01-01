using System.Numerics;

namespace Golden.Core.Boss
{
    /// <summary>Goldie's pose, simulation state the scene reads (docs/specs/27-final-boss.md rule 3.4.2).</summary>
    public readonly struct GoldiePose
    {
        /// <summary>Creates a pose.</summary>
        public GoldiePose(Vector3 position, double facingRadians, double scale, GoldieAction action)
        {
            Position = position;
            FacingRadians = facingRadians;
            Scale = scale;
            Action = action;
        }

        /// <summary>Where she stands, on the floor, in meters.</summary>
        public Vector3 Position { get; }

        /// <summary>Her heading about the vertical axis: 0 faces +z, and a positive angle turns toward +x.</summary>
        public double FacingRadians { get; }

        /// <summary>Her size: 1 is normal.</summary>
        public double Scale { get; }

        /// <summary>What she is doing.</summary>
        public GoldieAction Action { get; }
    }
}
