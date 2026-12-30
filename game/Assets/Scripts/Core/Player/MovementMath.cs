using System;
using System.Numerics;

namespace Golden.Core.Player
{
    /// <summary>Movement arithmetic for the player controller (docs/specs/02-player-controller.md section 3.3).</summary>
    public static class MovementMath
    {
        /// <summary>The ground speed to move toward: the move speed, times <paramref name="sprintMultiplier"/> while sprinting.</summary>
        public static double TargetSpeed(double moveSpeedMetersPerSecond, bool sprinting, double sprintMultiplier) =>
            sprinting ? moveSpeedMetersPerSecond * sprintMultiplier : moveSpeedMetersPerSecond;

        /// <summary>The launch speed that reaches <paramref name="jumpHeightMeters"/> under <paramref name="gravityMetersPerSecond2"/>: sqrt(2 g h).</summary>
        public static double JumpVelocity(double jumpHeightMeters, double gravityMetersPerSecond2) =>
            Math.Sqrt(2 * gravityMetersPerSecond2 * jumpHeightMeters);

        /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> by at most <c>acceleration x dt</c>, never past it.</summary>
        public static Vector2 Accelerate(Vector2 current, Vector2 target, double accelerationMetersPerSecond2, double deltaSeconds)
        {
            var difference = target - current;
            var distance = difference.Length();
            var step = (float)(accelerationMetersPerSecond2 * deltaSeconds);
            if (distance <= step || distance <= 0f)
            {
                return target;
            }

            return current + (difference * (step / distance));
        }

        /// <summary>Clamps a move input to length 1, so diagonals are not faster.</summary>
        public static Vector2 ClampInput(Vector2 move)
        {
            var length = move.Length();
            return length > 1f ? move / length : move;
        }
    }
}
