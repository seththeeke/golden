using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The three suction cannons, one profile per kind (docs/specs/16-equipment-tiers.md rule 3.5.7): the sparking, jerking Experiment G1, the Furiminator with its spinning funnel, and the Particle Obliterator with a wider funnel, shrinking hair and a pulse of light along the barrel.</summary>
    public sealed class SuctionCannonRig : ToolRig
    {
        private const float MaxStepSeconds = 0.05f;
        private const float SpringStiffness = 420f;
        private const float SpringDamping = 18f;
        private const float KickBackMetersPerSecond = 0.28f;
        private const float KickPitchDegreesPerSecond = 70f;
        private const float KickYawDegreesPerSecond = 35f;
        private const float RestMeters = 0.0001f;
        private const float RestMetersPerSecond = 0.002f;
        private const float RestDegrees = 0.01f;
        private const float RestDegreesPerSecond = 0.5f;
        private const float JerkIntervalMin = 0.06f;
        private const float JerkIntervalMax = 0.2f;
        private const float StartKick = 1.5f;
        private const float SoftStartKick = 0.3f;
        private const float GlowRate = 5f;
        private const float GlowIdle = 1f;
        private const float GlowFull = 6f;
        private const float FlickerRate = 12f;
        private const float FlickerDepth = 0.7f;
        private const float SparkIntervalMin = 0.4f;
        private const float SparkIntervalMax = 1.2f;
        private const int SparkCountMin = 6;
        private const int SparkCountMax = 12;
        private const int SparkMaxParticles = 96;
        private const float SparkLifeMin = 0.6f;
        private const float SparkLifeMax = 1.2f;
        private const float SparkSpeedMin = 1.2f;
        private const float SparkSpeedMax = 2.8f;
        private const float SparkSizeMin = 0.006f;
        private const float SparkSizeMax = 0.012f;
        private const float SparkConeDegrees = 55f;
        private const float SparkConeRadius = 0.02f;
        private const float SparkBounce = 0.4f;
        private const float SparkDampen = 0.2f;
        private const float SparkVelocityScale = 0.04f;
        private const float SparkLengthScale = 1.5f;
        private const float SparkEmission = 6f;
        private const float FunnelGrowSeconds = 0.2f;
        private const float FuriminatorSpinDegrees = 540f;
        private const float ObliteratorSpinDegrees = 900f;
        private const float PulseSeconds = 0.25f;
        private const float PulseKick = 0.3f;
        private const float PulsePeak = 8f;
        private const float PulseTail = 0.5f;
        private const float BarrelY = 0.05f;
        private const float BandFrontZ = 0.31f;
        private const float BandRearZ = 0.17f;
        private const float LightBaseSeconds = 0.6f;
        private const float LightStepSeconds = 0.25f;
        private const float LightCollectingFactor = 0.4f;
        private const float LightEmission = 4f;

        private readonly ToolModelKind _kind;
        private readonly CannonProfile _profile;
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _lights = new List<Material>();
        private readonly List<bool> _lightOn = new List<bool>();
        private SuctionStream? _stream;
        private SuctionFx? _fx;
        private Transform? _pivot;
        private Mesh? _ring;
        private Material? _glowMaterial;
        private Color _glowColor;
        private ParticleSystem? _sparks;
        private Transform? _funnel;
        private float _funnelSpin;
        private Transform? _band;
        private Material? _bandMaterial;
        private bool _recoiling;
        private float _back;
        private float _backVelocity;
        private float _pitch;
        private float _pitchVelocity;
        private float _yaw;
        private float _yawVelocity;
        private float _jerkTimer;
        private float _sparkTimer;
        private float _glow;
        private float _clock;
        private float _funnelScale;
        private float _funnelAngle;
        private bool _pulsing;
        private float _pulseTime;
        private Transform? _needle;
        private Transform? _panel;
        private Transform? _finRing;
        private Transform? _core;
        private Material? _ventMaterial;
        private float _needleAngle;
        private float _spin;
        private float _spinAngle;
        private float _heat;
        private float _trigger;

        /// <summary>Creates the rig for <paramref name="kind"/>: <c>EXPERIMENT_G1</c>, <c>FURIMINATOR</c> or <c>PARTICLE_OBLITERATOR</c>; throws <see cref="System.ArgumentOutOfRangeException"/> for any other kind.</summary>
        public SuctionCannonRig(ToolModelKind kind)
        {
            _kind = kind;
            _profile = CannonProfile.For(kind);
        }

        /// <inheritdoc/>
        public override ToolModelKind Kind => _kind;

        /// <inheritdoc/>
        public override bool IsMoving => _recoiling;

        /// <inheritdoc/>
        public override float TriggerPull => _trigger;

        /// <inheritdoc/>
        public override int StreamParticleCount => _stream?.ParticleCount ?? 0;

        /// <summary>Spark bursts thrown from the coils since the rig was built (rule 3.5.7.1); always 0 for the other cannons.</summary>
        public int SparkBursts { get; private set; }

        /// <summary>True while the vortex funnel shows in front of the muzzle, growing, spinning or shrinking (rules 3.5.7.2 and 3.5.7.3).</summary>
        public bool FunnelVisible => _funnelScale > 0f;

        /// <summary>Pulses of light started along the barrel since the rig was built (rule 3.5.7.3); always 0 for the other cannons.</summary>
        public int Pulses { get; private set; }

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            Root = Node(model, RootName(_kind), Vector3.zero, materials);
            _ring = CannonMeshes.Torus(0.2f, 24, 8);
            _meshes.Add(_ring);
            if (SpawnModel(_kind, Root, materials, renderers))
            {
                BindModel(materials, renderers);
            }
            else
            {
                BuildPrimitives(materials, renderers);
            }

            _stream = new SuctionStream(Root, materials.Hair, materials.Layer, _profile.EmissionPerSecond, _profile.Gravity, _profile.Vortex, _profile.ShrinkOnArrival);
            _fx = SuctionFx.Create(_kind, Root, materials);
            ResetMotion();
        }

        /// <summary>Finds the Blender cannon's moving and glowing parts (docs/specs/27-tool-art.md section 4) and adds the rig's sparks and funnel.</summary>
        private void BindModel(ToolRigMaterials materials, List<Renderer> renderers)
        {
            var root = Root!;
            HoldPose(root, new Vector3(-0.01f, 0.055f, 0.02f), new Vector3(3f, -10f, 0f));
            _pivot = Require(root, "Pivot");
            Tip = Require(root, "Pivot/ModelTip");
            GripRight = Node(_pivot, "GripRight", _kind switch
            {
                ToolModelKind.EXPERIMENT_G1 => new Vector3(0f, -0.038f, -0.014f),
                ToolModelKind.FURIMINATOR => new Vector3(0f, -0.038f, -0.006f),
                _ => new Vector3(0f, -0.044f, -0.024f),
            }, materials);
            if (_kind == ToolModelKind.PARTICLE_OBLITERATOR)
            {
                GripLeft = Node(_pivot, "GripLeft", new Vector3(0f, -0.022f, 0.1f), materials);
            }
            switch (_kind)
            {
                case ToolModelKind.EXPERIMENT_G1:
                    _glowColor = new Color(1f, 0.45f, 0.12f);
                    _glowMaterial = OwnMaterial(Require(root, "Pivot/Core").GetComponent<Renderer>());
                    Require(root, "Pivot/Coils").GetComponent<Renderer>().sharedMaterial = _glowMaterial;
                    MakeGlass(Require(root, "Pivot/Chamber").GetComponent<Renderer>(), new Color(0.82f, 0.92f, 0.96f, 0.3f));
                    _needle = Require(root, "Pivot/Gauge/Needle");
                    _panel = Require(root, "Pivot/Panel");
                    BuildSparks(_pivot, new Vector3(0f, 0.065f, 0.2f), materials, renderers);
                    break;
                case ToolModelKind.FURIMINATOR:
                    _glowColor = new Color(0.2f, 0.85f, 1f);
                    _glowMaterial = OwnMaterial(Require(root, "Pivot/Ring").GetComponent<Renderer>());
                    for (var i = 0; i < 3; i++)
                    {
                        var light = OwnMaterial(Require(root, $"Pivot/Light{i}").GetComponent<Renderer>());
                        light.EnableKeyword("_EMISSION");
                        _lights.Add(light);
                        _lightOn.Add(false);
                    }

                    _finRing = Require(root, "Pivot/FinRing");
                    BuildFunnel(_pivot, Tip.localPosition, CannonMeshes.Funnel(0.03f, 0.22f, 0.45f, 6, 1.6f), new Color(0.4f, 0.9f, 1f, 0.22f), new Color(0.1f, 0.4f, 0.5f), FuriminatorSpinDegrees, materials, renderers);
                    break;
                default:
                    _glowColor = new Color(1f, 0.35f, 0.1f);
                    _glowMaterial = OwnMaterial(Require(root, "Pivot/CoreRim").GetComponent<Renderer>());
                    _band = Require(root, "Pivot/PulseBand");
                    _bandMaterial = OwnMaterial(_band.GetComponent<Renderer>());
                    _bandMaterial.EnableKeyword("_EMISSION");
                    _core = Require(root, "Pivot/Core");
                    _ventMaterial = OwnMaterial(Require(root, "Pivot/VentsLeft").GetComponent<Renderer>());
                    _ventMaterial.EnableKeyword("_EMISSION");
                    Require(root, "Pivot/VentsRight").GetComponent<Renderer>().sharedMaterial = _ventMaterial;
                    MakeGlass(Require(root, "Pivot/Window").GetComponent<Renderer>(), new Color(0.75f, 0.85f, 0.92f, 0.25f));
                    BuildFunnel(_pivot, Tip.localPosition, CannonMeshes.Funnel(0.05f, 0.35f, 0.6f, 8, 2.2f), new Color(1f, 0.55f, 0.25f, 0.2f), new Color(0.5f, 0.18f, 0.05f), ObliteratorSpinDegrees, materials, renderers);
                    break;
            }

            _glowMaterial.EnableKeyword("_EMISSION");
        }

        private Material OwnMaterial(Renderer renderer)
        {
            var copy = OwnCopy(renderer);
            _materials.Add(copy);
            return copy;
        }

        /// <summary>A see-through copy of the renderer's material, for the chamber and the core window.</summary>
        private void MakeGlass(Renderer renderer, Color tint)
        {
            var glass = OwnMaterial(renderer);
            glass.SetColor("_BaseColor", tint);
            glass.SetFloat("_Smoothness", 0.95f);
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            glass.SetOverrideTag("RenderType", "Transparent");
        }

        private void BuildPrimitives(ToolRigMaterials materials, List<Renderer> renderers)
        {
            _pivot = Node(Root!, "Pivot", Vector3.zero, materials);
            switch (_kind)
            {
                case ToolModelKind.EXPERIMENT_G1:
                    BuildExperiment(_pivot, materials, renderers);
                    break;
                case ToolModelKind.FURIMINATOR:
                    BuildFuriminator(_pivot, materials, renderers);
                    break;
                default:
                    BuildObliterator(_pivot, materials, renderers);
                    break;
            }
        }

        /// <inheritdoc/>
        public override void Activated() => Kick(_profile.Sparks ? StartKick : SoftStartKick);

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            if (_pivot == null || Tip == null)
            {
                return;
            }

            var step = Mathf.Min(deltaSeconds, MaxStepSeconds);
            var collecting = frame.Collecting;
            _clock += step;
            _stream?.Tick(deltaSeconds, collecting, frame.Sources, Tip);
            _fx?.Tick(deltaSeconds, collecting, frame.Sources, Tip);
            _glow = Mathf.MoveTowards(_glow, collecting ? 1f : 0f, GlowRate * step);
            if (_profile.Sparks && collecting)
            {
                TickJerks(step);
                TickSparks(step);
            }

            if (_profile.Funnel)
            {
                TickFunnel(step, collecting);
            }

            if (_profile.Pulses)
            {
                TickPulse(step, collecting);
            }

            TickLights(collecting);
            _trigger = Mathf.MoveTowards(_trigger, collecting ? 1f : 0f, step * (collecting ? 16f : 8f));
            TickModelParts(step, collecting);
            ApplyGlow();
            StepSpring(step);
        }

        /// <summary>The Blender cannons' extra motion: G1's gauge needle and loose panel, the Furiminator's fin ring, the obliterator's core and heating vents.</summary>
        private void TickModelParts(float step, bool collecting)
        {
            if (_needle != null)
            {
                // The needle swings up into the red while collecting and jitters there; at rest it sags back to zero.
                var target = collecting ? 105f + (Mathf.PerlinNoise(_clock * 7f, 1f) * 35f) : 0f;
                _needleAngle = Mathf.Lerp(_needleAngle, target, 1f - Mathf.Exp(-(collecting ? 10f : 4f) * step));
                _needle.localRotation = Quaternion.Euler(0f, 0f, 60f - _needleAngle);
            }

            if (_panel != null)
            {
                var rattle = collecting ? 5f * (Mathf.PerlinNoise(_clock * 31f, 3f) - 0.5f) : 0f;
                _panel.localRotation = Quaternion.Euler(0f, 0f, rattle);
            }

            _spin = Mathf.MoveTowards(_spin, collecting ? 1f : 0f, step * (collecting ? 4f : 1.6f));
            _spinAngle = Mathf.Repeat(_spinAngle + (_spin * _spin * 1440f * step), 360f);
            if (_finRing != null)
            {
                _finRing.localRotation = Quaternion.Euler(0f, 0f, -_spinAngle);
            }

            if (_core != null)
            {
                _core.localRotation = Quaternion.Euler(_spinAngle * 0.5f, _spinAngle, 0f);
            }

            if (_ventMaterial != null)
            {
                // The vents heat over 1.5 s of firing and cool over 3 s.
                _heat = Mathf.MoveTowards(_heat, collecting ? 1f : 0f, step / (collecting ? 1.5f : 3f));
                _ventMaterial.SetColor("_EmissionColor", new Color(1f, 0.32f, 0.08f) * (_heat * _heat * 3f));
            }
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _recoiling = false;
            _back = _backVelocity = _pitch = _pitchVelocity = _yaw = _yawVelocity = 0f;
            if (_pivot != null)
            {
                _pivot.localPosition = Vector3.zero;
                _pivot.localRotation = Quaternion.identity;
            }

            _clock = 0f;
            _glow = 0f;
            ApplyGlow();
            _funnelScale = 0f;
            if (_funnel != null)
            {
                _funnel.gameObject.SetActive(false);
            }

            _pulsing = false;
            _pulseTime = 0f;
            if (_band != null)
            {
                _band.gameObject.SetActive(false);
            }

            _jerkTimer = 0f;
            _needleAngle = 0f;
            _spin = 0f;
            _heat = 0f;
            _sparkTimer = Random.Range(SparkIntervalMin, SparkIntervalMax);
            if (_sparks != null)
            {
                _sparks.Clear(true);
            }

            _stream?.Clear();
            _fx?.Clear();
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            _stream?.Dispose();
            _stream = null;
            _fx?.Dispose();
            _fx = null;
            foreach (var material in _materials)
            {
                Release(material);
            }

            foreach (var mesh in _meshes)
            {
                Release(mesh);
            }

            _materials.Clear();
            _meshes.Clear();
            _lights.Clear();
            _lightOn.Clear();
        }

        private static string RootName(ToolModelKind kind) => kind switch
        {
            ToolModelKind.EXPERIMENT_G1 => "ExperimentG1",
            ToolModelKind.FURIMINATOR => "Furiminator",
            _ => "ParticleObliterator",
        };

        /// <summary>Rule 3.5.7.1: a box body with a bolted-on side box and battery, a brass barrel wound with copper coils, a glass chamber with a glowing core and a pistol grip.</summary>
        private void BuildExperiment(Transform pivot, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var gunmetal = Mat(materials, new Color(0.22f, 0.23f, 0.25f), 0.7f, 0.4f);
            var olive = Mat(materials, new Color(0.35f, 0.38f, 0.22f), 0.2f, 0.3f);
            var brass = Mat(materials, new Color(0.72f, 0.55f, 0.25f), 0.9f, 0.6f);
            var copper = Mat(materials, new Color(0.72f, 0.38f, 0.2f), 1f, 0.7f);
            var rubber = Mat(materials, new Color(0.08f, 0.08f, 0.08f), 0f, 0.2f);
            var glass = Glass(materials, new Color(0.7f, 0.9f, 1f, 0.25f));
            _glowColor = new Color(0.3f, 1f, 0.6f);
            var core = Mat(materials, _glowColor, 0f, 0.8f, _glowColor);
            _glowMaterial = core;

            Part(pivot, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.035f, -0.01f), new Vector3(15f, 0f, 0f), new Vector3(0.03f, 0.09f, 0.04f), rubber, materials, renderers);
            Part(pivot, "TriggerGuard", PrimitiveType.Cube, new Vector3(0f, -0.012f, 0.028f), Vector3.zero, new Vector3(0.006f, 0.02f, 0.03f), gunmetal, materials, renderers);
            Part(pivot, "Body", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.05f), Vector3.zero, new Vector3(0.08f, 0.07f, 0.16f), gunmetal, materials, renderers);
            Part(pivot, "SideBox", PrimitiveType.Cube, new Vector3(0.05f, 0.06f, 0.01f), new Vector3(0f, 0f, 8f), new Vector3(0.03f, 0.05f, 0.07f), olive, materials, renderers);
            Part(pivot, "Battery", PrimitiveType.Cylinder, new Vector3(-0.05f, 0.03f, 0.03f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.04f, 0.03f), olive, materials, renderers);
            Part(pivot, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.04f, 0.07f, 0.04f), brass, materials, renderers);
            Part(pivot, "MuzzleFlare", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0.275f), new Vector3(90f, 0f, 0f), new Vector3(0.06f, 0.008f, 0.06f), gunmetal, materials, renderers);
            for (var i = 0; i < 5; i++)
            {
                MeshPart(pivot, $"Coil{i}", _ring!, new Vector3(0f, 0.04f, 0.15f + (i * 0.025f)), Vector3.zero, Vector3.one * 0.026f, copper, materials, renderers);
            }

            Part(pivot, "CoilWire", PrimitiveType.Cylinder, new Vector3(0.035f, 0.06f, 0.1f), new Vector3(70f, 0f, 0f), new Vector3(0.006f, 0.05f, 0.006f), copper, materials, renderers);
            Part(pivot, "Chamber", PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0.03f), Vector3.zero, new Vector3(0.05f, 0.025f, 0.05f), glass, materials, renderers);
            Part(pivot, "ChamberCap", PrimitiveType.Cylinder, new Vector3(0f, 0.127f, 0.03f), Vector3.zero, new Vector3(0.056f, 0.004f, 0.056f), gunmetal, materials, renderers);
            Part(pivot, "Core", PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0.03f), Vector3.zero, Vector3.one * 0.022f, core, materials, renderers);
            BuildSparks(pivot, new Vector3(0f, 0.065f, 0.2f), materials, renderers);
            Tip = Node(pivot, "ModelTip", new Vector3(0f, 0.04f, 0.285f), materials);
        }

        /// <summary>Rule 3.5.7.2: a smooth capsule body, fins, a glowing ring around the muzzle, three indicator lights and the funnel.</summary>
        private void BuildFuriminator(Transform pivot, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var pearl = Mat(materials, new Color(0.9f, 0.92f, 0.95f), 0.3f, 0.9f);
            var accent = Mat(materials, new Color(0.12f, 0.14f, 0.18f), 0.6f, 0.8f);
            _glowColor = new Color(0.2f, 0.85f, 1f);
            var ring = Mat(materials, _glowColor, 0f, 0.9f, _glowColor);
            _glowMaterial = ring;

            Part(pivot, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.035f, -0.01f), new Vector3(12f, 0f, 0f), new Vector3(0.028f, 0.085f, 0.038f), accent, materials, renderers);
            Part(pivot, "Body", PrimitiveType.Capsule, new Vector3(0f, 0.045f, 0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.075f, 0.12f, 0.075f), pearl, materials, renderers);
            Part(pivot, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0.225f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.05f, 0.05f), accent, materials, renderers);
            Part(pivot, "FinTop", PrimitiveType.Cube, new Vector3(0f, 0.09f, 0f), new Vector3(-10f, 0f, 0f), new Vector3(0.004f, 0.03f, 0.08f), pearl, materials, renderers);
            Part(pivot, "FinLeft", PrimitiveType.Cube, new Vector3(-0.038f, 0.02f, 0f), new Vector3(0f, 0f, -50f), new Vector3(0.004f, 0.03f, 0.07f), pearl, materials, renderers);
            Part(pivot, "FinRight", PrimitiveType.Cube, new Vector3(0.038f, 0.02f, 0f), new Vector3(0f, 0f, 50f), new Vector3(0.004f, 0.03f, 0.07f), pearl, materials, renderers);
            MeshPart(pivot, "Ring", _ring!, new Vector3(0f, 0.045f, 0.275f), Vector3.zero, Vector3.one * 0.03f, ring, materials, renderers);
            for (var i = 0; i < 3; i++)
            {
                var light = Mat(materials, new Color(0.3f, 1f, 0.4f), 0f, 0.9f, Color.black);
                _lights.Add(light);
                _lightOn.Add(false);
                Part(pivot, $"Light{i}", PrimitiveType.Sphere, new Vector3(0f, 0.083f, 0.06f + (i * 0.025f)), Vector3.zero, Vector3.one * 0.01f, light, materials, renderers);
            }

            var tip = new Vector3(0f, 0.045f, 0.28f);
            BuildFunnel(pivot, tip, CannonMeshes.Funnel(0.03f, 0.22f, 0.45f, 6, 1.6f), new Color(0.4f, 0.9f, 1f, 0.22f), new Color(0.1f, 0.4f, 0.5f), FuriminatorSpinDegrees, materials, renderers);
            Tip = Node(pivot, "ModelTip", tip, materials);
        }

        /// <summary>Rule 3.5.7.3: a heavy body with cooling vents, a dark core with a glowing rim, a large muzzle, the pulse band and a wider funnel.</summary>
        private void BuildObliterator(Transform pivot, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var steel = Mat(materials, new Color(0.15f, 0.15f, 0.17f), 0.8f, 0.5f);
            var black = Mat(materials, new Color(0.02f, 0.02f, 0.02f), 0f, 0.95f);
            var vent = Mat(materials, new Color(0.3f, 0.3f, 0.32f), 0.7f, 0.4f);
            _glowColor = new Color(1f, 0.35f, 0.1f);
            var rim = Mat(materials, _glowColor, 0f, 0.9f, _glowColor);
            _glowMaterial = rim;
            var band = Mat(materials, PulseColor, 0f, 0.9f, PulseColor * PulsePeak);
            _bandMaterial = band;

            Part(pivot, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.02f), new Vector3(12f, 0f, 0f), new Vector3(0.032f, 0.09f, 0.042f), black, materials, renderers);
            Part(pivot, "ForeGrip", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.1f), Vector3.zero, new Vector3(0.025f, 0.05f, 0.03f), black, materials, renderers);
            Part(pivot, "Body", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.06f), Vector3.zero, new Vector3(0.11f, 0.1f, 0.22f), steel, materials, renderers);
            for (var side = -1; side <= 1; side += 2)
            {
                for (var i = 0; i < 5; i++)
                {
                    Part(pivot, $"Vent{(side < 0 ? "Left" : "Right")}{i}", PrimitiveType.Cube, new Vector3(side * 0.057f, 0.05f, i * 0.025f), Vector3.zero, new Vector3(0.006f, 0.07f, 0.008f), vent, materials, renderers);
                }
            }

            Part(pivot, "Core", PrimitiveType.Cylinder, new Vector3(0f, 0.102f, 0.03f), Vector3.zero, new Vector3(0.06f, 0.004f, 0.06f), black, materials, renderers);
            MeshPart(pivot, "CoreRim", _ring!, new Vector3(0f, 0.104f, 0.03f), new Vector3(90f, 0f, 0f), Vector3.one * 0.032f, rim, materials, renderers);
            Part(pivot, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, BarrelY, 0.24f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.07f), steel, materials, renderers);
            Part(pivot, "Muzzle", PrimitiveType.Cylinder, new Vector3(0f, BarrelY, 0.315f), new Vector3(90f, 0f, 0f), new Vector3(0.11f, 0.012f, 0.11f), steel, materials, renderers);
            Part(pivot, "Bore", PrimitiveType.Cylinder, new Vector3(0f, BarrelY, 0.327f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.001f, 0.08f), black, materials, renderers);
            _band = MeshPart(pivot, "PulseBand", _ring!, new Vector3(0f, BarrelY, BandFrontZ), Vector3.zero, Vector3.one * 0.038f, band, materials, renderers).transform;

            var tip = new Vector3(0f, BarrelY, 0.33f);
            BuildFunnel(pivot, tip, CannonMeshes.Funnel(0.05f, 0.35f, 0.6f, 8, 2.2f), new Color(1f, 0.55f, 0.25f, 0.2f), new Color(0.5f, 0.18f, 0.05f), ObliteratorSpinDegrees, materials, renderers);
            Tip = Node(pivot, "ModelTip", tip, materials);
        }

        /// <summary>The coils' spark emitter: bursts only, real gravity, world collision with bounce, stretched billboards (rule 3.5.7.1).</summary>
        private void BuildSparks(Transform parent, Vector3 position, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var emitter = new GameObject("Sparks") { layer = materials.Layer };
            emitter.transform.SetParent(parent, false);
            emitter.transform.localPosition = position;
            emitter.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var sparks = emitter.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = sparks.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(SparkLifeMin, SparkLifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(SparkSpeedMin, SparkSpeedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(SparkSizeMin, SparkSizeMax);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = SparkMaxParticles;

            var emission = sparks.emission;
            emission.enabled = false;

            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = SparkConeDegrees;
            shape.radius = SparkConeRadius;

            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var collision = sparks.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.bounce = SparkBounce;
            collision.dampen = SparkDampen;
            collision.collidesWith = ~(1 << materials.Layer);
            collision.enableDynamicColliders = false;

            var orange = new Color(1f, 0.55f, 0.1f);
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = SparkVelocityScale;
            renderer.lengthScale = SparkLengthScale;
            renderer.sharedMaterial = Mat(materials, orange, 0f, 0.5f, orange * SparkEmission);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderers.Add(renderer);
            sparks.Play();
            _sparks = sparks;
        }

        /// <summary>The translucent spinning funnel at <paramref name="position"/>, opening along +z, hidden until collecting.</summary>
        private void BuildFunnel(Transform parent, Vector3 position, Mesh mesh, Color tint, Color emission, float spinDegrees, ToolRigMaterials materials, List<Renderer> renderers)
        {
            _meshes.Add(mesh);
            _funnel = MeshPart(parent, "Funnel", mesh, position, Vector3.zero, Vector3.zero, Glass(materials, tint, emission), materials, renderers).transform;
            _funnelSpin = spinDegrees;
        }

        private static Color PulseColor => new Color(1f, 0.7f, 0.3f);

        private void TickJerks(float step)
        {
            _jerkTimer -= step;
            if (_jerkTimer <= 0f)
            {
                Kick(1f);
                _jerkTimer = Random.Range(JerkIntervalMin, JerkIntervalMax);
            }
        }

        private void TickSparks(float step)
        {
            _sparkTimer -= step;
            if (_sparkTimer > 0f || _sparks == null)
            {
                return;
            }

            _sparkTimer = Random.Range(SparkIntervalMin, SparkIntervalMax);
            if (!_sparks.isPlaying)
            {
                _sparks.Play();
            }

            _sparks.Emit(Random.Range(SparkCountMin, SparkCountMax + 1));
            SparkBursts++;
        }

        private void TickFunnel(float step, bool collecting)
        {
            if (_funnel == null)
            {
                return;
            }

            _funnelScale = Mathf.MoveTowards(_funnelScale, collecting ? 1f : 0f, step / FunnelGrowSeconds);
            _funnelAngle = (_funnelAngle + (_funnelSpin * step)) % 360f;
            var shown = _funnelScale > 0f;
            _funnel.gameObject.SetActive(shown);
            if (shown)
            {
                _funnel.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, _funnelScale);
                _funnel.localRotation = Quaternion.Euler(0f, 0f, _funnelAngle);
            }
        }

        private void TickPulse(float step, bool collecting)
        {
            if (_band == null || _bandMaterial == null)
            {
                return;
            }

            if (!collecting)
            {
                _pulsing = false;
                _band.gameObject.SetActive(false);
                return;
            }

            if (!_pulsing)
            {
                _pulsing = true;
                _pulseTime = 0f;
                StartPulse();
            }
            else
            {
                _pulseTime += step;
                while (_pulseTime >= PulseSeconds)
                {
                    _pulseTime -= PulseSeconds;
                    StartPulse();
                }
            }

            var t = _pulseTime / PulseSeconds;
            _band.gameObject.SetActive(true);
            _band.localPosition = new Vector3(0f, BarrelY, Mathf.Lerp(BandFrontZ, BandRearZ, t));
            _bandMaterial.SetColor("_EmissionColor", PulseColor * Mathf.Lerp(PulsePeak, PulseTail, t));
        }

        private void StartPulse()
        {
            Pulses++;
            Kick(PulseKick);
        }

        private void TickLights(bool collecting)
        {
            for (var i = 0; i < _lights.Count; i++)
            {
                var period = (LightBaseSeconds + (i * LightStepSeconds)) * (collecting ? LightCollectingFactor : 1f);
                var on = (_clock / period) % 1f < 0.5f;
                if (on != _lightOn[i])
                {
                    _lightOn[i] = on;
                    _lights[i].SetColor("_EmissionColor", on ? new Color(0.3f, 1f, 0.4f) * LightEmission : Color.black);
                }
            }
        }

        private void ApplyGlow()
        {
            if (_glowMaterial == null)
            {
                return;
            }

            var intensity = Mathf.Lerp(GlowIdle, GlowFull, _glow);
            if (_profile.Sparks)
            {
                intensity *= 1f + (FlickerDepth * _glow * (Mathf.PerlinNoise(_clock * FlickerRate, 0f) - 0.5f));
            }

            _glowMaterial.SetColor("_EmissionColor", _glowColor * intensity);
        }

        /// <summary>Adds a random kick to the recoil spring, scaled by <paramref name="strength"/>: back, muzzle up, and a sideways twitch.</summary>
        private void Kick(float strength)
        {
            if (_pivot == null)
            {
                return;
            }

            _backVelocity += Random.Range(0.6f, 1f) * KickBackMetersPerSecond * strength;
            _pitchVelocity += Random.Range(0.6f, 1f) * KickPitchDegreesPerSecond * strength;
            _yawVelocity += Random.Range(-1f, 1f) * KickYawDegreesPerSecond * strength;
            _recoiling = true;
        }

        /// <summary>A damped spring pulls the cannon back to rest; the recoil ends once it has settled.</summary>
        private void StepSpring(float step)
        {
            if (!_recoiling || _pivot == null)
            {
                return;
            }

            _backVelocity += ((-SpringStiffness * _back) - (SpringDamping * _backVelocity)) * step;
            _back += _backVelocity * step;
            _pitchVelocity += ((-SpringStiffness * _pitch) - (SpringDamping * _pitchVelocity)) * step;
            _pitch += _pitchVelocity * step;
            _yawVelocity += ((-SpringStiffness * _yaw) - (SpringDamping * _yawVelocity)) * step;
            _yaw += _yawVelocity * step;
            var settled = Mathf.Abs(_back) < RestMeters && Mathf.Abs(_backVelocity) < RestMetersPerSecond
                && Mathf.Abs(_pitch) < RestDegrees && Mathf.Abs(_pitchVelocity) < RestDegreesPerSecond
                && Mathf.Abs(_yaw) < RestDegrees && Mathf.Abs(_yawVelocity) < RestDegreesPerSecond;
            if (settled)
            {
                _recoiling = false;
                _back = _backVelocity = _pitch = _pitchVelocity = _yaw = _yawVelocity = 0f;
            }

            _pivot.localPosition = new Vector3(0f, 0f, -_back);
            _pivot.localRotation = Quaternion.Euler(-_pitch, _yaw, 0f);
        }

        private Material Mat(ToolRigMaterials materials, Color color, float metallic, float smoothness, Color? emission = null)
        {
            var material = materials.Tinted(color, metallic, smoothness, emission);
            _materials.Add(material);
            return material;
        }

        /// <summary>A translucent URP Lit copy: alpha blended, no depth write, both faces, drawn in the transparent queue; the alpha comes from <paramref name="color"/>.</summary>
        private Material Glass(ToolRigMaterials materials, Color color, Color? emission = null)
        {
            var material = Mat(materials, color, 0f, 0.9f, emission);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        /// <summary>A part drawing <paramref name="mesh"/>, without a collider, on the rig's layer, casting no shadows, listed in <paramref name="renderers"/>.</summary>
        private static MeshRenderer MeshPart(Transform parent, string partName, Mesh mesh, Vector3 position, Vector3 rotation, Vector3 scale, Material material, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var part = new GameObject(partName) { layer = materials.Layer };
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderers.Add(renderer);
            return renderer;
        }

        private static void Release(Object asset)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(asset);
            }
            else
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
