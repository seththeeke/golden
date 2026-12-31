using System;
using UnityEngine;

namespace Golden.Runtime.Pantry
{
    /// <summary>Turns the development market on or off for a session (docs/specs/08-pantry-and-upgrades.md rule 3.4): with it on, the pantry lists Mjolnir free and prices every other offer at the development price. A release player ignores it.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DevMarket
    {
        /// <summary>The command-line argument that turns the development market on in a development build.</summary>
        public const string DevMarketArgument = "-dev-market";

        /// <summary>True in the Editor and in a development build; false in a release player, where <see cref="Enabled"/> stays false.</summary>
        public static bool Allowed => Debug.isDebugBuild;

        /// <summary>True when the next level load opens the development market: asked for, and <see cref="Allowed"/>. Off unless something turns it on.</summary>
        public static bool Enabled
        {
            get => Requested && Allowed;
            set => Requested = value;
        }

        private static bool Requested { get; set; }

        /// <summary>Asks for the development market when <paramref name="arguments"/> holds <see cref="DevMarketArgument"/>; leaves it unchanged otherwise.</summary>
        public static void ApplyArguments(string[] arguments)
        {
            if (Array.IndexOf(arguments, DevMarketArgument) >= 0)
            {
                Requested = true;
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
