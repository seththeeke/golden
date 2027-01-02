using Golden.Core.Boss;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// The purple storm cloud around Goldie during <c>RAGE</c> and <c>STORM</c> (docs/specs/27-final-boss.md rules 3.4.2 and 3.4.6): a
    /// translucent column of the cloud's radius, 20 m high, with a swirling column of particles; it forms over the rage and fades in the concession.
    /// </summary>
    public sealed class StormCloudView : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The cloud's height above the arena floor (rule 3.4.6).</summary>
        public const float HeightMeters = 20f;

        private const float FadePerSecond = 0.5f;
        private const float ColumnAlpha = 0.1f;
        private const float ParticleLifetime = 4f;
        private const float ParticleRate = 150f;
        private const float ParticleRise = 4f;
        private const float ParticleSwirl = 0.6f;
        private const float ParticleSizeMin = 3.5f;
        private const float ParticleSizeMax = 7.5f;
        private const int MaxParticles = 900;

        [SerializeField] private Material? columnMaterial;
        [SerializeField] private Material? particleMaterial;
        [SerializeField] private Material? boltMaterial;
        private const int Bolts = 4;
        private const int BoltPoints = 9;
        private readonly LineRenderer?[] _bolts = new LineRenderer?[Bolts];
        private readonly float[] _boltLife = new float[Bolts];
        private readonly float[] _boltNext = new float[Bolts];
        private float _radius = 6f;

        private GameSession? _session;
        private MeshRenderer? _column;
        private ParticleSystem? _particles;
        private MaterialPropertyBlock? _block;
        private float _opacity;

        /// <summary>True while the encounter is in <c>RAGE</c> or <c>STORM</c>.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>The cloud's opacity from 0 to 1, rising while it shows and falling after.</summary>
        public float Opacity => _opacity;

        private static Color CloudColor => new Color32(0x7A, 0x3C, 0xC8, 0xFF);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            var boss = session.Definition.Level.Boss;
            if (boss == null)
            {
                return;
            }

            EnsureBuilt((float)boss.CloudRadiusMeters);
            transform.position = new Vector3(boss.ArenaCenter.X, boss.ArenaCenter.Y, boss.ArenaCenter.Z);
            _opacity = 0f;
            Apply();
        }

        /// <summary>Sets the materials; for tests and the builders.</summary>
        internal void Configure(Material? column, Material? particles)
        {
            columnMaterial = column;
            particleMaterial = particles;
        }

        /// <summary>Sets the lightning's material; for the builders (docs/specs/29-goldie-art.md rule 3.4.3).</summary>
        internal void ConfigureBolts(Material? bolt) => boltMaterial = bolt;

        /// <summary>Bolts lit now, for tests.</summary>
        public int BoltsLit
        {
            get
            {
                var lit = 0;
                foreach (var bolt in _bolts)
                {
                    lit += bolt != null && bolt.enabled ? 1 : 0;
                }

                return lit;
            }
        }

        private void Update()
        {
            if (_session == null || _column == null)
            {
                return;
            }

            var step = _session.Boss.Step;
            IsShowing = step == BossStep.RAGE || step == BossStep.STORM;
            _opacity = Mathf.MoveTowards(_opacity, IsShowing ? 1f : 0f, FadePerSecond * Time.deltaTime);
            Apply();
            Lightning(Time.deltaTime);
        }

        /// <summary>Lightning in the cloud: jagged bolts from its crown down toward Goldie, each for a blink, at random.</summary>
        private void Lightning(float deltaSeconds)
        {
            if (boltMaterial == null)
            {
                return;
            }

            for (var i = 0; i < Bolts; i++)
            {
                var bolt = _bolts[i];
                if (bolt == null)
                {
                    var host = new GameObject("Bolt" + i);
                    host.transform.SetParent(transform, false);
                    bolt = host.AddComponent<LineRenderer>();
                    bolt.sharedMaterial = boltMaterial;
                    bolt.positionCount = BoltPoints;
                    bolt.useWorldSpace = false;
                    bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bolt.receiveShadows = false;
                    bolt.enabled = false;
                    _bolts[i] = bolt;
                    _boltNext[i] = Random.Range(0.2f, 1.2f);
                }

                _boltLife[i] -= deltaSeconds;
                _boltNext[i] -= deltaSeconds;
                if (_opacity > 0.5f && _boltNext[i] <= 0f)
                {
                    _boltLife[i] = Random.Range(0.06f, 0.16f);
                    _boltNext[i] = Random.Range(0.35f, 1.4f);
                    var angle = Random.Range(0f, Mathf.PI * 2f);
                    var top = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (_radius * Random.Range(0.2f, 0.8f)) + (Vector3.up * Random.Range(15f, 19f));
                    var bottom = new Vector3(Random.Range(-1f, 1f), Random.Range(5f, 9f), Random.Range(-1f, 1f)) * 1f;
                    for (var k = 0; k < BoltPoints; k++)
                    {
                        var t = k / (float)(BoltPoints - 1);
                        var jag = k == 0 || k == BoltPoints - 1 ? Vector3.zero : Random.insideUnitSphere * 1.1f;
                        bolt.SetPosition(k, Vector3.Lerp(top, bottom, t) + jag);
                    }

                    var width = Random.Range(0.12f, 0.3f);
                    bolt.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, width * 0.3f));
                    bolt.startColor = new Color(2.2f, 1.6f, 3.2f, 1f);
                    bolt.endColor = new Color(1.4f, 0.8f, 2.6f, 1f);
                }

                bolt.enabled = _boltLife[i] > 0f && _opacity > 0.5f;
            }
        }

        private void Apply()
        {
            if (_column == null || _particles == null || _block == null)
            {
                return;
            }

            _column.enabled = _opacity > 0f;
            var color = CloudColor;
            color.a = ColumnAlpha * _opacity;
            _block.SetColor("_BaseColor", color);
            _column.SetPropertyBlock(_block);
            var emission = _particles.emission;
            emission.enabled = IsShowing;
            if (IsShowing && !_particles.isPlaying)
            {
                _particles.Play();
            }
        }

        private void EnsureBuilt(float radius)
        {
            if (_column != null)
            {
                return;
            }

            _block = new MaterialPropertyBlock();
            _radius = radius;
            _column = PrimitiveFactory.Create(PrimitiveType.Cylinder, "Column", transform, columnMaterial, false);
            _column.transform.localPosition = new Vector3(0f, HeightMeters / 2f, 0f);
            _column.transform.localScale = new Vector3(2f * radius, HeightMeters / 2f, 2f * radius);

            var host = PrimitiveFactory.Empty("Swirl", transform, Vector3.zero);
            host.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _particles = host.gameObject.AddComponent<ParticleSystem>();
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _particles.main;
            main.loop = true;
            main.startLifetime = ParticleLifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(ParticleSizeMin, ParticleSizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.14f, 0.5f, 0.55f), new Color(0.55f, 0.28f, 0.78f, 0.4f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = MaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = _particles.emission;
            emission.rateOverTime = ParticleRate;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.3f;
            var velocity = _particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(ParticleRise);
            velocity.orbitalZ = new ParticleSystem.MinMaxCurve(ParticleSwirl);
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null)
            {
                renderer.sharedMaterial = particleMaterial;
            }
        }
    }
}
