using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Presentation.Audio;
using Golden.Presentation.Doors;
using Golden.Runtime.Doors;
using Golden.Runtime.Hud;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Doors
{
    /// <summary>docs/specs/13-doors.md section 8: the playground's doors.</summary>
    public sealed class DoorPlayTests : InputTestFixture
    {
        private const float SlideMeters = 1.4f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private AudioCuePlayer _audio = null!;

        private DoorId WestId => new DoorId("pg-door-west");

        private DoorId EastId => new DoorId("pg-door-east");

        private Vector3 WestFace => new Vector3(-6f, 1.2f, 10.25f);

        private Vector3 EastFace => new Vector3(6f, 1.2f, 10.25f);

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

        private IEnumerator LoadFacing(Vector3 position, Vector3 target)
        {
            yield return _player.Load();
            _hud = Object.FindAnyObjectByType<HudController>();
            _audio = Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(_hud, "the playground has no Hud");
            Assert.IsNotNull(_audio, "the playground has no AudioCuePlayer");
            yield return _player.Settle(position);
            _player.Look.LookAt(target);
            yield return null;
            yield return null;
        }

        private static DoorStation Station(string id)
        {
            var door = GameObject.Find("Doors/" + id);
            Assert.IsNotNull(door, $"the playground has no door {id}");
            var station = door.GetComponent<DoorStation>();
            Assert.IsNotNull(station, $"{id} has no DoorStation");
            return station;
        }

        private static DoorView View(DoorStation station)
        {
            var view = station.GetComponentInChildren<DoorView>();
            Assert.IsNotNull(view, $"{station.name} has no DoorView");
            return view;
        }

        private static Transform Panel(DoorStation station)
        {
            var panel = station.transform.Find("Panel");
            Assert.IsNotNull(panel, $"{station.name} has no Panel");
            return panel;
        }

        [UnityTest]
        public IEnumerator TheSessionHoldsBothSceneDoors()
        {
            yield return _player.Load();
            var level = _player.Session.Definition.Level;
            Assert.IsTrue(level.Rooms.Items.Any(room => room.Id == new RoomId("north-room")), "PlaygroundLevel has no north-room");
            // The two north-room doors and Goldie's door (docs/specs/27-final-boss.md rule 7.1).
            Assert.AreEqual(3, level.Doors.Count);
            var west = level.Doors[WestId];
            var east = level.Doors[EastId];
            Assert.AreEqual("West Door", west.DisplayName);
            Assert.AreEqual("East Door", east.DisplayName);
            Assert.IsNull(west.BlockedBy);
            Assert.AreEqual(new ZoneId("pg-pile-06"), east.BlockedBy);
            foreach (var door in new[] { west, east })
            {
                Assert.AreEqual(new RoomId("playground"), door.FromRoom, door.Id.Value);
                Assert.AreEqual(new RoomId("north-room"), door.ToRoom, door.Id.Value);
            }

            var registry = Object.FindAnyObjectByType<GameRoot>().DoorRegistry;
            Assert.IsNotNull(registry, "GameRoot.doorRegistry is not set");
            Assert.AreEqual(3, registry!.Doors.Count);
            Assert.IsFalse(_player.Session.Doors.IsOpen(WestId));
            Assert.IsFalse(_player.Session.Doors.IsOpen(EastId));
            Assert.IsFalse(Station("pg-door-west").IsOpen);
            Assert.IsTrue(Station("pg-door-west").Blocker!.enabled);
        }

        [UnityTest]
        public IEnumerator TheWestDoorOpensSlidesWestAndLetsThePlayerThrough()
        {
            yield return LoadFacing(new Vector3(-6f, 0f, 8.5f), WestFace);
            var station = Station("pg-door-west");
            var view = View(station);
            var panel = Panel(station);
            var closedX = panel.position.x;
            Assert.AreEqual("E  Open door", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);

            _audio.ClearHistory();
            Press(_keyboard.eKey);
            yield return null;
            Assert.IsTrue(_player.Session.Doors.IsOpen(WestId));
            Assert.IsTrue(station.IsOpen);
            Assert.IsFalse(station.Blocker!.enabled, "the doorway stayed blocked in the frame the door opened");
            CollectionAssert.Contains(_audio.History, AudioCueId.DOOR_OPEN);
            Assert.IsTrue(view.IsSliding);
            Release(_keyboard.eKey);

            // The press frame plus 0.42 s of frames stays within the 0.45 s the spec allows.
            yield return PlayerTestSupport.Hold(0.42f, _ => { });
            Assert.IsFalse(view.IsSliding, "the panel was still sliding after 0.45 s");
            Assert.AreEqual(1f, view.OpenFraction, 1e-4f);
            Assert.AreEqual(closedX - SlideMeters, panel.position.x, 0.01f);

            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(3f, _ => { });
            Release(_keyboard.wKey);
            Assert.Greater(_player.Motor.transform.position.z, 12f, "the player did not walk into the north room");
        }

        [UnityTest]
        public IEnumerator TheEastDoorIsBlockedByHairUntilThePileIsCleared()
        {
            yield return LoadFacing(new Vector3(6f, 0f, 7.6f), EastFace);
            var station = Station("pg-door-east");
            Assert.AreEqual("Blocked by hair", _hud.PromptText);
            Assert.IsFalse(_hud.PromptUsable);

            _audio.ClearHistory();
            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            yield return null;
            Assert.IsFalse(_player.Session.Doors.IsOpen(EastId));
            Assert.IsFalse(station.IsOpen);
            Assert.IsTrue(station.Blocker!.enabled);
            CollectionAssert.DoesNotContain(_audio.History, AudioCueId.DOOR_OPEN);

            _player.Session.Hair.DevClear(new ZoneId("pg-pile-06"));
            yield return null;
            yield return null;
            Assert.AreEqual("E  Open door", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);

            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            Assert.IsTrue(_player.Session.Doors.IsOpen(EastId));
            Assert.IsTrue(station.IsOpen);
            Assert.IsFalse(station.Blocker!.enabled);
            CollectionAssert.Contains(_audio.History, AudioCueId.DOOR_OPEN);
        }

        [UnityTest]
        public IEnumerator WalkingIntoAClosedDoorDoesNotPassIt()
        {
            yield return LoadFacing(new Vector3(-6f, 0f, 8.5f), WestFace);
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Release(_keyboard.wKey);
            Assert.Less(_player.Motor.transform.position.z, 10f, "the player walked through a closed door");
            Assert.IsFalse(_player.Session.Doors.IsOpen(WestId));
        }

        [UnityTest]
        public IEnumerator ADoorAlreadyOpenAtBindShowsOpenWithNoSlide()
        {
            yield return _player.Load();
            var station = Station("pg-door-east");
            var view = View(station);
            var panel = Panel(station);
            var closedX = panel.position.x;
            _player.Session.Doors.DevOpenAll();
            view.Bind(_player.Session);
            station.Bind(_player.Session);
            Assert.IsFalse(view.IsSliding);
            Assert.AreEqual(1f, view.OpenFraction);
            Assert.AreEqual(closedX + SlideMeters, panel.position.x, 0.01f);
            Assert.IsTrue(station.IsOpen);
            Assert.IsFalse(station.Blocker!.enabled);
            Assert.IsFalse(station.CanInteract(out var reason));
            Assert.AreEqual(string.Empty, reason);
        }
    }
}
