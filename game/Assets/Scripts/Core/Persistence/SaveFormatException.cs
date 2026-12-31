using System;

namespace Golden.Core.Persistence
{
    /// <summary>Save text that is not a readable save document: not JSON, an unsupported schema version, or a missing or mistyped property.</summary>
    public sealed class SaveFormatException : Exception
    {
        /// <summary>Creates the exception with <paramref name="message"/>.</summary>
        public SaveFormatException(string message)
            : base(message)
        {
        }
    }
}
