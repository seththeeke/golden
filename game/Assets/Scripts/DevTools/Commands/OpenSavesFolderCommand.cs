using System;
using System.IO;
using Golden.DevTools.Panel;
using Golden.Runtime.Root;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>Save / Open saves folder: reveals <see cref="GameRoot.SavesFolder"/> in Finder in the Editor and opens it in a player (docs/specs/09-persistence.md section 4.4).</summary>
    public sealed class OpenSavesFolderCommand : IDevCommand
    {
        /// <summary>What opens the folder; tests replace it so no window opens.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static Action<string> Open = OpenFolder;

        /// <inheritdoc/>
        public string Group => "Save";

        /// <inheritdoc/>
        public string Name => "Open saves folder";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            Directory.CreateDirectory(GameRoot.SavesFolder);
            Open(GameRoot.SavesFolder);
        }

        private static void OpenFolder(string folder)
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.RevealInFinder(folder);
#else
            Application.OpenURL(new Uri(folder).AbsoluteUri);
#endif
        }
    }
}
