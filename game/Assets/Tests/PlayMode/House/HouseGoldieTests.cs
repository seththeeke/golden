using System;
using System.Collections;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.DevTools.Panel;
using Golden.Runtime.Boss;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/27-final-boss.md leg BOSS-6: Goldie's door, the passage portal and the boss in the house.</summary>
    public sealed class HouseGoldieTests : InputTestFixture
    {
        private const string Scene = "House";

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        private DoorId GoldieDoor => new DoorId("house-door-goldie");

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private static IEnumerator WaitFor(Func<bool> condition, float limitSeconds)
        {
            var waited = 0f;
            while (!condition() && waited < limitSeconds)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        [UnityTest]
        public IEnumerator TheHouseBossIsGatedAtEightyPercentAndValidates()
        {
            yield return _player.Load(Scene);
            var definition = _player.Session.Definition;
            var boss = definition.Level.Boss;
            Assert.IsNotNull(boss, "the house level has no boss");
            Assert.AreEqual(GoldieDoor, boss!.Door);
            var door = definition.Level.Doors[GoldieDoor];
            Assert.AreEqual(0.8, door.RequiredCleanliness, 1e-6, "Goldie's door is not gated at 0.80");
            Assert.AreEqual(new RoomId("house-hall-east"), door.FromRoom);
            Assert.AreEqual(new RoomId("goldies-room"), door.ToRoom);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
            Assert.Less(boss.ArenaCenter.Y, -100f, "the house arena is not below the house");
            Assert.Greater(boss.ArenaCenter.X, 40f, "the house arena is not east of Goldie's door");
        }

        [UnityTest]
        public IEnumerator ThePassagePortalLeadsIntoTheHouseArena()
        {
            yield return _player.Load(Scene);
            _player.Session.Doors.DevOpenAll();
            var boss = _player.Session.Definition.Level.Boss!;
            yield return _player.Settle(new Vector3(36.5f, 0f, 2.9f));
            _player.Look.SetAim(90f, 0f);
            Press(_keyboard.wKey);
            yield return WaitFor(() => _player.Motor.transform.position.y < -100f, 4f);
            Release(_keyboard.wKey);
            Assert.Less(_player.Motor.transform.position.y, -100f, "the passage portal did not move the player into the arena");
            Assert.AreEqual(boss.ArenaCenter.Y, _player.Motor.transform.position.y, 0.2f, "the player did not land on the arena's floor");
            var entrance = UnityEngine.Object.FindAnyObjectByType<BossDriver>().ArenaEntrance!;
            Assert.AreEqual(entrance.position.x, _player.Motor.transform.position.x, 0.5f);
            Assert.AreEqual(entrance.position.z, _player.Motor.transform.position.z, 0.5f);
        }

        [UnityTest]
        public IEnumerator GoToGoldiesRoomReachesTheHouseArena()
        {
            yield return _player.Load(Scene);
            UnityEngine.Object.FindAnyObjectByType<DevPanel>().Execute("Boss", "Go to Goldie's room");
            yield return null;
            yield return null;
            Assert.Less(_player.Motor.transform.position.y, -100f, "Go to Goldie's room did not reach the arena");
        }
    }
}
