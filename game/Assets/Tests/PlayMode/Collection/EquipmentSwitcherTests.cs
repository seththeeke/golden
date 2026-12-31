using System.Collections;
using Golden.Core.Ids;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Collection
{
    /// <summary>docs/specs/05-collection-and-equipment.md section 8: switching tools.</summary>
    public sealed class EquipmentSwitcherTests : InputTestFixture
    {
        private readonly EquipmentId _tweezers = new EquipmentId("tweezers");
        private readonly EquipmentId _roller = new EquipmentId("lint-roller");
        private Keyboard _keyboard = null!;
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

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

        private IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private IEnumerator Load()
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(_roller);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NumberKeysEquipByTier()
        {
            yield return Load();
            Assert.AreEqual(_roller, _player.Session.Loadout.Equipped.Id);
            yield return Tap(_keyboard.digit1Key);
            Assert.AreEqual(_tweezers, _player.Session.Loadout.Equipped.Id);
            yield return Tap(_keyboard.digit2Key);
            Assert.AreEqual(_roller, _player.Session.Loadout.Equipped.Id);
            yield return Tap(_keyboard.digit3Key);
            Assert.AreEqual(_roller, _player.Session.Loadout.Equipped.Id);
        }

        [UnityTest]
        public IEnumerator TheWheelCyclesInTierOrder()
        {
            yield return Load();
            Set(_mouse.scroll, new UnityEngine.Vector2(0f, -120f));
            yield return null;
            Set(_mouse.scroll, UnityEngine.Vector2.zero);
            yield return null;
            Assert.AreEqual(_tweezers, _player.Session.Loadout.Equipped.Id);
            Set(_mouse.scroll, new UnityEngine.Vector2(0f, 120f));
            yield return null;
            Set(_mouse.scroll, UnityEngine.Vector2.zero);
            yield return null;
            Assert.AreEqual(_roller, _player.Session.Loadout.Equipped.Id);
        }

        [UnityTest]
        public IEnumerator KeysDoNothingWhileAUiOwnerHoldsInput()
        {
            yield return Load();
            var owner = new object();
            _player.Reader.OpenUi(owner);
            yield return Tap(_keyboard.digit1Key);
            Assert.AreEqual(_roller, _player.Session.Loadout.Equipped.Id);
            _player.Reader.CloseUi(owner);
        }
    }
}
