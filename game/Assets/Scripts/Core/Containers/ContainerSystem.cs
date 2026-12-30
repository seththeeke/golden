using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Containers
{
    /// <summary>The one container the player carries (docs/specs/06-container.md section 3).</summary>
    public sealed class ContainerSystem
    {
        private readonly GameDefinition _definition;
        private readonly ContainerState _state;
        private readonly IGameEvents _events;
        private readonly IReadOnlyList<double> _thresholds;
        private readonly bool[] _armed;

        /// <summary>Creates the system; thresholds at or below the current fill start disarmed.</summary>
        public ContainerSystem(GameDefinition definition, GameState state, IGameEvents events)
        {
            _definition = definition;
            _state = state.Container;
            _events = events;
            _thresholds = definition.ContainerRules.WarningThresholds;
            _armed = new bool[_thresholds.Count];
            for (var i = 0; i < _armed.Length; i++)
            {
                _armed[i] = FillFraction < _thresholds[i];
            }
        }

        /// <summary>The carried container.</summary>
        public ContainerDefinition Current => _definition.Containers[_state.ContainerId];

        /// <summary>Hair in the container.</summary>
        public double ContentsHair => _state.ContentsHair;

        /// <summary>The carried container's capacity.</summary>
        public double CapacityHair => Current.CapacityHair;

        /// <summary>Capacity minus contents.</summary>
        public double SpaceHair => CapacityHair - ContentsHair;

        /// <summary>Contents over capacity.</summary>
        public double FillFraction => ContentsHair / CapacityHair;

        /// <summary>Accepts <c>min(amount, SpaceHair)</c> and returns it.</summary>
        public double Add(double amount)
        {
            if (!(amount >= 0) || double.IsInfinity(amount))
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "must be finite and not negative");
            }

            var accepted = Math.Min(amount, SpaceHair);
            if (accepted > 0)
            {
                _state.ContentsHair += accepted;
                Changed();
            }

            return Math.Max(0, accepted);
        }

        /// <summary>Sets the contents to 0 and returns what it removed.</summary>
        public double Empty()
        {
            var removed = _state.ContentsHair;
            if (removed > 0)
            {
                _state.ContentsHair = 0;
                Changed();
            }

            return removed;
        }

        /// <summary>Carries another catalog container, keeping the contents clamped to its capacity.</summary>
        public void Replace(ContainerId id)
        {
            var next = _definition.Containers.TryGet(id, out var found) ? found : throw new KeyNotFoundException($"No container with id {id}.");
            var contents = Math.Min(_state.ContentsHair, next.CapacityHair);
            if (id == _state.ContainerId && contents == _state.ContentsHair)
            {
                return;
            }

            _state.ContainerId = id;
            _state.ContentsHair = contents;
            Changed();
        }

        /// <summary>Fills the container.</summary>
        public void DevFill() => Add(SpaceHair);

        private void Changed()
        {
            var fill = FillFraction;
            _events.Publish(new ContainerChanged(_state.ContainerId, ContentsHair, CapacityHair, fill));
            for (var i = 0; i < _armed.Length; i++)
            {
                if (_armed[i] && fill >= _thresholds[i])
                {
                    _armed[i] = false;
                    _events.Publish(new ContainerThresholdReached(_thresholds[i]));
                }
                else if (fill < _thresholds[i])
                {
                    _armed[i] = true;
                }
            }
        }
    }
}
