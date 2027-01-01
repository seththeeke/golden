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
        private const float ColumnAlpha = 0.35f;
        private const float ParticleLifetime = 4f;
        private const float ParticleRate = 90f;
        private const float ParticleRise = 4f;
        private const float ParticleSwirl = 0.6f;
        private const float ParticleSizeMin = 2f;
        private const float ParticleSizeMax = 4.5f;
        private const int MaxParticles = 500;

        [SerializeField] private Material? columnMaterial;
        [SerializeField] private Material? particleMaterial;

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
            main.startColor = new Color(CloudColor.r, CloudColor.g, CloudColor.b, 0.5f);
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
