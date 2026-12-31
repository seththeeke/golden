using Golden.DevTools.Panel;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>Time / Time scale: sets <c>Time.timeScale</c>.</summary>
    public sealed class TimeScaleCommand : IDevCommand
    {
        private readonly float _scale;

        /// <summary>Sets the time scale to <paramref name="scale"/> under the button text <paramref name="name"/>.</summary>
        public TimeScaleCommand(float scale, string name)
        {
            _scale = scale;
            Name = name;
        }

        /// <inheritdoc/>
        public string Group => "Time";

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public void Execute(DevContext context) => Time.timeScale = _scale;
    }
}
