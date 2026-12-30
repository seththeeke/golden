using UnityEngine;

namespace Golden.Config
{
    /// <summary>The HUD's message and container-bar values (docs/specs/10-hud-and-devtools.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/HUD Config")]
    public sealed class HudConfig : ScriptableObject
    {
        [SerializeField] private float messageSeconds;
        [SerializeField] private int maxMessages;
        [SerializeField] private float containerAmberAt;
        [SerializeField] private float containerRedAt;

        /// <summary>Seconds a message stays after its last add.</summary>
        public float MessageSeconds => messageSeconds;

        /// <summary>The most messages shown at once.</summary>
        public int MaxMessages => maxMessages;

        /// <summary>Fill fraction from which the container bar is amber.</summary>
        public float ContainerAmberAt => containerAmberAt;

        /// <summary>Fill fraction from which the container bar is red.</summary>
        public float ContainerRedAt => containerRedAt;

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(float messageSeconds, int maxMessages, float containerAmberAt, float containerRedAt)
        {
            this.messageSeconds = messageSeconds;
            this.maxMessages = maxMessages;
            this.containerAmberAt = containerAmberAt;
            this.containerRedAt = containerRedAt;
        }
    }
}
