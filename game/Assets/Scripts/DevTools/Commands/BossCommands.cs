using System;
using Golden.Runtime.Boss;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>What the <c>Boss</c> commands share (docs/specs/27-final-boss.md rule 7.6).</summary>
    internal static class BossCommands
    {
        /// <summary>The panel section of the boss commands.</summary>
        internal const string Group = "Boss";

        /// <summary>The scene's boss driver; throws when the scene has none, which the panel logs.</summary>
        internal static BossDriver Driver()
        {
            var driver = UnityEngine.Object.FindAnyObjectByType<BossDriver>();
            if (driver == null)
            {
                throw new InvalidOperationException("the scene has no BossDriver");
            }

            return driver;
        }
    }
}
