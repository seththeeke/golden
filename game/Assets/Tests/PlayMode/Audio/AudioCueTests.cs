using System;
using System.Collections;
using System.Linq;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Presentation.Audio;
using Golden.Runtime.Pantry;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Audio
{
    /// <summary>docs/specs/12-audio-feedback.md section 8: each action plays its cue.</summary>
    public sealed class AudioCueTests : InputTestFixture
    {
        private static Vector3 Stand => new Vector3(2f, 0f, -4.5f);

        private static Vector3 PileTop => new Vector3(2f, 0.3f, -3f);

        private static Vector3 SouthWall => new Vector3(2f, 1.6f, -10f);

        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private AudioCuePlayer _audio = null!;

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

        private IEnumerator Load(Vector3 lookAt)
        {
            yield return _player.Load();
            yield return _player.Settle(Stand);
            _player.Look.LookAt(lookAt);
            _audio = UnityEngine.Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(_audio, "the playground has no AudioCuePlayer");
            yield return null;
            yield return null;
            _audio.ClearHistory();
        }

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        private int Count(AudioCueId cue) => _audio.History.Count(played => played == cue);

        [UnityTest]
        public IEnumerator ATweezersClickOnNothingPlaysOnlyTheSwing()
        {
            yield return Load(SouthWall);
            yield return Click();
            CollectionAssert.AreEqual(new[] { AudioCueId.TOOL_SWING }, _audio.History);
        }

        [UnityTest]
        public IEnumerator ATweezersClickOnAPilePlaysTheSwingAndTheUse()
        {
            yield return Load(PileTop);
            yield return Click();
            CollectionAssert.AreEquivalent(new[] { AudioCueId.TOOL_SWING, AudioCueId.COLLECT_USE }, _audio.History);
            Assert.AreEqual(AudioCueId.COLLECT_USE, _audio.LastPlayed);
        }

        [UnityTest]
        public IEnumerator ALintRollerRollPlaysTheSwing()
        {
            yield return Load(PileTop);
            _player.Session.Loadout.Grant(new EquipmentId("lint-roller"));
            yield return null;
            _audio.ClearHistory();
            yield return Click();
            CollectionAssert.Contains(_audio.History, AudioCueId.TOOL_SWING);
        }

        [UnityTest]
        public IEnumerator AFullContainerClickIsDeniedAndASecondWithinHalfASecondIsSkipped()
        {
            yield return Load(PileTop);
            _player.Session.Container.DevFill();
            yield return null;
            _audio.ClearHistory();
            var denied = 0;
            using (_player.Session.Events.Subscribe<CollectionDenied>(_ => denied++))
            {
                yield return Click();
                yield return PlayerTestSupport.Hold(0.3f, _ => { });
                yield return Click();
            }

            Assert.AreEqual(2, denied, "the second click was not denied");
            Assert.AreEqual(1, Count(AudioCueId.COLLECT_DENIED));
        }

        [UnityTest]
        public IEnumerator DevFillPlaysThreeContainerWarnings()
        {
            yield return Load(SouthWall);
            _player.Session.Container.DevFill();
            yield return null;
            Assert.AreEqual(3, Count(AudioCueId.CONTAINER_WARNING));
        }

        [UnityTest]
        public IEnumerator ADepositPlaysTheDepositCue()
        {
            yield return Load(SouthWall);
            _player.Session.Container.Add(40);
            _audio.ClearHistory();
            _player.Session.Economy.Deposit();
            yield return null;
            CollectionAssert.AreEqual(new[] { AudioCueId.DEPOSIT }, _audio.History);
        }

        [UnityTest]
        public IEnumerator APurchaseAndARefusedPurchasePlayTheirCues()
        {
            yield return Load(SouthWall);
            _player.Session.Economy.DevSetCoins(1m);
            _player.Session.Market.Purchase(new CatalogItemId("comfy-slippers"));
            Assert.AreEqual(AudioCueId.PURCHASE, _audio.LastPlayed);
            _player.Session.Market.Purchase(new CatalogItemId("long-reach"));
            Assert.AreEqual(AudioCueId.PURCHASE_DENIED, _audio.LastPlayed);
            CollectionAssert.AreEqual(new[] { AudioCueId.PURCHASE, AudioCueId.PURCHASE_DENIED }, _audio.History);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpeningAndClosingThePantryPlayTheUiCues()
        {
            yield return Load(SouthWall);
            var pantry = UnityEngine.Object.FindAnyObjectByType<PantryPanel>();
            Assert.IsNotNull(pantry, "the playground has no PantryPanel");
            pantry.Open();
            yield return null;
            Assert.AreEqual(AudioCueId.UI_OPEN, _audio.LastPlayed);
            pantry.Close();
            yield return null;
            CollectionAssert.AreEqual(new[] { AudioCueId.UI_OPEN, AudioCueId.UI_CLOSE }, _audio.History);
        }

        [UnityTest]
        public IEnumerator ThirteenSimultaneousOneShotsNeverExceedTwelveVoices()
        {
            yield return Load(SouthWall);
            for (var i = 0; i < 13; i++)
            {
                Assert.IsTrue(_audio.Play(AudioCueId.TOOL_SWING), $"one-shot {i} was skipped");
                Assert.LessOrEqual(_audio.BusyVoices, 12, $"after one-shot {i}");
            }

            Assert.AreEqual(12, _audio.BusyVoices);
        }

        [UnityTest]
        public IEnumerator PausingTheSessionPausesTheListener()
        {
            yield return Load(SouthWall);
            _player.Session.Paused = true;
            yield return null;
            Assert.IsTrue(AudioListener.pause);
            _player.Session.Paused = false;
            yield return null;
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator AToolOverrideReplacesTheUseAndLoopClips()
        {
            yield return Load(SouthWall);
            var useClip = AudioClip.Create("TestUse", 441, 1, 44100, false);
            var loopClip = AudioClip.Create("TestLoop", 441, 1, 44100, false);
            var bank = ScriptableObject.CreateInstance<AudioCueBank>();
            var host = new GameObject("TestAudio");
            try
            {
                var entries = ((AudioCueId[])Enum.GetValues(typeof(AudioCueId)))
                    .Select(cue => new AudioCueEntry(cue, Array.Empty<AudioClip>(), 1f, 1f, 1f, 0f))
                    .ToArray();
                var overrides = new[] { new ToolCueOverride("tweezers", new[] { useClip }, new[] { loopClip }) };
                bank.Configure(entries, overrides, 2);
                var player = host.AddComponent<AudioCuePlayer>();
                player.Configure(bank);
                var router = host.AddComponent<AudioCueRouter>();
                router.Configure(player, bank);
                player.Bind(_player.Session);
                router.Bind(_player.Session);
                var tweezers = new EquipmentId("tweezers");

                _player.Session.Events.Publish(new ToolUsed(tweezers, 2));
                Assert.AreSame(useClip, player.LastClip);
                _player.Session.Events.Publish(new ToolUsed(new EquipmentId("lint-roller"), 2));
                Assert.AreNotSame(useClip, player.LastClip, "an override for tweezers applied to the lint roller");

                _player.Session.Events.Publish(new CollectingChanged(tweezers, true));
                Assert.AreSame(loopClip, player.LastClip);
                _player.Session.Events.Publish(new CollectingChanged(tweezers, true));
                Assert.AreEqual(1, player.History.Count(cue => cue == AudioCueId.COLLECT_LOOP), "a second start looped twice");
                _player.Session.Events.Publish(new CollectingChanged(tweezers, false));
                yield return PlayerTestSupport.Hold(0.1f, _ => { });
                Assert.AreEqual(0, player.BusyVoices, "the loop kept its voice after it stopped");
            }
            finally
            {
                UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(bank);
                UnityEngine.Object.Destroy(useClip);
                UnityEngine.Object.Destroy(loopClip);
            }
        }
    }
}
