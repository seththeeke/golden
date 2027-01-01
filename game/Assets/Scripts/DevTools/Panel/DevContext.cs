using Golden.Core.Session;
using Golden.Runtime.Root;
using UnityEngine;

namespace Golden.DevTools.Panel
{
    /// <summary>What a developer command may use (docs/specs/10-hud-and-devtools.md section 4.2).</summary>
    /// <param name="Session">The running session.</param>
    /// <param name="ViewCamera">The player's view camera.</param>
    /// <param name="Root">The scene's composition root.</param>
    /// <param name="Panel">The panel running the command.</param>
    public sealed record DevContext(GameSession Session, Camera ViewCamera, GameRoot Root, DevPanel Panel);
}
