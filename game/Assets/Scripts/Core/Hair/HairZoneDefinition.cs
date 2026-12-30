using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Hair
{
    /// <summary>A zone of hair: a sphere with an amount of hair, in a room.</summary>
    /// <param name="Id">The zone's id.</param>
    /// <param name="RoomId">The room the zone belongs to.</param>
    /// <param name="Center">The sphere's center, in meters.</param>
    /// <param name="RadiusMeters">The sphere's radius.</param>
    /// <param name="InitialHair">The hair the zone starts with.</param>
    /// <param name="Shape">How the hair is laid out.</param>
    public sealed record HairZoneDefinition(ZoneId Id, RoomId RoomId, Vector3 Center, double RadiusMeters, double InitialHair, HairZoneShape Shape);
}
