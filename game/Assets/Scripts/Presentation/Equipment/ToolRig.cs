using System;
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

        /// <summary>Where the right hand holds the tool: the handle's center, riding the part that moves (docs/specs/27-tool-art.md rule 3.3); null for the tweezers' own hand.</summary>
        public Transform? GripRight { get; protected set; }

        /// <summary>Where the left hand holds the tool, or null when it rests.</summary>
        public Transform? GripLeft { get; protected set; }

        /// <summary>How far the right index finger pulls the trigger: 0 resting on it, 1 pulled.</summary>
        public virtual float TriggerPull => 0f;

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
        /// <summary>Spawns <paramref name="kind"/>'s Blender model with its children directly under <paramref name="parent"/>, on the view's layer, casting no shadows, every renderer listed; false when the view has no model for the kind (docs/specs/27-tool-art.md rule 3.1.2).</summary>
        protected static bool SpawnModel(ToolModelKind kind, Transform parent, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var prefab = materials.Model(kind);
            if (prefab == null)
            {
                return false;
            }

            MoveModel(prefab, parent, materials.Layer, renderers);
            return true;
        }

        /// <summary>Instantiates <paramref name="prefab"/> and moves its children under <paramref name="parent"/> with their local poses.</summary>
        internal static void MoveModel(GameObject prefab, Transform parent, int layer, List<Renderer> renderers)
        {
            var instance = UnityEngine.Object.Instantiate(prefab, parent, false);
            var children = new List<Transform>();
            foreach (Transform child in instance.transform)
            {
                children.Add(child);
            }

            foreach (var child in children)
            {
                child.SetParent(parent, false);
                foreach (var t in child.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = layer;
                }

                foreach (var renderer in child.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderers.Add(renderer);
                }
            }

            instance.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(instance);
            Nest(parent);
        }

        /// <summary>Turns a Blender tool's root into its in-hand pose (docs/specs/27-tool-art.md rule 3.1.6): yawed in toward the crosshair so its side shows, as a first-person viewmodel is held.</summary>
        protected static void HoldPose(Transform root, Vector3 position, Vector3 euler, float scale = 1f)
        {
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(euler);
            root.localScale = Vector3.one * scale;
        }

        /// <summary>The separator in a flat model child's name between its path's parts (art-source/common/golden_tools.py).</summary>
        internal const string PathSeparator = "__";

        /// <summary>Rebuilds a tool model's nesting under <paramref name="root"/>: a child named <c>Drum__Roll</c> moves under <c>Drum</c> as <c>Roll</c>, keeping its pose. Blender exports every part flat, because its FBX export turns nested parts 90 degrees.</summary>
        internal static void Nest(Transform root)
        {
            var flat = new List<Transform>();
            foreach (Transform child in root)
            {
                if (child.name.Contains(PathSeparator))
                {
                    flat.Add(child);
                }
            }

            flat.Sort((a, b) => a.name.Split(PathSeparator).Length.CompareTo(b.name.Split(PathSeparator).Length));
            foreach (var child in flat)
            {
                var parts = child.name.Split(PathSeparator);
                var parent = root.Find(string.Join("/", parts, 0, parts.Length - 1));
                if (parent == null)
                {
                    throw new InvalidOperationException($"the tool model under {root.name} has {child.name} but no {string.Join("/", parts, 0, parts.Length - 1)}");
                }

                child.SetParent(parent, true);
                child.name = parts[parts.Length - 1];
            }
        }

        /// <summary>The part at <paramref name="path"/> under <paramref name="root"/>; a missing part is a configuration error naming both (rule 3.1.3).</summary>
        protected static Transform Require(Transform root, string path) =>
            root.Find(path) ?? throw new InvalidOperationException($"the {root.name} tool model has no {path}");

        /// <summary>A runtime copy of the renderer's first material, assigned to it, for the rig to tint or light and destroy (rule 3.1.4).</summary>
        protected static Material OwnCopy(Renderer renderer)
        {
            var copy = new Material(renderer.sharedMaterial);
            renderer.sharedMaterial = copy;
            return copy;
        }

        /// <summary>Sets <paramref name="material"/>'s emission to <paramref name="color"/> times <paramref name="intensity"/>.</summary>
        protected static void SetGlow(Material material, Color color, float intensity)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
        }

        protected static Transform Node(Transform parent, string nodeName, Vector3 position, ToolRigMaterials materials)
        {
            var node = PrimitiveFactory.Empty(nodeName, parent, position);
            node.gameObject.layer = materials.Layer;
            return node;
        }
    }
}
