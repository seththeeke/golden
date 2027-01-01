namespace Golden.Core.Boss
{
    /// <summary>Phase 3: the storm (docs/specs/27-final-boss.md rule 3.7).</summary>
    /// <param name="TimeLimitSeconds">The phase timer.</param>
    /// <param name="Scale">Goldie's size in the phase.</param>
    /// <param name="WaveCount">The number of waves.</param>
    /// <param name="WaveIntervalSeconds">Seconds between waves.</param>
    /// <param name="HairballsPerWave">Hairballs in each wave.</param>
    /// <param name="LaunchSpreadSeconds">A wave's launches spread evenly over this many seconds.</param>
    /// <param name="FlightSeconds">Each hairball's flight.</param>
    /// <param name="AimedFraction">The share of a wave aimed at the player, rounded up.</param>
    /// <param name="LeadSeconds">Aimed hairballs lead the player's velocity by this many seconds.</param>
    /// <param name="AimJitterMeters">Aimed targets move by a random offset within this distance.</param>
    /// <param name="StormRadiusMeters">Every target lies within this distance of the arena's center.</param>
    /// <param name="MoundHair">The hair of a hairball's mound.</param>
    /// <param name="MoundRadiusMeters">The radius of a hairball's mound.</param>
    /// <param name="HitRadiusMeters">A player this close to a landing target is splatted.</param>
    /// <param name="SplatSeconds">How long the splat covers the screen.</param>
    public sealed record BossStormDefinition(
        double TimeLimitSeconds, double Scale, int WaveCount, double WaveIntervalSeconds, int HairballsPerWave, double LaunchSpreadSeconds,
        double FlightSeconds, double AimedFraction, double LeadSeconds, double AimJitterMeters, double StormRadiusMeters,
        double MoundHair, double MoundRadiusMeters, double HitRadiusMeters, double SplatSeconds);
}
