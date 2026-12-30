using System;
using System.Collections.Generic;

namespace Golden.Core.Ui
{
    /// <summary>The HUD's short-lived messages (docs/specs/10-hud-and-devtools.md rule 3.1.5): at most a fixed number, oldest first, each expiring a fixed time after its last add.</summary>
    public sealed class MessageQueue
    {
        private readonly List<QueuedMessage> _messages;
        private readonly int _maxMessages;
        private readonly double _messageSeconds;

        /// <summary>Creates an empty queue; throws when <paramref name="maxMessages"/> is below 1 or <paramref name="messageSeconds"/> is not above 0.</summary>
        public MessageQueue(int maxMessages, double messageSeconds)
        {
            if (maxMessages < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxMessages), maxMessages, "must be at least 1");
            }

            if (!(messageSeconds > 0) || double.IsInfinity(messageSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(messageSeconds), messageSeconds, "must be finite and above 0");
            }

            _maxMessages = maxMessages;
            _messageSeconds = messageSeconds;
            _messages = new List<QueuedMessage>(maxMessages);
        }

        /// <summary>The live messages, oldest first.</summary>
        public IReadOnlyList<QueuedMessage> Messages => _messages;

        /// <summary>Refreshes the expiry of a message with equal text, or appends <paramref name="text"/>, dropping the oldest when full.</summary>
        public void Add(string text, double nowSeconds)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var expires = nowSeconds + _messageSeconds;
            for (var i = 0; i < _messages.Count; i++)
            {
                if (string.Equals(_messages[i].Text, text, StringComparison.Ordinal))
                {
                    _messages[i] = new QueuedMessage(_messages[i].Text, expires);
                    return;
                }
            }

            if (_messages.Count == _maxMessages)
            {
                _messages.RemoveAt(0);
            }

            _messages.Add(new QueuedMessage(text, expires));
        }

        /// <summary>Removes every message whose expiry is at or before <paramref name="nowSeconds"/>.</summary>
        public void Prune(double nowSeconds)
        {
            for (var i = _messages.Count - 1; i >= 0; i--)
            {
                if (_messages[i].ExpiresAtSeconds <= nowSeconds)
                {
                    _messages.RemoveAt(i);
                }
            }
        }
    }
}
