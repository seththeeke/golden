using System;

namespace Golden.Presentation.Equipment
{
    /// <summary>How one suction cannon draws hair and what effects it shows (docs/specs/16-equipment-tiers.md rule 3.5.7). The stream's emission, gravity and vortex rise with the tier, above the shop vacuum's 60 per second, gravity 4 and no vortex.</summary>
    internal sealed class CannonProfile
    {
        private CannonProfile(float emissionPerSecond, float gravity, float vortex, bool shrinkOnArrival, bool sparks, bool funnel, bool pulses)
        {
            EmissionPerSecond = emissionPerSecond;
            Gravity = gravity;
            Vortex = vortex;
            ShrinkOnArrival = shrinkOnArrival;
            Sparks = sparks;
            Funnel = funnel;
            Pulses = pulses;
        }

        /// <summary>Hair particles emitted per second while collecting.</summary>
        internal float EmissionPerSecond { get; }

        /// <summary>The tip force field's gravity strength.</summary>
        internal float Gravity { get; }

        /// <summary>The tip force field's rotation (vortex) strength.</summary>
        internal float Vortex { get; }

        /// <summary>True when hair particles shrink to nothing before the muzzle.</summary>
        internal bool ShrinkOnArrival { get; }

        /// <summary>True when the coils throw spark bursts and the cannon jerks (rule 3.5.7.1).</summary>
        internal bool Sparks { get; }

        /// <summary>True when a spinning funnel shows in front of the muzzle (rules 3.5.7.2 and 3.5.7.3).</summary>
        internal bool Funnel { get; }

        /// <summary>True when a pulse of light runs along the barrel (rule 3.5.7.3).</summary>
        internal bool Pulses { get; }

        /// <summary>The profile of <paramref name="kind"/>; throws <see cref="ArgumentOutOfRangeException"/> for a kind that is not a suction cannon.</summary>
        internal static CannonProfile For(ToolModelKind kind) => kind switch
        {
            ToolModelKind.EXPERIMENT_G1 => new CannonProfile(90f, 12f, 0f, false, true, false, false),
            ToolModelKind.FURIMINATOR => new CannonProfile(130f, 16f, 8f, false, false, true, false),
            ToolModelKind.PARTICLE_OBLITERATOR => new CannonProfile(180f, 22f, 14f, true, false, true, true),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "not a suction cannon"),
        };
    }
}
