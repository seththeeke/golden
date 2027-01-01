using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The palm emitter that throws black holes: a bracer, a palm plate ringed by spinning bands and glowing nodes, and a small dark orb with a bright rim while a throw is ready (docs/specs/16-equipment-tiers.md rule 3.5.8).</summary>
    public sealed class BlackHoleLauncherRig : ToolRig
    {
        /// <summary>How long the orb takes to leave the palm on a throw.</summary>
        public const float ShootSeconds = 0.08f;

        /// <summary>How long a new orb takes to grow back in the palm.</summary>
        public const float RegrowSeconds = 0.5f;

        private const int RingSegments = 12;
        private const float InnerRingRadius = 0.04f;
        private const float OuterRingRadius = 0.052f;
        private const float RingThickness = 0.005f;
        private const float InnerSpinDegreesPerSecond = -60f;
        private const float OuterSpinDegreesPerSecond = 110f;
        private const float FiringSpinBoost = 6f;
        private const float NodeRadius = 0.03f;
        private const float NodeSize = 0.008f;
        private const float NodePulsePerSecond = 4f;
        private const float OrbDiameter = 0.035f;
        private const float OrbRimScale = 1.18f;
        private const float OrbPulse = 0.06f;
        private const float OrbPulsePerSecond = 5f;
        private const float OrbZ = 0.115f;
        private const float ShootMeters = 0.18f;
        private const float RecoilMeters = 0.018f;

        private readonly List<Material> _materials = new List<Material>();
        private Transform? _innerRing;
        private Transform? _outerRing;
        private Transform? _orb;
        private Material? _nodeMaterial;
        private Material? _conduitMaterial;
        private Vector3 _rest;
        private Color _nodeGlow;
        private bool _firing;
        private float _fireElapsed;
        private float _age;

        /// <inheritdoc/>
        public override ToolModelKind Kind => ToolModelKind.POCKET_BLACK_HOLES;

        /// <inheritdoc/>
        public override bool IsMoving => _firing;

        /// <summary>The orb's scale relative to ready: 1 ready, 0 just thrown.</summary>
        public float OrbScale => _orb == null ? 0f : _orb.localScale.x / OrbDiameter;

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            Root = Node(model, "PocketBlackHoles", Vector3.zero, materials);
            _nodeGlow = new Color(2.2f, 1.3f, 0.45f);
            if (SpawnModel(Kind, Root, materials, renderers))
            {
                // The Blender gauntlet (docs/specs/27-tool-art.md section 4): one node material lights all four, the conduits glow with the throw.
                _nodeMaterial = Keep(OwnCopy(Require(Root, "Node0").GetComponent<Renderer>()));
                for (var i = 1; i < 4; i++)
                {
                    Require(Root, $"Node{i}").GetComponent<Renderer>().sharedMaterial = _nodeMaterial;
                }

                _nodeMaterial.EnableKeyword("_EMISSION");
                var bracer = Require(Root, "Bracer").GetComponent<Renderer>();
                var bracerMaterials = bracer.sharedMaterials;
                for (var i = 0; i < bracerMaterials.Length; i++)
                {
                    if (bracerMaterials[i] != null && bracerMaterials[i].name.StartsWith("ConduitGlow", System.StringComparison.Ordinal))
                    {
                        _conduitMaterial = Keep(new Material(bracerMaterials[i]));
                        _conduitMaterial.EnableKeyword("_EMISSION");
                        bracerMaterials[i] = _conduitMaterial;
                    }
                }

                bracer.sharedMaterials = bracerMaterials;
                // The bracer lies along the forearm, rising 25 degrees to the open palm and its emitter.
                HoldPose(Root, new Vector3(0f, 0.04f, 0f), new Vector3(-25f, -8f, 0f));
                _rest = Root.localPosition;
                _innerRing = Require(Root, "InnerRing");
                _outerRing = Require(Root, "OuterRing");
                _orb = Require(Root, "Orb");
                _orb.localScale = Vector3.one * OrbDiameter;
                var core = Keep(OwnCopy(Require(Root, "Orb/Core").GetComponent<Renderer>()));
                core.SetColor("_BaseColor", Color.black);
                core.SetFloat("_Smoothness", 0f);
                var rim = Keep(OwnCopy(Require(Root, "Orb/Rim").GetComponent<Renderer>()));
                rim.SetColor("_BaseColor", Color.black);
                SetGlow(rim, new Color(3f, 1.7f, 0.6f), 1f);
                rim.SetFloat("_Cull", (float)CullMode.Front);
                Tip = Require(Root, "ModelTip");
                GripRight = Node(Root, "GripRight", new Vector3(0f, -0.004f, 0.074f), materials);
            }
            else
            {
                BuildPrimitives(materials, renderers);
            }
        }

        private void BuildPrimitives(ToolRigMaterials materials, List<Renderer> renderers)
        {
            var dark = Keep(materials.Tinted(new Color(0.16f, 0.16f, 0.2f), 0.9f, 0.7f));
            var steel = Keep(materials.Tinted(new Color(0.55f, 0.56f, 0.6f), 0.85f, 0.55f));
            var band = Keep(materials.Tinted(new Color(0.35f, 0.25f, 0.12f), 0.9f, 0.6f, new Color(1.2f, 0.6f, 0.15f)));
            _nodeMaterial = Keep(materials.Tinted(Color.black, 0f, 0.4f, _nodeGlow));
            var core = Keep(materials.Tinted(Color.black, 0f, 0f));
            var rim = Keep(materials.Tinted(Color.black, 0f, 0f, new Color(3f, 1.7f, 0.6f)));
            rim.SetFloat("_Cull", (float)CullMode.Front);

            Part(Root!, "Bracer", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.062f, 0.055f, 0.062f), dark, materials, renderers);
            Part(Root!, "BracerBandBack", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.025f), new Vector3(90f, 0f, 0f), new Vector3(0.068f, 0.006f, 0.068f), steel, materials, renderers);
            Part(Root!, "BracerBandFront", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.068f, 0.006f, 0.068f), steel, materials, renderers);
            Part(Root!, "Conduit", PrimitiveType.Cube, new Vector3(0f, 0.033f, 0.03f), Vector3.zero, new Vector3(0.012f, 0.008f, 0.08f), band, materials, renderers);
            Part(Root!, "PalmPlate", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.085f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.005f, 0.07f), steel, materials, renderers);
            Part(Root!, "PalmLens", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.09f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.002f, 0.03f), band, materials, renderers);
            for (var i = 0; i < 4; i++)
            {
                var angle = (45f + (90f * i)) * Mathf.Deg2Rad;
                var position = new Vector3(Mathf.Cos(angle) * NodeRadius, Mathf.Sin(angle) * NodeRadius, 0.09f);
                Part(Root!, $"Node{i}", PrimitiveType.Sphere, position, Vector3.zero, Vector3.one * NodeSize, _nodeMaterial, materials, renderers);
            }

            _innerRing = Ring(Root!, "InnerRing", InnerRingRadius, 0.095f, band, materials, renderers);
            _outerRing = Ring(Root!, "OuterRing", OuterRingRadius, 0.088f, dark, materials, renderers);
            _orb = Node(Root!, "Orb", new Vector3(0f, 0f, OrbZ), materials);
            _orb.localScale = Vector3.one * OrbDiameter;
            Part(_orb, "Core", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one, core, materials, renderers);
            Part(_orb, "Rim", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one * OrbRimScale, rim, materials, renderers);
            Tip = Node(Root!, "ModelTip", new Vector3(0f, 0f, OrbZ), materials);
        }

        /// <inheritdoc/>
        public override void Activated()
        {
            _firing = true;
            _fireElapsed = 0f;
        }

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            if (Root == null || _orb == null)
            {
                return;
            }

            _age += deltaSeconds;
            var boost = 1f;
            var orbScale = 1f + (OrbPulse * Mathf.Sin(_age * OrbPulsePerSecond));
            var orbZ = OrbZ;
            var recoil = 0f;
            if (_firing)
            {
                _fireElapsed += deltaSeconds;
                if (_fireElapsed < ShootSeconds)
                {
                    var t = _fireElapsed / ShootSeconds;
                    orbZ = OrbZ + (ShootMeters * t);
                    orbScale = 1f - t;
                    recoil = RecoilMeters * t;
                    boost = FiringSpinBoost;
                }
                else if (_fireElapsed < ShootSeconds + RegrowSeconds)
                {
                    var t = (_fireElapsed - ShootSeconds) / RegrowSeconds;
                    orbScale = Mathf.SmoothStep(0f, 1f, t);
                    recoil = RecoilMeters * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3f)));
                    boost = Mathf.Lerp(FiringSpinBoost, 1f, t);
                }
                else
                {
                    _firing = false;
                }
            }

            _orb.localPosition = new Vector3(0f, 0f, orbZ);
            _orb.localScale = Vector3.one * (OrbDiameter * orbScale);
            Root.localPosition = _rest + (Root.localRotation * new Vector3(0f, 0f, -recoil));
            if (_innerRing != null && _outerRing != null)
            {
                _innerRing.localRotation *= Quaternion.Euler(0f, 0f, InnerSpinDegreesPerSecond * boost * deltaSeconds);
                _outerRing.localRotation *= Quaternion.Euler(0f, 0f, OuterSpinDegreesPerSecond * boost * deltaSeconds);
            }

            if (_nodeMaterial != null)
            {
                var pulse = 0.6f + (0.4f * Mathf.Sin(_age * NodePulsePerSecond)) + (_firing ? 1f : 0f);
                _nodeMaterial.SetColor("_EmissionColor", _nodeGlow * pulse);
            }

            if (_conduitMaterial != null)
            {
                // The conduits breathe at rest and flare along the bracer as a throw leaves the palm.
                var flare = _firing ? Mathf.Clamp01(1f - (_fireElapsed / (ShootSeconds + RegrowSeconds))) : 0f;
                _conduitMaterial.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.15f) * (0.6f + (0.3f * Mathf.Sin(_age * 2f)) + (4f * flare)));
            }
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _firing = false;
            _fireElapsed = 0f;
            if (Root != null)
            {
                Root.localPosition = _rest;
            }

            if (_orb != null)
            {
                _orb.localPosition = new Vector3(0f, 0f, OrbZ);
                _orb.localScale = Vector3.one * OrbDiameter;
            }
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            foreach (var material in _materials)
            {
                Object.Destroy(material);
            }

            _materials.Clear();
        }

        /// <summary>A band of <see cref="RingSegments"/> thin bars around the palm at <paramref name="radius"/>, facing forward.</summary>
        private static Transform Ring(Transform parent, string ringName, float radius, float z, Material material, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var ring = Node(parent, ringName, new Vector3(0f, 0f, z), materials);
            var length = 2f * Mathf.PI * radius / RingSegments * 1.05f;
            for (var i = 0; i < RingSegments; i++)
            {
                var degrees = 360f * i / RingSegments;
                var angle = degrees * Mathf.Deg2Rad;
                var position = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                Part(ring, $"Segment{i}", PrimitiveType.Cube, position, new Vector3(0f, 0f, degrees), new Vector3(RingThickness, length, RingThickness), material, materials, renderers);
            }

            return ring;
        }

        private Material Keep(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
