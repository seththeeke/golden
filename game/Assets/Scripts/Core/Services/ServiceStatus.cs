namespace Golden.Core.Services
{
    /// <summary>Whether a service works, and which implementation answers.</summary>
    /// <param name="IsAvailable">True when the service works.</param>
    /// <param name="Detail">The implementation name, or why it is unavailable.</param>
    public sealed record ServiceStatus(bool IsAvailable, string Detail)
    {
        /// <summary>A working service.</summary>
        public static ServiceStatus Available(string detail) => new ServiceStatus(true, detail);

        /// <summary>A service that does not work.</summary>
        public static ServiceStatus Unavailable(string detail) => new ServiceStatus(false, detail);
    }
}
