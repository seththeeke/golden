using System;

namespace Golden.Core.Testing
{
    /// <summary>An implementation broke a case of a service contract.</summary>
    public sealed class ContractViolationException : Exception
    {
        /// <summary>Creates the exception with <paramref name="message"/>, naming the case and what differed.</summary>
        public ContractViolationException(string message)
            : base(message)
        {
        }
    }
}
