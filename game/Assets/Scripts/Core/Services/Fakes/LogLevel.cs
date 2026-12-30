namespace Golden.Core.Services.Fakes
{
    /// <summary>The level of a recorded log entry.</summary>
    public enum LogLevel
    {
        /// <summary>From <see cref="IGameLog.Info"/>.</summary>
        INFO,

        /// <summary>From <see cref="IGameLog.Warn"/>.</summary>
        WARN,

        /// <summary>From <see cref="IGameLog.Error"/>.</summary>
        ERROR,
    }
}
