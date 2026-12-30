using System;

namespace Golden.Core.Shell
{
    /// <summary>Turns distance walked into footsteps, one per stride (docs/specs/12-audio-feedback.md rule 3.3.1).</summary>
    public sealed class StrideCounter
    {
        private readonly double _strideMeters;
        private double _meters;

        /// <summary>Creates a counter at 0; throws when <paramref name="strideMeters"/> is not finite and above 0.</summary>
        public StrideCounter(double strideMeters)
        {
            if (!(strideMeters > 0) || double.IsInfinity(strideMeters))
            {
                throw new ArgumentOutOfRangeException(nameof(strideMeters), strideMeters, "must be finite and above 0");
            }

            _strideMeters = strideMeters;
        }

        /// <summary>Adds <paramref name="meters"/> and returns the steps it completes; throws for a negative or non-finite distance.</summary>
        public int Advance(double meters)
        {
            if (!(meters >= 0) || double.IsInfinity(meters))
            {
                throw new ArgumentOutOfRangeException(nameof(meters), meters, "must be finite and not negative");
            }

            _meters += meters;
            var steps = (int)Math.Floor(_meters / _strideMeters);
            _meters -= steps * _strideMeters;
            return steps;
        }

        /// <summary>Returns the distance since the last step to 0.</summary>
        public void Reset() => _meters = 0;
    }
}
