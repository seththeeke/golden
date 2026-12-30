using System.Numerics;
using Golden.Core.Player;
using NUnit.Framework;

namespace Golden.Core.Tests.Player
{
    public sealed class MovementMathTests
    {
        [Test]
        public void TargetSpeedAppliesSprintMultiplierOnlyWhileSprinting()
        {
            Assert.AreEqual(4.5, MovementMath.TargetSpeed(4.5, false, 1.6));
            Assert.AreEqual(7.2, MovementMath.TargetSpeed(4.5, true, 1.6), 1e-9);
        }

        [Test]
        public void JumpVelocityReachesTheHeight()
        {
            Assert.AreEqual(System.Math.Sqrt(40), MovementMath.JumpVelocity(1, 20), 1e-12);
        }

        [Test]
        public void AccelerateMovesAtMostAccelerationTimesDelta()
        {
            var result = MovementMath.Accelerate(Vector2.Zero, new Vector2(4.5f, 0f), 40, 0.05);
            Assert.AreEqual(2f, result.X, 1e-5f);
            Assert.AreEqual(0f, result.Y, 1e-5f);
        }

        [Test]
        public void AccelerateReachesTargetWithoutOvershoot()
        {
            var target = new Vector2(3f, 4f);
            var current = Vector2.Zero;
            for (var i = 0; i < 10; i++)
            {
                current = MovementMath.Accelerate(current, target, 40, 0.02);
                Assert.LessOrEqual(current.Length(), target.Length() + 1e-5f);
            }

            Assert.AreEqual(target, current);
        }

        [Test]
        public void AccelerateDeceleratesTowardZero()
        {
            var current = new Vector2(0f, 4.5f);
            current = MovementMath.Accelerate(current, Vector2.Zero, 40, 0.1);
            Assert.AreEqual(0.5f, current.Y, 1e-5f);
            Assert.AreEqual(Vector2.Zero, MovementMath.Accelerate(current, Vector2.Zero, 40, 0.1));
            Assert.AreEqual(Vector2.Zero, MovementMath.Accelerate(Vector2.Zero, Vector2.Zero, 40, 0.1));
        }

        [Test]
        public void ClampInputLimitsLengthToOne()
        {
            var diagonal = MovementMath.ClampInput(new Vector2(1f, 1f));
            Assert.AreEqual(1f, diagonal.Length(), 1e-5f);
            Assert.AreEqual(new Vector2(0.5f, 0f), MovementMath.ClampInput(new Vector2(0.5f, 0f)));
        }
    }
}
