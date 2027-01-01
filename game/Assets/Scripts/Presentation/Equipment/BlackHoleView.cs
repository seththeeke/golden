using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Definitions;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.Rendering;
using Numerics = System.Numerics;

namespace Golden.Presentation.Equipment
{
    /// <summary>Draws every thrown black hole: a black sphere with a bright rim, an accretion ring and, while it pulls, golden hair spiraling in (docs/specs/16-equipment-tiers.md rule 3.6.4).</summary>
    public sealed class BlackHoleView : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The built-in Ignore Raycast layer the visuals sit on, so no ray stops at them.</summary>
        public const int VisualLayer = 2;

        /// <summary>A body's diameter in flight.</summary>
        public const float FlyingDiameterMeters = 0.25f;

        /// <summary>A landed body's diameter.</summary>
        public const float ActiveDiameterMeters = 0.7f;

        /// <summary>How long a body takes to grow on landing.</summary>
        public const float GrowSeconds = 0.3f;

        /// <summary>How long a body takes to shrink to nothing on collapse.</summary>
        public const float ShrinkSeconds = 0.4f;

        private const float SourceRiseMeters = 0.3f;
        private const float RimScale = 1.14f;
        private const float RimPulse = 0.03f;
        private const float RimPulsePerSecond = 7f;
        private const float RingRadius = 0.85f;
        private const float RingTiltDegrees = 15f;
        private const float RingFlyingRate = 25f;
        private const float RingActiveRate = 90f;
        private const float RingOrbitMin = 5f;
        private const float RingOrbitMax = 8f;
        private const float RingLifetimeSeconds = 1.2f;
        private const float RingParticleSize = 0.06f;
        private const int RingMaxParticles = 160;
        private const float HairPerSecondPerSource = 45f;
        private const float HairSpawnSpreadMeters = 0.35f;
        private const float HairLifetimeSeconds = 4f;
        private const float HairSizeMeters = 0.025f;
        private const int HairMaxParticles = 600;
        private const float HairInSpeed = 1.2f;
        private const float HairInAcceleration = 6f;
        private const float HairSwirlSpeed = 2.5f;
        private const float HairShrinkStartMeters = 0.6f;
        private const float HairKillMeters = 0.12f;
        private const float HairSpinDegrees = 360f;

        [SerializeField] private Material? toolMaterial;
        [SerializeField] private Material? hairMaterial;
        [SerializeField] private ToolModelSet? effects;

        private readonly Dictionary<int, Visual> _visuals = new Dictionary<int, Visual>();
        private readonly HashSet<int> _present = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<Vector3> _sources = new List<Vector3>();
        private readonly List<Material> _materials = new List<Material>();
        private ParticleSystem.Particle[] _buffer = new ParticleSystem.Particle[HairMaxParticles];
        private GameSession? _session;
        private Material? _coreMaterial;
        private Material? _rimMaterial;
        private Material? _ringMaterial;
        private Mesh? _hairMesh;

        /// <summary>Bodies drawn now, collapsing ones included.</summary>
        public int DrawnBodies => _visuals.Count;

