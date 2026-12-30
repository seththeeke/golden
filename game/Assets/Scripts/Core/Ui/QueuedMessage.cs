namespace Golden.Core.Ui
{
    /// <summary>One message in a <see cref="MessageQueue"/>: its text and when it expires.</summary>
    public readonly struct QueuedMessage
    {
        /// <summary>Creates the message.</summary>
        public QueuedMessage(string text, double expiresAtSeconds)
        {
            Text = text;
            ExpiresAtSeconds = expiresAtSeconds;
        }

        /// <summary>The text shown.</summary>
        public string Text { get; }

        /// <summary>The time, on the caller's clock, at which the message is removed.</summary>
        public double ExpiresAtSeconds { get; }
    }
}
