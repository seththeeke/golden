using Golden.Runtime.Pantry;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The checked menu item Golden/Dev Market, copied into <see cref="DevMarket.Enabled"/> on every entry to Play Mode (docs/specs/08-pantry-and-upgrades.md rule 3.4.1).</summary>
    [InitializeOnLoad]
    public static class DevMarketMenu
    {
        /// <summary>The menu item's path.</summary>
        public const string MenuPath = "Golden/Dev Market";

        /// <summary>The <c>EditorPrefs</c> key that stores the toggle.</summary>
        public const string PrefKey = "Golden.DevMarket";

        /// <summary>The prefix of the temporary scene the Test Runner opens before it enters Play Mode.</summary>
        private const string TestScenePrefix = "InitTestScene";

        static DevMarketMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>True when Play Mode opens the development market; off unless the owner turned it on.</summary>
        public static bool DevMarketInPlayMode
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        /// <summary>Menu Golden/Dev Market: flips the toggle.</summary>
        [MenuItem(MenuPath)]
        public static void Toggle() => DevMarketInPlayMode = !DevMarketInPlayMode;

        /// <summary>Shows the toggle's check mark.</summary>
        [MenuItem(MenuPath, true)]
        public static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, DevMarketInPlayMode);
            return true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            // PlayMode tests set the flag themselves; a run from the Test Runner keeps the market normal, whatever the toggle says.
            var testRun = EditorSceneManager.GetActiveScene().name.StartsWith(TestScenePrefix, System.StringComparison.Ordinal);
            DevMarket.Enabled = !testRun && DevMarketInPlayMode;
        }
    }
}
