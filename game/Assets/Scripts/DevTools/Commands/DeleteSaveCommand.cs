using Golden.DevTools.Panel;
using UnityEngine.SceneManagement;

namespace Golden.DevTools.Commands
{
    /// <summary>Save / Delete save and restart: <c>Saves.StartOver()</c>, which deletes the save and stops later writes, then reloads the active scene into a new game (docs/specs/09-persistence.md section 4.4 and rule 3.6.6).</summary>
    public sealed class DeleteSaveCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Save";

        /// <inheritdoc/>
        public string Name => "Delete save and restart";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            context.Session.Saves.StartOver();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