        /// <summary>The drawn diameter of body <paramref name="id"/>, or -1 when it is not drawn.</summary>
        public float DiameterOf(int id) => _visuals.TryGetValue(id, out var visual) ? visual.Diameter : -1f;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Clear();
            _session = session;
        }

        /// <summary>Sets the serialized materials; for tests and Editor tooling.</summary>
        internal void Configure(Material? tool, Material? hair)
        {
            toolMaterial = tool;
            hairMaterial = hair;
        }

        /// <summary>Sets the effect materials (docs/specs/27-tool-art.md section 4.2); for Editor tooling and tests.</summary>
        internal void ConfigureFx(ToolModelSet? set)
        {
            effects = set;
        }

        private void Update()
        {
            if (_session == null)
            {
                return;
            }

            var deltaSeconds = Time.deltaTime;
            var level = _session.Definition.Level;
            _present.Clear();
            var bodies = _session.BlackHoles.Bodies;
            for (var i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                _present.Add(body.Id);
                if (!_visuals.TryGetValue(body.Id, out var visual))
                {
                    visual = Create(body.Id, ToUnity(body.Position));
                    _visuals.Add(body.Id, visual);
                }

                Sources(level, body);
                if (body.State == BlackHoleState.ACTIVE)
                {
                    Golden.Presentation.Hair.HairField.AddPull(ToUnity(body.Position), 1f, 3f);
                }

                visual.Sync(body.State == BlackHoleState.ACTIVE, ToUnity(body.Position), _sources, deltaSeconds, (float)body.LifeRemainingSeconds);
            }

            _gone.Clear();
            foreach (var pair in _visuals)
            {
                var visual = pair.Value;
                if (!_present.Contains(pair.Key))
                {
                    visual.Collapse(deltaSeconds);
                }

                visual.Animate(deltaSeconds, ref _buffer);
                if (visual.Finished)
                {
                    _gone.Add(pair.Key);
                }
            }

            foreach (var id in _gone)
            {
                _visuals[id].Dispose();
                Destroy(_visuals[id].Root);
                _visuals.Remove(id);
            }
        }

        /// <summary>Fills <c>_sources</c> with the tops of the zones <paramref name="body"/> touched last tick.</summary>
        private void Sources(LevelDefinition level, BlackHole body)
        {
            _sources.Clear();
            var zones = body.TouchedZones;
            for (var i = 0; i < zones.Count; i++)
            {
                if (level.Zones.TryGet(zones[i], out var zone))
                {
                    var center = zone.Center;
                    _sources.Add(new Vector3(center.X, center.Y + SourceRiseMeters, center.Z));
                }
            }
        }

        private Visual Create(int id, Vector3 position)
        {
            EnsureMaterials();
            var root = new GameObject($"BlackHole{id}") { layer = VisualLayer };
            root.transform.position = position;
            var sphere = PrimitiveFactory.Empty("Sphere", root.transform, Vector3.zero);
            sphere.localScale = Vector3.one * FlyingDiameterMeters;
            PrimitiveFactory.Create(PrimitiveType.Sphere, "Core", sphere, _coreMaterial, false);
            var rim = PrimitiveFactory.Create(PrimitiveType.Sphere, "Rim", sphere, _rimMaterial, false).transform;
            rim.localScale = Vector3.one * RimScale;
            var ring = Ring(sphere);
            var stream = Stream(root.transform);
            return new Visual(root, sphere, rim, ring, stream, BlackHoleFx.Create(root.transform, root.layer, effects));
        }

        /// <summary>The accretion ring: particles orbiting a tilted circle, scaled with the sphere.</summary>
        private ParticleSystem Ring(Transform sphere)
        {
            var ringObject = PrimitiveFactory.Empty("AccretionRing", sphere, Vector3.zero);
            ringObject.localRotation = Quaternion.Euler(RingTiltDegrees - 90f, 0f, 0f);
            var ring = ringObject.gameObject.AddComponent<ParticleSystem>();
            ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ring.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(RingLifetimeSeconds * 0.7f, RingLifetimeSeconds);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(RingParticleSize * 0.5f, RingParticleSize);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.15f));
            main.maxParticles = RingMaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ring.emission;
            emission.rateOverTime = RingFlyingRate;
            var shape = ring.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = RingRadius;
            shape.radiusThickness = 0.35f;
            var orbit = ring.velocityOverLifetime;
            orbit.enabled = true;
            orbit.space = ParticleSystemSimulationSpace.Local;
            orbit.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            orbit.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            orbit.orbitalZ = new ParticleSystem.MinMaxCurve(RingOrbitMin, RingOrbitMax);
            orbit.radial = new ParticleSystem.MinMaxCurve(-0.25f);
            var fade = ring.sizeOverLifetime;
            fade.enabled = true;
            fade.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = ringObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _ringMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ring.Play();
            return ring;
        }

        /// <summary>The hair stream: world-space hair cubes the view steers into the body each frame.</summary>
        private ParticleSystem Stream(Transform root)
        {
            var streamObject = PrimitiveFactory.Empty("HairStream", root, Vector3.zero);
            var stream = streamObject.gameObject.AddComponent<ParticleSystem>();
            stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = stream.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = HairLifetimeSeconds;
            main.startSpeed = 0f;
            main.startSize = HairSizeMeters;
            main.startRotation3D = true;
            main.maxParticles = HairMaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = stream.emission;
            emission.enabled = false;
            var shape = stream.shape;
            shape.enabled = false;
            var renderer = streamObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = _hairMesh;
            if (hairMaterial != null)
            {
                renderer.sharedMaterial = hairMaterial;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            stream.Play();
            return stream;
        }

        private void EnsureMaterials()
        {
            if (_coreMaterial != null)
            {
                return;
            }

            var materials = new ToolRigMaterials(toolMaterial, hairMaterial, VisualLayer);
            _coreMaterial = materials.Tinted(Color.black, 0f, 0f);
            _coreMaterial.SetFloat("_SpecularHighlights", 0f);
            _coreMaterial.SetFloat("_EnvironmentReflections", 0f);
            _coreMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            _coreMaterial.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            _rimMaterial = materials.Tinted(Color.black, 0f, 0f, new Color(3f, 1.7f, 0.6f));
            _rimMaterial.SetFloat("_Cull", (float)CullMode.Front);
            _rimMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            _ringMaterial = materials.Tinted(new Color(1f, 0.7f, 0.35f), 0f, 0f, new Color(2.4f, 1.2f, 0.35f));
            _ringMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            _materials.Add(_coreMaterial);
            _materials.Add(_rimMaterial);
            _materials.Add(_ringMaterial);
            _hairMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        }

        private void Clear()
        {
            foreach (var visual in _visuals.Values)
            {
                visual.Dispose();
                Destroy(visual.Root);
            }

            _visuals.Clear();
        }

        /// <summary>Removes every body's visuals while presentation is hidden; <c>Update</c> rebuilds them when enabled again (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            Clear();
            foreach (var material in _materials)
            {
                Destroy(material);
            }

            _materials.Clear();
        }

        private static Vector3 ToUnity(Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);

        /// <summary>One body's visuals and their animation.</summary>
        private sealed class Visual
        {
            private readonly Transform _sphere;
            private readonly Transform _rim;
            private readonly ParticleSystem _ring;
            private readonly ParticleSystem _stream;
            private bool _landed;
            private bool _collapsing;
            private float _growElapsed;
            private float _shrinkElapsed;
            private float _shrinkFrom;
            private float _age;
            private float _hairDebt;
            private Vector3 _landFrom;
            private Vector3 _target;
            private readonly BlackHoleFx? _fx;
            private float _life = -1f;
            private bool _detonated;

            internal Visual(GameObject root, Transform sphere, Transform rim, ParticleSystem ring, ParticleSystem stream, BlackHoleFx? fx)
            {
                _fx = fx;
                Root = root;
                _sphere = sphere;
                _rim = rim;
                _ring = ring;
                _stream = stream;
                _target = root.transform.position;
                Diameter = FlyingDiameterMeters;
            }

            /// <summary>The visuals' root, positioned at the body.</summary>
            internal GameObject Root { get; }

            /// <summary>The sphere's current diameter.</summary>
            internal float Diameter { get; private set; }

            /// <summary>True once a collapse has shrunk it to nothing.</summary>
            internal bool Finished => _collapsing && _shrinkElapsed >= ShrinkSeconds;

            /// <summary>Follows the body: its position in flight, a grow and glide to its hover point on landing, and hair from <paramref name="sources"/> while active.</summary>
            internal void Sync(bool active, Vector3 position, List<Vector3> sources, float deltaSeconds, float life)
            {
                _target = position;
                _life = active ? life : -1f;
                if (active && !_landed)
                {
                    _landed = true;
                    _growElapsed = 0f;
                    _landFrom = Root.transform.position;
                    var emission = _ring.emission;
                    emission.rateOverTime = RingActiveRate;
                }

                if (!active)
                {
                    Root.transform.position = position;
                    return;
                }

                _hairDebt += HairPerSecondPerSource * sources.Count * deltaSeconds;
                var count = Mathf.FloorToInt(_hairDebt);
                _hairDebt -= count;
                for (var i = 0; i < count && sources.Count > 0; i++)
                {
                    var source = sources[i % sources.Count];
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = source + (Random.insideUnitSphere * HairSpawnSpreadMeters),
                        velocity = Vector3.zero,
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        angularVelocity3D = Random.onUnitSphere * HairSpinDegrees,
                        startLifetime = HairLifetimeSeconds,
                        startSize = HairSizeMeters * Random.Range(0.7f, 1.3f),
                    };
                    _stream.Emit(emit, 1);
                }
            }

            /// <summary>Releases the effect's meshes and materials.</summary>
            internal void Dispose() => _fx?.Dispose();

            /// <summary>Starts or continues the shrink to nothing.</summary>
            internal void Collapse(float deltaSeconds)
            {
                if (!_collapsing)
                {
                    _collapsing = true;
                    _shrinkFrom = Diameter;
                    _ring.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    return;
                }

                _shrinkElapsed = Mathf.Min(ShrinkSeconds, _shrinkElapsed + deltaSeconds);
            }

            /// <summary>Sets the size, the rim's pulse and the hair's spiral for this frame.</summary>
            internal void Animate(float deltaSeconds, ref ParticleSystem.Particle[] buffer)
            {
                _age += deltaSeconds;
                if (_collapsing)
                {
                    var t = _shrinkElapsed / ShrinkSeconds;
                    Diameter = Mathf.Lerp(_shrinkFrom, 0f, t * t);
                }
                else if (_landed)
                {
                    _growElapsed = Mathf.Min(GrowSeconds, _growElapsed + deltaSeconds);
                    var t = Mathf.SmoothStep(0f, 1f, _growElapsed / GrowSeconds);
                    Diameter = Mathf.Lerp(FlyingDiameterMeters, ActiveDiameterMeters, t);
                    Root.transform.position = Vector3.Lerp(_landFrom, _target, t);
                }

                if (_fx != null)
                {
                    _fx.Tick(deltaSeconds, _landed, _collapsing, Mathf.Max(Diameter, 0.05f), _life);
                    _sphere.localPosition = _fx.Shake;
                    if (_collapsing && !_detonated && _shrinkElapsed >= ShrinkSeconds * 0.9f)
                    {
                        _detonated = true;
                        _fx.Detonate();
                    }
                }

                // In flight the body tumbles; as it destabilizes the rim flickers harder.
                if (!_landed)
                {
                    _sphere.localRotation *= Quaternion.Euler(720f * deltaSeconds, 540f * deltaSeconds, 0f);
                }

                _sphere.localScale = Vector3.one * Diameter;
                var flicker = _life >= 0f && _life < 1.5f ? (1.5f - _life) * 0.06f * Mathf.Sin(_age * 60f) : 0f;
                _rim.localScale = Vector3.one * (RimScale + (RimPulse * Mathf.Sin(_age * RimPulsePerSecond)) + flicker);
                Spiral(deltaSeconds, ref buffer);
            }

            /// <summary>Steers every hair particle into the body along a tightening spiral; it shrinks near the center and dies inside it.</summary>
            private void Spiral(float deltaSeconds, ref ParticleSystem.Particle[] buffer)
            {
                var count = _stream.particleCount;
                if (count == 0)
                {
                    return;
                }

                if (buffer.Length < count)
                {
                    buffer = new ParticleSystem.Particle[count];
                }

                count = _stream.GetParticles(buffer, count);
                var center = Root.transform.position;
                var kill = Mathf.Max(HairKillMeters, Diameter * 0.3f);
                for (var i = 0; i < count; i++)
                {
                    var particle = buffer[i];
                    var offset = center - particle.position;
                    var distance = offset.magnitude;
                    if (distance <= kill || _collapsing)
                    {
                        particle.remainingLifetime = 0f;
                        buffer[i] = particle;
                        continue;
                    }

                    var inward = offset / distance;
                    var swirl = Vector3.Cross(Vector3.up, inward);
                    if (swirl.sqrMagnitude < 1e-4f)
                    {
                        swirl = Vector3.Cross(Vector3.forward, inward);
                    }

                    var age = particle.startLifetime - particle.remainingLifetime;
                    var speed = HairInSpeed + (HairInAcceleration * age);
                    var swirlSpeed = HairSwirlSpeed * Mathf.Clamp01(distance / HairShrinkStartMeters + 0.3f);
                    var velocity = (inward * speed) + (swirl.normalized * swirlSpeed);
                    if (velocity.magnitude * deltaSeconds > distance)
                    {
                        velocity = offset / Mathf.Max(deltaSeconds, 1e-4f);
                    }

                    particle.velocity = velocity;
                    particle.startSize = HairSizeMeters * Mathf.Clamp01(distance / HairShrinkStartMeters);
                    buffer[i] = particle;
                }

                _stream.SetParticles(buffer, count);
            }
        }
    }
}
