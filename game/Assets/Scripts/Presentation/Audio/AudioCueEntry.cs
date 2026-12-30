using System;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>How one cue plays: its clips, volume, pitch range and minimum interval (docs/specs/12-audio-feedback.md rule 3.2.1).</summary>
    [Serializable]
    public sealed class AudioCueEntry
    {
        [SerializeField] private AudioCueId cue;
        [SerializeField] private AudioClip[] clips = Array.Empty<AudioClip>();
        [SerializeField] private float volume = 1f;
        [SerializeField] private float pitchMin = 1f;
        [SerializeField] private float pitchMax = 1f;
        [SerializeField] private float minIntervalSeconds;

        /// <summary>An entry with default values; for serialization.</summary>
        public AudioCueEntry()
        {
        }

        /// <summary>An entry with every field set.</summary>
        public AudioCueEntry(AudioCueId cue, AudioClip[] clips, float volume, float pitchMin, float pitchMax, float minIntervalSeconds)
        {
            this.cue = cue;
            this.clips = clips;
            this.volume = volume;
            this.pitchMin = pitchMin;
            this.pitchMax = pitchMax;
            this.minIntervalSeconds = minIntervalSeconds;
        }

        /// <summary>The cue this entry plays.</summary>
        public AudioCueId Cue => cue;

        /// <summary>The clips to choose from; empty means the cue's placeholder.</summary>
        public AudioClip[] Clips => clips ?? Array.Empty<AudioClip>();

        /// <summary>The source volume, 0 to 1.</summary>
        public float Volume => volume;

        /// <summary>The lowest random pitch.</summary>
        public float PitchMin => pitchMin;

        /// <summary>The highest random pitch.</summary>
        public float PitchMax => pitchMax;

        /// <summary>A play within this many seconds of the cue's last play is skipped.</summary>
        public float MinIntervalSeconds => minIntervalSeconds;
    }
}
