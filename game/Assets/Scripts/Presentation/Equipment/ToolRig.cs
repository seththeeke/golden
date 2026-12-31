using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>One held tool's placeholder model and motion (docs/specs/16-equipment-tiers.md rule 3.5.1). <see cref="HeldToolView"/> builds one per kind, shows the equipped one and forwards events to it.</summary>
    public abstract class ToolRig
    {
        /// <summary>The model kind this rig draws.</summary>
        public abstract ToolModelKind Kind { get; }

        /// <summary>The rig's root under the view's <c>Model</c>.</summary>
        public Transform? Root { get; protected set; }

        /// <summary>Where collected hair arrives.</summary>
        public Transform? Tip { get; protected set; }

        /// <summary>True while a click motion or a recoil runs.</summary>
        public virtual bool IsMoving => false;

        /// <summary>How full the rig's visible hair store is, 0 to 1.</summary>
        public virtual float Fill => 0f;

        /// <summary>Live hair particles in the rig's suction stream.</summary>
        public virtual int StreamParticleCount => 0;

        /// <summary>Builds every part under <paramref name="model"/>, adding each renderer to <paramref name="renderers"/>.</summary>
        public abstract void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers);

        /// <summary>A <c>ToolActivated</c> for the shown tool.</summary>
        public virtual void Activated()
        {
        }

        /// <summary>A <c>ToolUsed</c> for the shown tool.</summary>
        public virtual void Used(double collected)
        {
        }

        /// <summary>The bag was emptied at the bin or hair was banked.</summary>
        public virtual void Emptied()
        {
        }

        /// <summary>Advances the rig's motion and effects.</summary>
        public virtual void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
        }

        /// <summary>Puts the rig at rest and stops its effects.</summary>
        public virtual void ResetMotion()
        {
        }

        /// <summary>Destroys the runtime materials and meshes the rig made.</summary>
        public virtual void Dispose()
        {
        }

        /// <summary>A primitive part without a collider, on the rig's layer, casting no shadows, listed in <paramref name="renderers"/>.</summary>
        protected static MeshRenderer Part(Transform parent, string partName, PrimitiveType type, Vector3 position, Vector3 rotation, Vector3 scale, Material? material, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var part = PrimitiveFactory.Create(type, partName, parent, material, false);
            part.gameObject.layer = materials.Layer;
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.transform.localScale = scale;
            renderers.Add(part);
            return part;
        }

        /// <summary>An empty child on the rig's layer.</summary>
        protected static Transform Node(Transform parent, string nodeName, Vector3 position, ToolRigMaterials materials)
        {
            var node = PrimitiveFactory.Empty(nodeName, parent, position);
            node.gameObject.layer = materials.Layer;
            return node;
        }
    }
}
