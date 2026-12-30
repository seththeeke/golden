using System.Linq;
using System.Numerics;
using Golden.Core.Definitions;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    public sealed class ConfigValidatorHairTests
    {
        private static string[] Problems(GameDefinition definition) =>
            ConfigValidator.Validate(definition).Select(p => p.Path + ": " + p.Message).ToArray();

        private static GameDefinition WithZones(params HairZoneDefinition[] zones)
        {
            var game = TestDefinitions.Game();
            return game with { Level = game.Level with { Zones = TestDefinitions.Zones(zones) } };
        }

        [Test]
        public void TheTestGameIsValid()
        {
            CollectionAssert.IsEmpty(Problems(TestDefinitions.Game()));
        }

        [Test]
        public void NeedsARoom()
        {
            var game = TestDefinitions.Game();
            var level = game.Level with { Rooms = TestDefinitions.Rooms(), Zones = TestDefinitions.Zones() };
            CollectionAssert.AreEqual(new[] { "Level.Rooms: has no room" }, Problems(game with { Level = level }));
        }

        [Test]
        public void RoomNameNotEmpty()
        {
            var game = TestDefinitions.Game();
            var level = game.Level with { Rooms = TestDefinitions.Rooms(TestDefinitions.Room() with { DisplayName = " " }) };
            CollectionAssert.AreEqual(new[] { "Room.room-a.DisplayName: is empty" }, Problems(game with { Level = level }));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void RadiusAndHairFiniteAndAboveZero(double value)
        {
            var zone = TestDefinitions.Zone("zone-a") with { RadiusMeters = value, InitialHair = value };
            CollectionAssert.AreEqual(
                new[] { "Zone.zone-a.RadiusMeters: must be finite and above 0", "Zone.zone-a.InitialHair: must be finite and above 0" },
                Problems(WithZones(zone)));
        }

        [Test]
        public void ZoneRoomMustExist()
        {
            var zone = TestDefinitions.Zone("zone-a") with { RoomId = new RoomId("attic") };
            CollectionAssert.AreEqual(new[] { "Zone.zone-a.RoomId: unknown room attic" }, Problems(WithZones(zone)));
        }

        [Test]
        public void ZoneCentersAtLeastATenthApart()
        {
            var b = TestDefinitions.Zone("zone-b") with { Center = new Vector3(0.09f, 0, 0) };
            var c = TestDefinitions.Zone("zone-c") with { Center = new Vector3(0.2f, 0, 0) };
            CollectionAssert.AreEqual(new[] { "Zone.zone-b.Center: closer than 0.1 m to zone-a" }, Problems(WithZones(TestDefinitions.Zone("zone-a"), b, c)));
        }

        [TestCase(0.0)]
        [TestCase(1.0)]
        [TestCase(double.NaN)]
        public void ThresholdWithinZeroAndOneExclusive(double threshold)
        {
            var game = TestDefinitions.Game() with { HairWorld = new HairWorldDefinition(threshold, 0.01) };
            CollectionAssert.AreEqual(new[] { "HairWorld.BlockingThresholdFraction: must be within 0 and 1, exclusive" }, Problems(game));
        }

        [TestCase(0.0)]
        [TestCase(double.PositiveInfinity)]
        public void EpsilonAboveZero(double epsilon)
        {
            var game = TestDefinitions.Game() with { HairWorld = new HairWorldDefinition(0.1, epsilon) };
            CollectionAssert.AreEqual(new[] { "HairWorld.CleanEpsilonHair: must be finite and above 0" }, Problems(game));
        }
    }
}
