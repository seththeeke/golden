using System;
using System.Collections;
using Golden.Core.Boss;
using Golden.DevTools.Panel;
using Golden.Presentation.Boss;
using Golden.Runtime.Boss;
using Golden.Runtime.Collection;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using Golden.Runtime.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Numerics = System.Numerics;

namespace Golden.Runtime.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 8 and leg BOSS-4: a final battle attempt in the playground's arena.</summary>
    public sealed class BossBattleTests : InputTestFixture
    {
        private Keyboard _keyboard = null!;
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private DevPanel _panel = null!;
        private BossDriver _driver = null!;

        private BossDefinition Definition => _player.Session.Definition.Level.Boss!;

        private BossEncounter Encounter => _player.Session.Boss;

        private Vector3 PlayerPosition => _player.Motor.transform.position;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator Load()
        {
            yield return _player.Load();
            _hud = UnityEngine.Object.FindAnyObjectByType<HudController>();
            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            _driver = UnityEngine.Object.FindAnyObjectByType<BossDriver>();
            Assert.IsNotNull(_hud, "the playground has no Hud");
            Assert.IsNotNull(_panel, "the playground has no DevPanel");
            Assert.IsNotNull(_driver, "the playground has no BossDriver");
            Assert.IsNotNull(_player.Session.Definition.Level.Boss, "the playground level has no boss");
        }

        private static Vector3 Unity(Numerics.Vector3 point) => new Vector3(point.X, point.Y, point.Z);

        private static IEnumerator WaitFor(Func<bool> condition, float limitSeconds)
        {
            var waited = 0f;
            while (!condition() && waited < limitSeconds)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        private double BedDistance(Vector3 position)
        {
            var center = Definition.BedCenter;
            var half = Definition.BedHalfExtents;
            var dx = Mathf.Max(0f, Mathf.Abs(position.x - center.X) - half.X);
            var dz = Mathf.Max(0f, Mathf.Abs(position.z - center.Z) - half.Z);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EAtTheBedBeginsAndThePlayerCannotMoveInTheIntro()
        {
            yield return Load();
            _panel.Execute("Boss", "Set cleanliness to 80%");
            _driver.TeleportBesideBed();
            yield return null;
            yield return _player.Settle(PlayerPosition);
            _player.Look.LookAt(Unity(Definition.BedCenter));
            yield return null;
            yield return null;
            Assert.AreEqual("E  " + GameText.BeginFinalBattle, _hud.PromptText);

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step, "E at the bed did not begin the battle");
            Assert.IsTrue(_driver.GatesClosed, "the gate did not shut");

            var before = PlayerPosition;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(1f, _ => { });
            Release(_keyboard.wKey);
            Assert.AreEqual(BossStep.INTRO, Encounter.Step);
            Assert.Less(Vector3.Distance(new Vector3(before.x, 0f, before.z), new Vector3(PlayerPosition.x, 0f, PlayerPosition.z)), 0.05f, "the player moved in the intro");
        }

        [UnityTest]
        public IEnumerator TheHudPanelReplacesTheContainerLine()
        {
            yield return Load();
            var container = _hud.GetComponent<UIDocument>().rootVisualElement.Q("container");
            Assert.IsFalse(_hud.BattleShowing);
            Assert.AreEqual(DisplayStyle.Flex, container.style.display.value);

            _panel.Execute("Boss", "Fight from Phase 1");
            yield return null;
            yield return null;
            Assert.IsTrue(_hud.BattleShowing);
            Assert.AreEqual(GameText.BossPhase(1), _hud.BattlePhaseText);
            Assert.AreEqual(GameText.BossTimer(Encounter.TimeRemainingSeconds), _hud.BattleTimerText);
            Assert.AreEqual(GameText.BossPiles(_player.Session.BossHair.Piles.Count), _hud.BattlePilesText);
            Assert.IsNull(_hud.BattleWaveText);
            Assert.IsFalse(_hud.BattleTimerRed);
            Assert.AreEqual(DisplayStyle.None, container.style.display.value, "the container line still shows");
        }

        [UnityTest]
        public IEnumerator CollectingClumpsLeavesTheContainerUnchanged()
        {
            yield return Load();
            _panel.Execute("Boss", "Fight from Phase 1");
            var hair = _player.Session.BossHair;
            yield return WaitFor(() => hair.Piles.Count > 0, 10f);
            Assert.Greater(hair.Piles.Count, 0, "Goldie dropped no clump");

            var pile = hair.Piles[0];
            var center = Unity(pile.Center);
            var outward = center - Unity(Definition.ArenaCenter);
            outward.y = 0f;
            outward = outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.back;
            yield return _player.Settle(center - (outward * 1.5f));
            _player.Look.LookAt(center);
            yield return null;
            yield return null;

            var contents = _player.Session.Container.ContentsHair;
            var remaining = hair.Remaining(pile.Id);
            yield return Tap(_mouse.leftButton);
            var driver = _player.Motor.GetComponent<CollectionDriver>();
            Assert.AreEqual(Golden.Core.Collection.CollectionOutcome.COLLECTED, driver.LastResult.Outcome, "the click did not collect the clump");
            Assert.Less(hair.Remaining(pile.Id), remaining, "the clump lost no hair");
            Assert.AreEqual(contents, _player.Session.Container.ContentsHair, 1e-9, "boss hair went into the container");
        }

        [UnityTest]
        public IEnumerator LosePhasePutsThePlayerOutsideGoldiesDoor()
        {
            yield return Load();
            _panel.Execute("Boss", "Fight from Phase 1");
            yield return null;
            _panel.Execute("Boss", "Lose phase");
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
            yield return WaitFor(() => PlayerPosition.y > -100f, 3f);
            yield return PlayerTestSupport.Hold(0.6f, _ => { });
            var kickOut = Unity(Definition.KickOutPoint);
            Assert.Less(Vector3.Distance(new Vector3(kickOut.x, 0f, kickOut.z), new Vector3(PlayerPosition.x, 0f, PlayerPosition.z)), 0.5f, "the player is not at the kick-out point");
            Assert.AreEqual(Definition.KickOutYawDegrees, Mathf.DeltaAngle(0f, _player.Motor.transform.eulerAngles.y), 2f);
            Assert.IsFalse(_driver.GatesClosed);
        }

        [UnityTest]
        public IEnumerator WinPhaseThreeTimesReachesTheConcession()
        {
            yield return Load();
            _panel.Execute("Boss", "Fight from Phase 1");
            yield return null;
            for (var i = 0; i < 3; i++)
            {
                _panel.Execute("Boss", "Win phase");
                yield return null;
            }

            Assert.AreEqual(BossStep.CONCEDE, Encounter.Step);
            Assert.AreEqual(0, _player.Session.BossHair.Piles.Count);
            Assert.IsTrue(_player.Motor.MovementLocked, "the player can move in the concession");
        }

        [UnityTest]
        public IEnumerator GoToGoldiesRoomReachesTheArenaBelowEightyPercent()
        {
            yield return Load();
            Assert.Less(_player.Session.Hair.OverallCleanliness, 0.8);
            _panel.Execute("Boss", "Go to Goldie's room");
            yield return WaitFor(() => PlayerPosition.y < -100f, 2f);
            var entrance = _driver.ArenaEntrance!.position;
            Assert.Less(Vector3.Distance(entrance, PlayerPosition), 0.5f, "the player is not at the arena's entrance");
            Assert.AreEqual(BossStep.IDLE, Encounter.Step);
        }

        [UnityTest]
        public IEnumerator EachFightFromPhaseBeginsThatPhaseByTheBed([Values(1, 2, 3)] int phase)
        {
            yield return Load();
            _panel.Execute("Boss", $"Fight from Phase {phase}");
            yield return null;
            var expected = phase == 1 ? BossStep.RUN : phase == 2 ? BossStep.GROW : BossStep.RAGE;
            Assert.AreEqual(expected, Encounter.Step);
            Assert.AreEqual(phase, Encounter.Phase);
            if (phase == 3)
            {
                var flat = PlayerPosition - Unity(Definition.ArenaCenter);
                flat.y = 0f;
                Assert.That(flat.magnitude, Is.InRange(Definition.CloudRadiusMeters + 0.5, Definition.CloudRadiusMeters + 1.5), "the player is not just outside the storm cloud");
            }
            else
            {
                Assert.LessOrEqual(BedDistance(PlayerPosition), Definition.BedReachMeters + 0.1, "the player is not beside the bed");
            }

            Assert.Greater(BedDistance(PlayerPosition), 0.1, "the player is inside the bed");
        }

        [UnityTest]
        public IEnumerator TheCloudBlocksThePlayerDuringTheStorm()
        {
            yield return Load();
            _panel.Execute("Boss", "Fight from Phase 3");
            yield return null;
            yield return null;
            Assert.IsTrue(_driver.CloudBlocking, "the cloud does not block in the rage");
            var cloud = UnityEngine.Object.FindAnyObjectByType<StormCloudView>();
            Assert.IsTrue(cloud.IsShowing);

            yield return WaitFor(() => Encounter.Step == BossStep.STORM, (float)Definition.Intro.RageSeconds + 1f);
            Assert.AreEqual(BossStep.STORM, Encounter.Step);
            Assert.IsTrue(_driver.CloudBlocking, "the cloud does not block in the storm");

            var center = Unity(Definition.ArenaCenter);
            var radius = (float)Definition.CloudRadiusMeters;
            yield return _player.Settle(center + (Vector3.back * (radius + 3f)));
            _player.Look.SetAim(0f, 0f);
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Release(_keyboard.wKey);
            var flat = new Vector2(PlayerPosition.x - center.x, PlayerPosition.z - center.z).magnitude;
            Assert.GreaterOrEqual(flat, radius - 0.05f, "the player walked into the cloud");
        }

        [UnityTest]
        public IEnumerator AHairballLandingOnThePlayerShowsTheSplatForTwoSeconds()
        {
            yield return Load();
            var splats = 0;
            _player.Session.Events.Subscribe<PlayerSplatted>(_ => splats++);
            _panel.Execute("Boss", "Fight from Phase 3");
            yield return null;
            var center = Unity(Definition.ArenaCenter);
            yield return _player.Settle(center + (Vector3.back * ((float)Definition.CloudRadiusMeters + 6f)));

            // Half of each wave aims at the player's position; a player who stands still is hit within a few waves.
            yield return WaitFor(() => splats > 0, 80f);
            Assert.Greater(splats, 0, "no hairball landed on the player");
            var overlay = UnityEngine.Object.FindAnyObjectByType<SplatOverlay>();
            Assert.IsTrue(overlay.IsShowing, "the splat does not show");
            Assert.AreEqual(Definition.Storm.SplatSeconds, overlay.RemainingSeconds, 0.05);

            var before = splats;
            yield return PlayerTestSupport.Hold(1.9f, _ => { });
            Assert.IsTrue(overlay.IsShowing || splats > before, "the splat ended before 2 s");
            if (splats == before)
            {
                yield return PlayerTestSupport.Hold(0.15f, _ => { });
                Assert.IsTrue(!overlay.IsShowing || splats > before, "the splat lasted past 2 s");
            }
        }
    }
}
