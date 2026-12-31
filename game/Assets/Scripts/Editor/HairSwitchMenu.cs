using Golden.Runtime.Hair;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The checked menu item Golden/Hair In Play Mode, copied into <see cref="HairSwitch.Enabled"/> on every entry to Play Mode (docs/specs/04-hair-world.md rule 3.9.2).</summary>
    [InitializeOnLoad]
    public static class HairSwitchMenu
    {
        /// <summary>The menu item's path.</summary>
        public const string MenuPath = "Golden/Hair In Play Mode";

        /// <summary>The <c>EditorPrefs</c> key that stores the toggle.</summary>
        public const string PrefKey = "Golden.HairInPlayMode";

        /// <summary>The prefix of the temporary scene the Test Runner opens before it enters Play Mode.</summary>
        private const string TestScenePrefix = "InitTestScene";

        static HairSwitchMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>True when hair is placed in Play Mode; on unless the owner turned it off.</summary>
        public static bool HairInPlayMode
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        /// <summary>Menu Golden/Hair In Play Mode: flips the toggle.</summary>
        [MenuItem(MenuPath)]
        public static void Toggle() => HairInPlayMode = !HairInPlayMode;

        /// <summary>Shows the toggle's check mark.</summary>
        [MenuItem(MenuPath, true)]
        public static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, HairInPlayMode);
            return true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            // PlayMode tests set the switch themselves; a run from the Test Runner keeps hair on, whatever the toggle says.
            var testRun = EditorSceneManager.GetActiveScene().name.StartsWith(TestScenePrefix, System.StringComparison.Ordinal);
            HairSwitch.Enabled = testRun || HairInPlayMode;
        }
    }
}
