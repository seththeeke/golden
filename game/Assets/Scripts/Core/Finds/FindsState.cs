using System.Collections.Generic;

namespace Golden.Core.Finds
{
    /// <summary>The finds of one game: roll progress, the first coin, and the finds waiting to be picked up.</summary>
    public sealed class FindsState
    {
        internal FindsState()
        {
            NextId = 1;
        }

        /// <summary>Level hair collected toward the next roll.</summary>
        public double ProgressHair { get; internal set; }

        /// <summary>Level hair collected toward the first coin.</summary>
        public double FirstCoinProgressHair { get; internal set; }

        /// <summary>True once the game's first coin has popped out.</summary>
        public bool FirstCoinGiven { get; internal set; }

        /// <summary>The id the next find takes.</summary>
        public int NextId { get; internal set; }

        /// <summary>The finds waiting to be picked up, oldest first.</summary>
        public IReadOnlyList<Find> Pending => MutablePending;

        internal List<Find> MutablePending { get; } = new List<Find>();
    }
}
