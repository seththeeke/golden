using System;
using System.Collections;
using Golden.Presentation.Audio;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Audio
{
    /// <summary>docs/specs/12-audio-feedback.md section 8: the cue bank and the placeholder clips.</summary>
    public sealed class AudioBankTests
    {
        private PlayerTestSupport _player = new PlayerTestSupport();

        [TearDown]
        public void TearDown() => PlayerTestSupport.RestoreTime();

        private IEnumerator LoadBank(Action<AudioCueBank> found)
        {
            _player = new PlayerTestSupport();
            yield return _player.Load();
            var cuePlayer = UnityEngine.Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(cuePlayer, "the playground has no AudioCuePlayer");
            Assert.IsNotNull(cuePlayer.Bank, "the AudioCuePlayer has no bank");
            found(cuePlayer.Bank!);
        }

        [UnityTest]
        public IEnumerator CueBankIsValid()
        {
            AudioCueBank bank = null!;
            yield return LoadBank(b => bank = b);
            CollectionAssert.IsEmpty(bank.Validate());
            Assert.AreEqual(12, bank.VoiceCount);
        }

        [UnityTest]
        public IEnumerator CueBankHoldsTheConfigurationTable()
        {
            AudioCueBank bank = null!;
            yield return LoadBank(b => bank = b);
            AssertEntry(bank, AudioCueId.FOOTSTEP, 0.4f, 0.9f, 1.1f, 0.1f);
            AssertEntry(bank, AudioCueId.JUMP, 0.5f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.TOOL_SWING, 0.4f, 0.9f, 1.1f, 0f);
            AssertEntry(bank, AudioCueId.LAND, 0.5f, 0.95f, 1.05f, 0.1f);
            AssertEntry(bank, AudioCueId.COLLECT_USE, 0.6f, 0.95f, 1.05f, 0f);
            AssertEntry(bank, AudioCueId.COLLECT_LOOP, 0.5f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.COLLECT_DENIED, 0.5f, 1f, 1f, 0.5f);
            AssertEntry(bank, AudioCueId.CONTAINER_WARNING, 0.7f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.DEPOSIT, 0.8f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.PURCHASE, 0.7f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.PURCHASE_DENIED, 0.6f, 1f, 1f, 0.3f);
            AssertEntry(bank, AudioCueId.UI_OPEN, 0.5f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.UI_CLOSE, 0.5f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.DOOR_OPEN, 0.6f, 0.95f, 1.05f, 0f);
            AssertEntry(bank, AudioCueId.SIGN_DROP, 0.6f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.BOSS_BARK, 0.8f, 0.95f, 1.05f, 0f);
            AssertEntry(bank, AudioCueId.BOSS_ROAR, 0.9f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.BOSS_WHIMPER, 0.6f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.HAIRBALL_LAUNCH, 0.5f, 0.9f, 1.1f, 0.05f);
            AssertEntry(bank, AudioCueId.HAIRBALL_LAND, 0.5f, 0.9f, 1.1f, 0.05f);
            AssertEntry(bank, AudioCueId.SPLAT, 0.8f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.BOSS_PHASE_WON, 0.7f, 1f, 1f, 0f);
            AssertEntry(bank, AudioCueId.VICTORY_RISE, 0.8f, 1f, 1f, 0f);
        }

        private static void AssertEntry(AudioCueBank bank, AudioCueId cue, float volume, float pitchMin, float pitchMax, float minInterval)
        {
            var entry = bank.Entry(cue);
            Assert.AreEqual(volume, entry.Volume, 1e-4f, $"{cue} volume");
            Assert.AreEqual(pitchMin, entry.PitchMin, 1e-4f, $"{cue} pitchMin");
            Assert.AreEqual(pitchMax, entry.PitchMax, 1e-4f, $"{cue} pitchMax");
            Assert.AreEqual(minInterval, entry.MinIntervalSeconds, 1e-4f, $"{cue} minimum interval");
            Assert.IsEmpty(entry.Clips, $"{cue} clips");
        }

        [TestCase(AudioCueId.FOOTSTEP, 0.08f, 0.6f)]
        [TestCase(AudioCueId.JUMP, 0.12f, 0.5f)]
        [TestCase(AudioCueId.LAND, 0.15f, 0.8f)]
        [TestCase(AudioCueId.TOOL_SWING, 0.1f, 0.25f)]
        [TestCase(AudioCueId.COLLECT_USE, 0.06f, 0.5f)]
        [TestCase(AudioCueId.COLLECT_LOOP, 1.0f, 0.35f)]
        [TestCase(AudioCueId.COLLECT_DENIED, 0.15f, 0.3f)]
        [TestCase(AudioCueId.CONTAINER_WARNING, 0.2f, 0.6f)]
        [TestCase(AudioCueId.DEPOSIT, 0.4f, 0.8f)]
        [TestCase(AudioCueId.PURCHASE, 0.3f, 0.6f)]
        [TestCase(AudioCueId.PURCHASE_DENIED, 0.25f, 0.3f)]
        [TestCase(AudioCueId.UI_OPEN, 0.05f, 0.4f)]
        [TestCase(AudioCueId.UI_CLOSE, 0.05f, 0.4f)]
        [TestCase(AudioCueId.DOOR_OPEN, 0.4f, 0.4f)]
        [TestCase(AudioCueId.SIGN_DROP, 0.3f, 0.6f)]
        [TestCase(AudioCueId.BOSS_BARK, 0.22f, 0.8f)]
        [TestCase(AudioCueId.BOSS_ROAR, 1.2f, 0.9f)]
        [TestCase(AudioCueId.BOSS_WHIMPER, 0.6f, 0.5f)]
        [TestCase(AudioCueId.HAIRBALL_LAUNCH, 0.25f, 0.4f)]
        [TestCase(AudioCueId.HAIRBALL_LAND, 0.2f, 0.6f)]
        [TestCase(AudioCueId.SPLAT, 0.35f, 0.8f)]
        [TestCase(AudioCueId.BOSS_PHASE_WON, 0.48f, 0.6f)]
        [TestCase(AudioCueId.VICTORY_RISE, 2.0f, 0.5f)]
        public void PlaceholderHasItsLengthAndPeak(AudioCueId cue, float seconds, float peak)
        {
            var clip = PlaceholderClipFactory.Create(cue);
            try
            {
                Assert.AreEqual(1, clip.channels);
                Assert.AreEqual(44100, clip.frequency);
                Assert.AreEqual(seconds, clip.length, 1e-3f);
                var samples = new float[clip.samples];
                Assert.IsTrue(clip.GetData(samples, 0));
                var max = 0f;
                foreach (var sample in samples)
                {
                    max = Mathf.Max(max, Mathf.Abs(sample));
                }

                Assert.AreEqual(peak, max, 0.01f);
                if (cue != AudioCueId.COLLECT_LOOP)
                {
                    Assert.AreEqual(0f, samples[0], 1e-6f, "the clip does not fade in");
                    Assert.AreEqual(0f, samples[samples.Length - 1], 0.01f, "the clip does not fade out");
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(clip);
            }
        }

        [Test]
        public void PlaceholdersAreTheSameEveryRun()
        {
            CollectionAssert.AreEqual(PlaceholderClipFactory.Samples(AudioCueId.LAND), PlaceholderClipFactory.Samples(AudioCueId.LAND));
        }

        [Test]
        public void TheLoopPlaceholderLoopsWithoutAJump()
        {
            var samples = PlaceholderClipFactory.Samples(AudioCueId.COLLECT_LOOP);
            var seam = Mathf.Abs(samples[0] - samples[samples.Length - 1]);
            var largestStep = 0f;
            for (var i = 1; i < samples.Length; i++)
            {
                largestStep = Mathf.Max(largestStep, Mathf.Abs(samples[i] - samples[i - 1]));
            }

            Assert.LessOrEqual(seam, largestStep);
        }

        [Test]
        public void ValidateReportsEachProblem()
        {
            var bank = ScriptableObject.CreateInstance<AudioCueBank>();
            try
            {
                var entries = new[]
                {
                    new AudioCueEntry(AudioCueId.FOOTSTEP, Array.Empty<AudioClip>(), 1.5f, 1f, 1f, 0f),
                    new AudioCueEntry(AudioCueId.FOOTSTEP, Array.Empty<AudioClip>(), 1f, 1.2f, 1f, 0f),
                };
                bank.Configure(entries, Array.Empty<ToolCueOverride>(), 4);
                var problems = bank.Validate();
                Assert.AreEqual(Enum.GetValues(typeof(AudioCueId)).Length - 1 + 1 + 1 + 1, problems.Count, string.Join("\n", problems));
                CollectionAssert.Contains(problems, "FOOTSTEP: 2 entries");
                CollectionAssert.Contains(problems, "JUMP: no entry");
                Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => bank.Entry(AudioCueId.JUMP));
                Assert.AreEqual(4, bank.VoiceCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bank);
            }
        }
    }
}
