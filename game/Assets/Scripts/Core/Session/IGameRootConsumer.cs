namespace Golden.Core.Session
{
    /// <summary>A component the composition root hands the session to after it starts.</summary>
    public interface IGameRootConsumer
    {
        /// <summary>Receives the running session.</summary>
        void Bind(GameSession session);
    }
}
