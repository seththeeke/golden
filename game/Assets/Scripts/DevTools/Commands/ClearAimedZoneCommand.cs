using Golden.DevTools.Panel;
using Golden.Runtime.Hair;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>Hair / Clear aimed zone: a 50 m ray from the view camera against layer Hair, mapped to its zone and cleared (docs/specs/04-hair-world.md section 4.3). No hit does nothing.</summary>
    public sealed class ClearAimedZoneCommand : IDevCommand
    {
        private const float RangeMeters = 50f;

        /// <inheritdoc/>
        public string Group => "Hair";

        /// <inheritdoc/>
        public string Name => "Clear aimed zone";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var registry = context.Root.ZoneRegistry;
            var view = context.ViewCamera.transform;
            if (registry == null
                || !Physics.Raycast(view.position, view.forward, out var hit, RangeMeters, 1 << HairZoneAuthoring.HairLayer, QueryTriggerInteraction.Collide)
                || !registry.TryGetZone(hit.collider, out var zone))
            {
                return;
            }

            context.Session.Hair.DevClear(zone);
        }
    }
}
