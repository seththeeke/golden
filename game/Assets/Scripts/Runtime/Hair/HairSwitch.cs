using System;
using UnityEngine;

namespace Golden.Runtime.Hair
{
    /// <summary>Turns every hair zone on or off for a session (docs/specs/04-hair-world.md rule 3.9).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HairSwitch
    {
        /// <summary>The command-line argument that turns hair off in a player build.</summary>
        public const string NoHairArgument = "-no-hair";

        /// <summary>True when the next level load places its hair zones; true unless something turns it off.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>Turns the switch off when <paramref name="arguments"/> holds <see cref="NoHairArgument"/>; leaves it unchanged otherwise.</summary>
        public static void ApplyArguments(string[] arguments)
        {
            if (Array.IndexOf(arguments, NoHairArgument) >= 0)
            {
                Enabled = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyPlayerArguments()
        {
            if (!Application.isEditor)
            {
                ApplyArguments(Environment.GetCommandLineArgs());
            }
        }
    }
}
