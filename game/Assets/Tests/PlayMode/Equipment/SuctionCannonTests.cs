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
    /// <summary>docs/specs/16-equipment-tiers.md section 8: the three suction cannons at <c>pg-pile-05</c> (300 hair).</summary>
    public sealed class SuctionCannonTests : InputTestFixture
    {
        private const float RateSeconds = 0.25f;
        private const double RefillBelowHair = 150;

        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HeldToolView _view = null!;
        private CollectionDriver _driver = null!;

        private static ZoneId Pile => new ZoneId("pg-pile-05");

        private SuctionCannonRig Rig => (SuctionCannonRig)_view.ShownRig!;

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

        /// <summary>Loads the playground, swaps in the portable bin for a bagging cannon, grants <paramref name="tool"/> and aims at <c>pg-pile-05</c> from its south edge.</summary>
        private IEnumerator Load(string tool, bool portableBin)
        {
            yield return _player.Load();
            if (portableBin)
            {
                _player.Session.Container.Replace(new ContainerId("portable-bin"));
            }

            _player.Session.Loadout.Grant(new EquipmentId(tool));
            yield return _player.Settle(new Vector3(-2f, 0f, 2.5f));
            _player.Look.LookAt(new Vector3(-2f, 0.3f, 6f));
            _view = Object.FindAnyObjectByType<HeldToolView>();
            _driver = _player.Motor.GetComponent<CollectionDriver>();
            yield return null;
            yield return null;
        }

        /// <summary>The hair left in every zone of the level.</summary>
        private double TotalHair()
        {
            var total = 0.0;
            foreach (var zone in _player.Session.Definition.Level.Zones.Items)
            {
                total += _player.Session.Hair.Remaining(zone.Id);
            }

            return total;
        }

        /// <summary>Holds the button down for <paramref name="seconds"/>, refilling the piles whenever <c>pg-pile-05</c> runs low, so the cannon never runs dry.</summary>
        private IEnumerator HoldTopped(float seconds)
        {
            Press(_mouse.leftButton);
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_player.Session.Hair.Remaining(Pile) < RefillBelowHair)
                {
                    _player.Session.Hair.DevRefillAll();
                }
            }
        }

        private IEnumerator ShowsItsRig(string tool, ToolModelKind kind)
        {
            yield return Load(tool, false);
            var rig = _view.ShownRig;
            Assert.IsNotNull(rig, $"{tool} shows no rig");
            Assert.AreEqual(kind, rig!.Kind);
            Assert.IsInstanceOf<SuctionCannonRig>(rig);
            Assert.IsTrue(rig.Root!.gameObject.activeInHierarchy, $"{kind}'s root is hidden");
            Assert.AreSame(rig.Tip, _view.ModelTip, "the model tip is not the muzzle");
            foreach (var other in _view.Rigs)
            {
                if (other != rig)
                {
                    Assert.IsFalse(other.Root!.gameObject.activeSelf, $"{other.Kind} shows beside {kind}");
                }
            }
        }

        /// <summary>Holds for <see cref="RateSeconds"/>, refilling after every frame, and compares the hair removed from the level with the effective rate times the frames' time.</summary>
        private IEnumerator CollectsAtItsRate(string tool, bool portableBin)
        {
            yield return Load(tool, portableBin);
            var hair = _player.Session.Hair;
            var rate = _player.Session.Collection.EffectiveRatePerSecond;
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome, $"{tool} did not collect at {Pile}");
            hair.DevRefillAll();
            var removed = 0.0;
            var elapsed = 0.0;
            while (elapsed < RateSeconds)
            {
                var before = TotalHair();
                yield return null;
                removed += before - TotalHair();
                elapsed += Time.deltaTime;
                Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
                hair.DevRefillAll();
            }

            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(rate * elapsed, removed, rate * elapsed * 0.02, $"{tool} removed {removed} hair in {elapsed} s");
        }

        private IEnumerator ShowsItsFunnelWhileHeld(string tool, bool portableBin)
        {
            yield return Load(tool, portableBin);
            Assert.IsFalse(Rig.FunnelVisible, "the funnel shows before the hold");
            yield return HoldTopped(0.3f);
            Assert.IsTrue(_player.Session.Collection.IsCollecting);
            Assert.IsTrue(Rig.FunnelVisible, "no funnel while held");
            Assert.Greater(Rig.StreamParticleCount, 0, "the stream has no particles while collecting");
            Release(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.IsFalse(Rig.FunnelVisible, "the funnel still shows 0.5 s after release");
        }

        [UnityTest]
        public IEnumerator TheExperimentG1ShowsItsRig() => ShowsItsRig("experiment-g1", ToolModelKind.EXPERIMENT_G1);

        [UnityTest]
        public IEnumerator TheFuriminatorShowsItsRig() => ShowsItsRig("furiminator", ToolModelKind.FURIMINATOR);

        [UnityTest]
        public IEnumerator TheParticleObliteratorShowsItsRig() => ShowsItsRig("particle-obliterator", ToolModelKind.PARTICLE_OBLITERATOR);

        [UnityTest]
        public IEnumerator TheExperimentG1CollectsAtItsRate() => CollectsAtItsRate("experiment-g1", true);

        [UnityTest]
        public IEnumerator TheFuriminatorCollectsAtItsRate() => CollectsAtItsRate("furiminator", true);

        [UnityTest]
        public IEnumerator TheParticleObliteratorCollectsAtItsRate() => CollectsAtItsRate("particle-obliterator", false);

        [UnityTest]
        public IEnumerator TheExperimentG1SparksAndJerksWhileHeld()
        {
            yield return Load("experiment-g1", true);
            Assert.AreEqual(0, Rig.SparkBursts);
            yield return HoldTopped(1.5f);
            Assert.IsTrue(_player.Session.Collection.IsCollecting);
            Assert.Greater(Rig.SparkBursts, 0, "no spark burst within 1.5 s of holding");
            Assert.IsTrue(Rig.IsMoving, "no recoil while held");
            Assert.Greater(Rig.StreamParticleCount, 0, "the stream has no particles while collecting");
            Release(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(1.5f, _ => { });
            Assert.IsFalse(Rig.IsMoving, "the recoil did not settle within 1.5 s of release");
        }

        [UnityTest]
        public IEnumerator TheFuriminatorShowsItsFunnelWhileHeld() => ShowsItsFunnelWhileHeld("furiminator", true);

        [UnityTest]
        public IEnumerator TheParticleObliteratorShowsItsFunnelWhileHeld() => ShowsItsFunnelWhileHeld("particle-obliterator", false);

        [UnityTest]
        public IEnumerator TheParticleObliteratorBanksToCoinsWithTheBagEmpty()
        {
            yield return Load("particle-obliterator", false);
            var economy = _player.Session.Economy;
            var before = economy.BalanceCoins;
            Press(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Release(_mouse.leftButton);
            yield return null;
            Assert.Less(_player.Session.Hair.Remaining(Pile), 300.0, "the obliterator took no hair");
            Assert.AreEqual(0, _player.Session.Container.ContentsHair, "hair went into the bag");
            Assert.Greater(economy.BalanceCoins, before, "no coins were banked");
            Assert.Greater(Rig.Pulses, 0, "no pulse ran along the barrel");
        }
    }
}
