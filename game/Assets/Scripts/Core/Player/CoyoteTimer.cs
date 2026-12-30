namespace Golden.Core.Player
{
    /// <summary>Allows a jump while grounded and for a short window after leaving the ground, once per airtime.</summary>
    public sealed class CoyoteTimer
    {
        private readonly double _windowSeconds;
        private double _sinceGrounded = double.PositiveInfinity;
        private bool _consumed;

        /// <summary>Creates a timer that has not been grounded yet.</summary>
        public CoyoteTimer(double windowSeconds)
        {
            _windowSeconds = windowSeconds;
        }

        /// <summary>True while a jump may start.</summary>
        public bool CanJump => !_consumed && _sinceGrounded <= _windowSeconds;

        /// <summary>Advances the timer; touching the ground re-arms it.</summary>
        public void Update(bool grounded, double deltaSeconds)
        {
            if (grounded)
            {
                _sinceGrounded = 0;
                _consumed = false;
            }
            else
            {
                _sinceGrounded += deltaSeconds;
            }
        }

        /// <summary>Uses the jump for this airtime.</summary>
        public void ConsumeJump() => _consumed = true;

        /// <summary>Returns to the state of a new timer.</summary>
        public void Reset()
        {
            _sinceGrounded = double.PositiveInfinity;
            _consumed = false;
        }
    }
}
