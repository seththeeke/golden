using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>A level's final battle against Goldie (docs/specs/27-final-boss.md sections 3 and 5). Floor points use the arena center's y.</summary>
    /// <param name="Door">Goldie's door, the level's gated door.</param>
    /// <param name="ArenaRoom">The arena's room.</param>
    /// <param name="RequiredCleanliness">The overall cleanliness that opens Goldie's door.</param>
    /// <param name="ArenaCenter">The center of the arena's floor.</param>
    /// <param name="BedCenter">The center of the dog bed.</param>
    /// <param name="BedHalfExtents">Half the bed's size on each axis; the rules treat the bed as a box aligned with the axes in x and z.</param>
    /// <param name="BedReachMeters">How far from the bed's edge the player may begin an attempt.</param>
    /// <param name="DogFlap">Where Goldie enters the arena.</param>
    /// <param name="KickOutPoint">Where a lost attempt puts the player, outside Goldie's door.</param>
    /// <param name="KickOutYawDegrees">The player's heading at the kick-out point.</param>
    /// <param name="FinalBedPoint">Where Goldie sleeps in the final shot.</param>
    /// <param name="FinalShotPosition">The final shot's camera position.</param>
    /// <param name="FinalShotEulerDegrees">The final shot's camera rotation.</param>
    /// <param name="Intro">The lengths of the steps between phases.</param>
    /// <param name="Run">Phase 1.</param>
    /// <param name="Dig">Phase 2.</param>
    /// <param name="Storm">Phase 3.</param>
    /// <param name="CloudRadiusMeters">The storm cloud's radius around the arena's center.</param>
    /// <param name="ConcedeSeconds">The length of the concession.</param>
    public sealed record BossDefinition(
        DoorId Door, RoomId ArenaRoom, double RequiredCleanliness,
        Vector3 ArenaCenter, Vector3 BedCenter, Vector3 BedHalfExtents, double BedReachMeters,
        Vector3 DogFlap, Vector3 KickOutPoint, double KickOutYawDegrees,
        Vector3 FinalBedPoint, Vector3 FinalShotPosition, Vector3 FinalShotEulerDegrees,
        BossIntroDefinition Intro, BossRunDefinition Run, BossDigDefinition Dig, BossStormDefinition Storm,
        double CloudRadiusMeters, double ConcedeSeconds);
}
