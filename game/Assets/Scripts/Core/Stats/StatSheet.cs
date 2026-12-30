using System;
using System.Collections.Generic;
using Golden.Core.Definitions;

namespace Golden.Core.Stats
{
    /// <summary>Effective stats: a base value changed by every registered modifier source.</summary>
    public sealed class StatSheet
    {
        private readonly List<IStatModifierSource> _sources = new List<IStatModifierSource>();
        private readonly PlayerDefinition _player;

        /// <summary>Creates a sheet with no sources.</summary>
        public StatSheet(PlayerDefinition player)
        {
            _player = player;
        }

        /// <summary>The player's effective ground speed.</summary>
        public double MoveSpeedMetersPerSecond => Effective(StatId.MOVE_SPEED, _player.WalkSpeedMetersPerSecond);

        /// <summary>Registers a source. Called once per source in the session constructor.</summary>
        public void AddSource(IStatModifierSource source) => _sources.Add(source);

        /// <summary><c>max(0, baseValue x (1 + percentSum) + flatSum)</c> over every source.</summary>
        public double Effective(StatId stat, double baseValue)
        {
            var percent = 0.0;
            var flat = 0.0;
            foreach (var source in _sources)
            {
                source.Accumulate(stat, ref percent, ref flat);
            }

            return Math.Max(0, (baseValue * (1 + percent)) + flat);
        }
    }
}
