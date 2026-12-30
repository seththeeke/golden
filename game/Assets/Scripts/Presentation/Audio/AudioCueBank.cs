using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>Every cue's entry, the tool overrides and the voice count (docs/specs/12-audio-feedback.md rule 3.2).</summary>
    [CreateAssetMenu(menuName = "Golden/Audio Cue Bank")]
    public sealed class AudioCueBank : ScriptableObject
    {
        [SerializeField] private AudioCueEntry[] cues = Array.Empty<AudioCueEntry>();
        [SerializeField] private ToolCueOverride[] toolOverrides = Array.Empty<ToolCueOverride>();
        [SerializeField] private int voiceCount = 12;

        /// <summary>How many <c>AudioSource</c> components the player owns.</summary>
        public int VoiceCount => voiceCount;

        /// <summary>The entry for <paramref name="cue"/>; throws <see cref="KeyNotFoundException"/> when the bank has none.</summary>
        public AudioCueEntry Entry(AudioCueId cue)
        {
            for (var i = 0; i < cues.Length; i++)
            {
                var entry = cues[i];
                if (entry != null && entry.Cue == cue)
                {
                    return entry;
                }
            }

            throw new KeyNotFoundException($"the audio cue bank has no entry for {cue}");
        }

        /// <summary>One line per cue without an entry, duplicate entry, pitch range inverted, or volume outside 0 to 1; empty when valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();
            foreach (var cue in (AudioCueId[])Enum.GetValues(typeof(AudioCueId)))
            {
                var count = 0;
                for (var i = 0; i < cues.Length; i++)
                {
                    if (cues[i] != null && cues[i].Cue == cue)
                    {
                        count++;
                    }
                }

                if (count == 0)
                {
                    problems.Add($"{cue}: no entry");
                }
                else if (count > 1)
                {
                    problems.Add($"{cue}: {count} entries");
                }
            }

            for (var i = 0; i < cues.Length; i++)
            {
                var entry = cues[i];
                if (entry == null)
                {
                    continue;
                }

                if (entry.PitchMin > entry.PitchMax)
                {
                    problems.Add($"cues[{i}] {entry.Cue}: pitchMin {entry.PitchMin} is above pitchMax {entry.PitchMax}");
                }

                if (!(entry.Volume >= 0f && entry.Volume <= 1f))
                {
                    problems.Add($"cues[{i}] {entry.Cue}: volume {entry.Volume} is outside 0 to 1");
                }
            }

            return problems;
        }

        /// <summary>The override clips for <paramref name="cue"/> and <paramref name="tool"/>, or null when no override with clips applies.</summary>
        internal AudioClip[]? OverrideClips(AudioCueId cue, EquipmentId tool)
        {
            if (cue != AudioCueId.COLLECT_USE && cue != AudioCueId.COLLECT_LOOP)
            {
                return null;
            }

            for (var i = 0; i < toolOverrides.Length; i++)
            {
                var entry = toolOverrides[i];
                if (entry == null || !string.Equals(entry.EquipmentId, tool.Value, StringComparison.Ordinal))
                {
                    continue;
                }

                var clips = cue == AudioCueId.COLLECT_USE ? entry.UseClips : entry.LoopClips;
                if (clips.Length > 0)
                {
                    return clips;
                }
            }

            return null;
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(AudioCueEntry[] cues, ToolCueOverride[] toolOverrides, int voiceCount)
        {
            this.cues = cues;
            this.toolOverrides = toolOverrides;
            this.voiceCount = voiceCount;
        }
    }
}
