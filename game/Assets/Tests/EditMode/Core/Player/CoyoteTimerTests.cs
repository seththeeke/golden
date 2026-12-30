using Golden.Core.Player;
using NUnit.Framework;

namespace Golden.Core.Tests.Player
{
    public sealed class CoyoteTimerTests
    {
        [Test]
        public void CannotJumpBeforeTouchingGround()
        {
            Assert.IsFalse(new CoyoteTimer(0.1).CanJump);
        }

        [Test]
        public void CanJumpWhileGrounded()
        {
            var timer = new CoyoteTimer(0.1);
            timer.Update(true, 0.02);
            Assert.IsTrue(timer.CanJump);
        }

        [Test]
        public void CanJumpWithinTheWindowAfterLeavingGround()
        {
            var timer = new CoyoteTimer(0.1);
            timer.Update(true, 0.02);
            timer.Update(false, 0.05);
            timer.Update(false, 0.05);
            Assert.IsTrue(timer.CanJump);
        }

        [Test]
        public void CannotJumpAfterTheWindow()
        {
            var timer = new CoyoteTimer(0.1);
            timer.Update(true, 0.02);
            timer.Update(false, 0.06);
            timer.Update(false, 0.06);
            Assert.IsFalse(timer.CanJump);
        }

        [Test]
        public void OneJumpPerAirtimeAndLandingRearms()
        {
            var timer = new CoyoteTimer(0.1);
            timer.Update(true, 0.02);
            timer.ConsumeJump();
            Assert.IsFalse(timer.CanJump);
            timer.Update(false, 0.02);
            Assert.IsFalse(timer.CanJump);
            timer.Update(true, 0.02);
            Assert.IsTrue(timer.CanJump);
        }

        [Test]
        public void ResetReturnsToNew()
        {
            var timer = new CoyoteTimer(0.1);
            timer.Update(true, 0.02);
            timer.Reset();
            Assert.IsFalse(timer.CanJump);
        }
    }
}
