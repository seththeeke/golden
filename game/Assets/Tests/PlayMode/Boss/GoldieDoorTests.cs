using System;
using System.Collections;
using Golden.Core.Ids;
using Golden.DevTools.Panel;
using Golden.Presentation.Audio;
using Golden.Presentation.Boss;
using Golden.Runtime.Boss;
using Golden.Runtime.Doors;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using Golden.Runtime.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 8: Goldie's door, its sign and the passage portal in the playground.</summary>
    public sealed class GoldieDoorTests : InputTestFixture
    {
        private const string DoorPath = "Doors/pg-door-goldie";

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private DevPanel _panel = null!;
        private AudioCuePlayer _audio = null!;

        private DoorId GoldieDoor => new DoorId("pg-door-goldie");

        /// <summary>In front of Goldie's door, clear of <c>pg-pile-09</c>: the level's kick-out point.</summary>
        private Vector3 FrontOfDoor => new Vector3(0f, 0f, 23.5f);

        private Vector3 SignFace => new Vector3(0f, 2.05f, 24.45f);

        private Vector3 DoorFace => new Vector3(0f, 1.0f, 24.5f);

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
            _hud = UnityEngine.Object.FindAnyObjectByType<HudController>();
            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            _audio = UnityEngine.Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(_hud, "the playground has no Hud");
            Assert.IsNotNull(_panel, "the playground has no DevPanel");
            Assert.IsNotNull(_audio, "the playground has no AudioCuePlayer");
            yield return _player.Settle(position);
            _player.Look.LookAt(target);
            yield return null;
            yield return null;
        }

        private static DoorStation Station()
        {
            var door = GameObject.Find(DoorPath);
            Assert.IsNotNull(door, "the playground has no Goldie's door");
            return door.GetComponent<DoorStation>();
        }

        private static DoorSignView Sign()
        {
            var sign = GameObject.Find(DoorPath + "/GoldieSign");
            Assert.IsNotNull(sign, "Goldie's door has no sign");
            Assert.IsNotNull(sign.GetComponent<GoldieDoorSign>(), "the sign has no GoldieDoorSign");
            return sign.GetComponent<DoorSignView>();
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

        private IEnumerator TapE()
        {
            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BelowEightyPercentThePromptShowsBothSignLinesAndEDoesNothing()
        {
            yield return LoadFacing(FrontOfDoor, SignFace);
            var session = _player.Session;
            var definition = session.Definition.Level.Doors[GoldieDoor];
            Assert.AreEqual(0.8, definition.RequiredCleanliness, 1e-6, "Goldie's door is not gated at 0.80");
            Assert.AreEqual(new RoomId("goldies-room"), definition.ToRoom);
            Assert.Less(session.Hair.OverallCleanliness, 0.8);
            var percent = Math.Floor(session.Hair.OverallCleanliness * 100);
            Assert.AreEqual($"Clean 80% of the house to get access to Goldie's room\n{percent}% clean", _hud.PromptText);
            Assert.AreEqual(GameText.GoldieSign(0.8, session.Hair.OverallCleanliness), _hud.PromptText);
            Assert.IsFalse(_hud.PromptUsable);
            Assert.IsFalse(Sign().OnFloor, "the sign is on the floor below 80%");

            yield return TapE();
            Assert.IsFalse(session.Doors.IsOpen(GoldieDoor), "E opened Goldie's door below 80%");

            _player.Look.LookAt(DoorFace);
            yield return null;
            yield return null;
            Assert.AreEqual(GameText.GoldieSign(0.8, session.Hair.OverallCleanliness), _hud.PromptText, "the door itself does not show the sign");
            yield return TapE();
            Assert.IsFalse(session.Doors.IsOpen(GoldieDoor));
            Assert.IsTrue(Station().Blocker!.enabled);
        }

        [UnityTest]
        public IEnumerator SetCleanlinessToEightyDropsTheSignAndTheDoorOpens()
        {
            yield return LoadFacing(FrontOfDoor, DoorFace);
            var session = _player.Session;
            var sign = Sign();
            _audio.ClearHistory();
            _panel.Execute("Boss", "Set cleanliness to 80%");
            Assert.GreaterOrEqual(session.Hair.OverallCleanliness, 0.8);
            Assert.Less(session.Hair.OverallCleanliness, 0.9, "Set cleanliness cleared far more than it needed");
            Assert.IsTrue(sign.IsDropping, "the sign did not start to drop at the gate");
            CollectionAssert.Contains(_audio.History, AudioCueId.SIGN_DROP);

            yield return PlayerTestSupport.Hold(0.55f, _ => { });
            Assert.IsTrue(sign.OnFloor, "the sign took more than 0.5 s to drop");
            Assert.Less(sign.transform.Find("SignPivot").position.y, 0.1f, "the sign is not on the floor");

            yield return null;
            Assert.AreEqual("E  Open door", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);
            yield return TapE();
            Assert.IsTrue(session.Doors.IsOpen(GoldieDoor));
            Assert.IsFalse(Station().Blocker!.enabled);
        }

        [UnityTest]
        public IEnumerator ASessionThatStartsPastTheGateShowsTheSignOnTheFloor()
        {
            yield return _player.Load();
            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            _panel.Execute("Boss", "Set cleanliness to 80%");
            var sign = Sign();
            sign.Bind(_player.Session);
            Assert.IsTrue(sign.OnFloor);
            Assert.IsFalse(sign.IsDropping);
        }

        [UnityTest]
        public IEnumerator ThePassagePortalMovesThePlayerIntoTheArenaFacingTheBed()
        {
            yield return LoadFacing(FrontOfDoor, DoorFace);
            var session = _player.Session;
            session.Doors.DevOpenAll();
            var boss = session.Definition.Level.Boss!;
            yield return _player.Settle(new Vector3(0f, 0f, 26.5f));
            _player.Look.SetAim(0f, 0f);
            Press(_keyboard.wKey);
            yield return WaitFor(() => _player.Motor.transform.position.y < -100f, 4f);
            Release(_keyboard.wKey);
            Assert.Less(_player.Motor.transform.position.y, -100f, "the passage portal did not move the player into the arena");

            var driver = UnityEngine.Object.FindAnyObjectByType<BossDriver>();
            var entrance = driver.ArenaEntrance!;
            var position = _player.Motor.transform.position;
            Assert.AreEqual(entrance.position.x, position.x, 0.5f);
            Assert.AreEqual(entrance.position.z, position.z, 0.5f);
            Assert.AreEqual(boss.ArenaCenter.Y, position.y, 0.2f, "the player did not land on the arena's floor");

            var toBed = new Vector3(boss.BedCenter.X, 0f, boss.BedCenter.Z) - new Vector3(position.x, 0f, position.z);
            Assert.Less(Vector3.Angle(_player.Motor.transform.forward, toBed), 5f, "the player does not face the bed");

            var fader = UnityEngine.Object.FindAnyObjectByType<ScreenFader>();
            yield return WaitFor(() => !fader.IsFading, 1f);
            Assert.AreEqual(0f, fader.Alpha, 1e-3f, "the screen did not fade back in");
        }
    }
}
