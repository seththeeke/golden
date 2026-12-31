using System;

namespace Golden.Core.Services
{
    /// <summary>A save storage operation failed.</summary>
    public sealed class SaveStorageException : Exception
    {
        /// <summary>Creates the exception with <paramref name="message"/> and the failure that caused it, if any.</summary>
        public SaveStorageException(string message, Exception? inner = null)
            : base(message, inner)
        {
        }
    }
}
