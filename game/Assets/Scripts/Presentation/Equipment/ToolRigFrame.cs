using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>What a rig reads each frame (docs/specs/16-equipment-tiers.md rule 3.5.1).</summary>
    public readonly struct ToolRigFrame
    {
        /// <summary>Creates a frame.</summary>
        public ToolRigFrame(bool collecting, IReadOnlyList<Vector3> sources, Transform? viewCamera)
        {
            Collecting = collecting;
            Sources = sources;
            ViewCamera = viewCamera;
        }

        /// <summary>True while a hold tool collects.</summary>
        public bool Collecting { get; }

        /// <summary>The tops of the zones the tool touched last, in world space.</summary>
        public IReadOnlyList<Vector3> Sources { get; }

        /// <summary>The camera the tool is held in front of, when known.</summary>
        public Transform? ViewCamera { get; }
    }
}
