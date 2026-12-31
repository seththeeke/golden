using Golden.Core.Persistence;
using Golden.DevTools.Panel;
using UnityEngine.SceneManagement;

namespace Golden.DevTools.Commands
{
    /// <summary>Save / Reload: saves, then reloads the active scene, which loads that save (docs/specs/09-persistence.md section 4.4).</summary>
    public sealed class ReloadCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Save";

        /// <inheritdoc/>
        public string Name => "Reload";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            context.Session.Saves.SaveNow(SaveTrigger.MANUAL);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
