namespace Golden.Core.Services
{
    /// <summary>The game's log. Golden.Core never writes to a console directly.</summary>
    public interface IGameLog
    {
        /// <summary>Logs information.</summary>
        void Info(string category, string message);

        /// <summary>Logs a warning.</summary>
        void Warn(string category, string message);

        /// <summary>Logs an error.</summary>
        void Error(string category, string message);

        /// <summary>The service's status.</summary>
        ServiceStatus Status { get; }
    }
}
