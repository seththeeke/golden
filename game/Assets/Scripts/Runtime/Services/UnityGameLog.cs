using Golden.Core.Services;
using UnityEngine;

namespace Golden.Runtime.Services
{
    /// <summary><see cref="IGameLog"/> on the Unity Console, as <c>[category] message</c>.</summary>
    public sealed class UnityGameLog : IGameLog
    {
        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(UnityGameLog));

        /// <inheritdoc/>
        public void Info(string category, string message) => Debug.Log($"[{category}] {message}");

        /// <inheritdoc/>
        public void Warn(string category, string message) => Debug.LogWarning($"[{category}] {message}");

        /// <inheritdoc/>
        public void Error(string category, string message) => Debug.LogError($"[{category}] {message}");
    }
}
