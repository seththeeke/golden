using System.Collections;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Presentation.Equipment;
using Golden.Runtime.Collection;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Equipment
{
    /// <summary>docs/specs/16-equipment-tiers.md section 8: the pocket black holes are thrown, land within range, pull hair into coins, stop at five and collapse.</summary>
    public sealed class BlackHoleTests : InputTestFixture
    {
        private const float LandWaitSeconds = 3.5f;
        private const float BetweenThrowsSeconds = 0.6f;

        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private BlackHoleLauncher _launcher = null!;
        private BlackHoleView _view = null!;
        private HeldToolView _held = null!;

        private static ZoneId Pile => new ZoneId("pg-pile-04");

        private static Vector3 PileCenter => new Vector3(4f, 0f, 3f);

        private BlackHoleSystem BlackHoles => _player.Session.BlackHoles;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        /// <summary>Loads the playground with the pocket black holes, standing 2.5 m south of <c>pg-pile-04</c> and looking at it.</summary>
        private IEnumerator Load()
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(new EquipmentId("pocket-black-holes"));
            yield return _player.Settle(new Vector3(4f, 0f, 0.5f));
            _player.Look.LookAt(PileCenter + new Vector3(0f, 0.3f, 0f));
            _launcher = _player.Motor.GetComponent<BlackHoleLauncher>();
            _view = Object.FindAnyObjectByType<BlackHoleView>();
            _held = Object.FindAnyObjectByType<HeldToolView>();
            Assert.IsNotNull(_launcher, "the player has no BlackHoleLauncher");
            Assert.IsNotNull(_view, "the scene has no BlackHoleView");
            yield return null;
            yield return null;
        }

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        /// <summary>Waits until body <paramref name="id"/> is active or <see cref="LandWaitSeconds"/> pass.</summary>
        private IEnumerator WaitForLanding(int id)
        {
            var waited = 0f;
            while (waited < LandWaitSeconds && State(id) != BlackHoleState.ACTIVE)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        private BlackHoleState? State(int id)
        {
            foreach (var body in BlackHoles.Bodies)
            {
                if (body.Id == id)
                {
                    return body.State;
                }
            }

            return null;
        }

        private BlackHole? Body(int id)
        {
            foreach (var body in BlackHoles.Bodies)
            {
                if (body.Id == id)
                {
                    return body;
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator AClickThrowsABodyThatLandsWithinTheThrowRange()
        {
            yield return Load();
            Assert.AreEqual(0, BlackHoles.Bodies.Count);
            yield return Click();
            Assert.AreEqual(ThrowOutcome.THROWN, _launcher.LastOutcome);
            Assert.AreEqual(1, BlackHoles.Bodies.Count);
            Assert.AreEqual(1, _launcher.LiveBodies);
            var id = BlackHoles.Bodies[0].Id;
            var physical = _launcher.BodyOf(id);
            Assert.IsNotNull(physical, "no physical body was spawned");
            Assert.AreEqual(2, physical!.gameObject.layer, "the body is not on Ignore Raycast");
            Assert.IsTrue(_held.ShownRig is BlackHoleLauncherRig, "the palm emitter is not shown");
            Assert.IsTrue(_held.ShownRig!.IsMoving, "the orb did not shoot from the palm");
            var origin = _launcher.OriginOf(id);
            var range = (float)BlackHoles.EffectiveRangeMeters;

            yield return WaitForLanding(id);
            var body = Body(id);
            Assert.IsNotNull(body);
            Assert.AreEqual(BlackHoleState.ACTIVE, body!.State, "the body did not land");
            var landed = new Vector2(body.Position.X - origin.x, body.Position.Z - origin.z).magnitude;
            Assert.LessOrEqual(landed, range + 0.5f, $"landed {landed:0.00} m from the throw, range {range:0.00} m");
            Assert.IsTrue(physical.isKinematic, "a landed body still falls");
            Assert.AreEqual(1, _view.DrawnBodies);
        }

        [UnityTest]
        public IEnumerator ALandedBodyPullsHairFromAPileAndCoinsRise()
        {
            yield return Load();
            var hairBefore = _player.Session.Hair.Remaining(Pile);
            var coinsBefore = _player.Session.Economy.BalanceCoins;
            Assert.Greater(hairBefore, 0);
            yield return Click();
            Assert.AreEqual(ThrowOutcome.THROWN, _launcher.LastOutcome);
            var id = BlackHoles.Bodies[0].Id;
            BlackHoles.Land(id, new System.Numerics.Vector3(PileCenter.x, PileCenter.y + 0.6f, PileCenter.z));
            Assert.AreEqual(BlackHoleState.ACTIVE, State(id));
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Assert.Less(_player.Session.Hair.Remaining(Pile), hairBefore, "the body pulled no hair from the pile");
            Assert.Greater(_player.Session.Economy.BalanceCoins, coinsBefore, "the pulled hair earned no coins");
            Assert.AreEqual(0, _player.Session.Container.ContentsHair, "pulled hair went to the bag");
            Assert.AreEqual(1, _view.DrawnBodies);
        }

        [UnityTest]
        public IEnumerator FiveThrowsSucceedAndASixthIsRefused()
        {
            yield return Load();
            var limit = _player.Session.Loadout.Equipped.MaxActive;
            Assert.AreEqual(5, limit);
            for (var i = 0; i < limit; i++)
            {
                yield return Click();
                Assert.AreEqual(ThrowOutcome.THROWN, _launcher.LastOutcome, $"throw {i + 1}");
                yield return PlayerTestSupport.Hold(BetweenThrowsSeconds, _ => { });
            }

            Assert.AreEqual(limit, BlackHoles.Bodies.Count);
            yield return Click();
            Assert.AreEqual(ThrowOutcome.LIMIT_REACHED, _launcher.LastOutcome);
            Assert.AreEqual(limit, BlackHoles.Bodies.Count);
            Assert.AreEqual(limit, _launcher.LiveBodies);
        }

        [UnityTest]
        public IEnumerator ABodyCollapsesAfterItsLifeAndItsViewAndBodyAreGone()
        {
            yield return Load();
            yield return Click();
            Assert.AreEqual(ThrowOutcome.THROWN, _launcher.LastOutcome);
            var id = BlackHoles.Bodies[0].Id;
            var bodyName = _launcher.BodyOf(id)!.gameObject.name;
            yield return WaitForLanding(id);
            Assert.AreEqual(BlackHoleState.ACTIVE, State(id));
            var life = (float)_player.Session.Loadout.Equipped.LifetimeSeconds;
            yield return PlayerTestSupport.Hold(life + 1f, _ => { });
            Assert.AreEqual(0, BlackHoles.Bodies.Count, "the body did not collapse");
            Assert.AreEqual(0, _launcher.LiveBodies);
            Assert.IsNull(_launcher.BodyOf(id));
            Assert.IsNull(GameObject.Find(bodyName), "the physical body was not destroyed");
            Assert.AreEqual(0, _view.DrawnBodies, "the body is still drawn");
        }
    }
}
