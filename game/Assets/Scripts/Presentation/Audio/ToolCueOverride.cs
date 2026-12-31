using System;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>Clips that replace <c>COLLECT_USE</c> and <c>COLLECT_LOOP</c> for one tool (docs/specs/12-audio-feedback.md rule 3.1.2).</summary>
    [Serializable]
    public sealed class ToolCueOverride
    {
        [SerializeField] private string equipmentId = "";
        [SerializeField] private AudioClip[] useClips = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] loopClips = Array.Empty<AudioClip>();

        /// <summary>An empty override; for serialization.</summary>
        public ToolCueOverride()
        {
        }

        /// <summary>An override with every field set.</summary>
        public ToolCueOverride(string equipmentId, AudioClip[] useClips, AudioClip[] loopClips)
        {
            this.equipmentId = equipmentId;
            this.useClips = useClips;
            this.loopClips = loopClips;
        }

        /// <summary>The tool's equipment id string.</summary>
        public string EquipmentId => equipmentId;

        /// <summary>Clips for <c>COLLECT_USE</c>; empty keeps the cue's own.</summary>
        public AudioClip[] UseClips => useClips ?? Array.Empty<AudioClip>();

        /// <summary>Clips for <c>COLLECT_LOOP</c>; empty keeps the cue's own.</summary>
        public AudioClip[] LoopClips => loopClips ?? Array.Empty<AudioClip>();
    }
}
