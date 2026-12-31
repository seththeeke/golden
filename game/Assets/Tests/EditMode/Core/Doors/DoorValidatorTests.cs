using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Doors
{
    /// <summary>docs/specs/13-doors.md rule 3.3.</summary>
    public sealed class DoorValidatorTests
    {
        private static string[] Problems(params DoorDefinition[] doors)
        {
            var game = TestDefinitions.DoorGame();
            game = game with { Level = game.Level with { Doors = TestDefinitions.Doors(doors) } };
            return ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();
        }

        [Test]
        public void TheTestGamesHaveNoDoorProblem()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game()));
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.DoorGame()));
        }

        [Test]
        public void AnEmptyDisplayNameIsReported()
        {
            CollectionAssert.AreEqual(new[] { "Level.Doors[pg-door-west]: display name is empty" }, Problems(TestDefinitions.WestDoor() with { DisplayName = " " }));
        }

        [Test]
        public void UnknownRoomsAreReported()
        {
            CollectionAssert.AreEqual(
                new[] { "Level.Doors[pg-door-west]: unknown room attic", "Level.Doors[pg-door-west]: unknown room cellar" },
                Problems(TestDefinitions.WestDoor() with { FromRoom = new RoomId("attic"), ToRoom = new RoomId("cellar") }));
        }

        [Test]
        public void ADoorFromARoomToItselfIsReported()
        {
            CollectionAssert.AreEqual(
                new[] { "Level.Doors[pg-door-west]: joins room room-a to itself" },
                Problems(TestDefinitions.WestDoor() with { ToRoom = new RoomId("room-a") }));
        }

        [Test]
        public void AnUnknownBlockingZoneIsReported()
        {
            CollectionAssert.AreEqual(
                new[] { "Level.Doors[pg-door-east]: unknown zone pg-pile-99" },
                Problems(TestDefinitions.EastDoor() with { BlockedBy = new ZoneId("pg-pile-99") }));
        }

        [Test]
        public void ABlockingZoneOutsideTheFromRoomIsReported()
        {
            CollectionAssert.AreEqual(
                new[] { "Level.Doors[pg-door-east]: blocking zone pg-pile-06 is not in room north-room" },
                Problems(TestDefinitions.EastDoor() with { FromRoom = new RoomId("north-room"), ToRoom = new RoomId("room-a") }));
        }
    }
}
