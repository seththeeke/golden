using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>A black hole's energy (docs/specs/27-tool-art.md section 4.2): a spinning, trailing, crackling body in flight; a shockwave on landing; while active a precessing accretion disk, twin jets, orbiting glints, a pulsing violet light and a pull on loose physics bodies; unstable shaking in its last 1.5 s; and on collapse an implosion, a flash, a double shockwave, a burst of gold coin glints and an explosive push.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class BlackHoleFx
    {
        private const float PullRadiusMeters = 3f;
        private const float PullForce = 6f;
        private const float BlastForce = 9f;
        private const float UnstableSeconds = 1.5f;

        private static readonly Color Violet = new Color(1.8f, 0.5f, 3f);
        private static readonly Color Ember = new Color(3f, 1.2f, 0.3f);
        private static readonly Color Gold = new Color(3f, 2.2f, 0.6f);
        private static readonly Collider[] Nearby = new Collider[32];

        private readonly List<Object> _owned = new List<Object>();
        private readonly Transform _root;
        private readonly Transform _disk;
        private readonly Material _diskMaterial;
        private readonly TrailRenderer _trail;
        private readonly ParticleSystem _sparks;
        private readonly ParticleSystem _rings;
        private readonly ParticleSystem _jets;
        private readonly Light _light;
        private readonly Material _dot;
        private readonly Material _ring;
        private readonly Material _sparkle;
        private readonly int _layer;
        private float _clock;
        private float _diskPhase;
        private float _jetDebt;
        private float _crackle;
        private bool _landed;

        private BlackHoleFx(Transform root, int layer, Material dot, Material ring, Material sparkle, Material streak, Material vortex)
        {
            _root = root;
            _layer = layer;
            _dot = dot;
            _ring = ring;
            _sparkle = sparkle;
            var disk = new GameObject("AccretionDisk") { layer = layer };
            disk.transform.SetParent(root, false);
            var mesh = ToolFx.Disk();
            _owned.Add(mesh);
            disk.AddComponent<MeshFilter>().sharedMesh = mesh;
            var diskRenderer = disk.AddComponent<MeshRenderer>();
            _diskMaterial = Own(new Material(vortex));
            _diskMaterial.SetColor("_ColorA", Ember * 0.6f);
            _diskMaterial.SetColor("_ColorB", Violet * 0.5f);
            _diskMaterial.SetFloat("_Bands", 3f);
            _diskMaterial.SetFloat("_Twist", 4f);
            diskRenderer.sharedMaterial = _diskMaterial;
            diskRenderer.shadowCastingMode = ShadowCastingMode.Off;
            diskRenderer.receiveShadows = false;
            _disk = disk.transform;
            _disk.localScale = Vector3.zero;

            _trail = root.gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.45f;
            _trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.22f, 1f, 0f);
            _trail.sharedMaterial = Own(ToolFx.Tint(streak, Color.white));
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Violet.linear, 0f), new GradientColorKey(Ember.linear, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = gradient;
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;

            _sparks = ToolFx.System("Sparks", root, layer, Own(ToolFx.Tint(sparkle, Color.white)), 300, false, true, true);
            _rings = ToolFx.System("Shockwaves", root, layer, Own(ToolFx.Tint(ring, Color.white)), 12, false, true, false);
            var grow = _rings.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f));
            _jets = ToolFx.System("Jets", root, layer, Own(ToolFx.Tint(streak, Color.white)), 300, true);
            _light = ToolFx.PointLight(root, new Color(0.75f, 0.4f, 1f), 5f);
        }

        /// <summary>The effect, or null when the view has no effect materials.</summary>
        internal static BlackHoleFx? Create(Transform root, int layer, ToolModelSet? set)
        {
            if (set == null)
            {
                return null;
            }

            var dot = set.Fx(FxKind.DOT);
            var ring = set.Fx(FxKind.RING);
            var sparkle = set.Fx(FxKind.SPARKLE);
            var streak = set.Fx(FxKind.STREAK);
            var vortex = set.Fx(FxKind.VORTEX);
            return dot == null || ring == null || sparkle == null || streak == null || vortex == null ? null : new BlackHoleFx(root, layer, dot, ring, sparkle, streak, vortex);
        }

        /// <summary>How far the body is shaken off its place this frame, in meters: it trembles as it nears collapse.</summary>
        internal Vector3 Shake { get; private set; }

        /// <summary>Advances the effect; <paramref name="life"/> is the body's remaining life, or -1 in flight.</summary>
        internal void Tick(float deltaSeconds, bool active, bool collapsing, float diameter, float life)
        {
            _clock += deltaSeconds;
            var position = _root.position;
            if (!active && !collapsing)
            {
                // In flight: crackling sparks shed from the spinning body.
                _crackle += deltaSeconds * 60f;
                while (_crackle >= 1f)
                {
                    _crackle -= 1f;
                    ToolFx.Emit(_sparks, position + (Random.insideUnitSphere * 0.1f), Random.insideUnitSphere * 1.5f, Random.Range(0.03f, 0.06f), Random.value < 0.5f ? Violet : Ember, 0.35f);
                }

                _light.intensity = 2f + Mathf.Sin(_clock * 30f);
                return;
            }

            if (active && !_landed)
            {
                Land(position);
            }

            var unstable = life >= 0f && life < UnstableSeconds ? 1f - (life / UnstableSeconds) : 0f;
            if (collapsing)
            {
                unstable = 1f;
            }

            // The disk: spinning ever faster as it destabilizes, precessing like a top.
            var diskSize = diameter * (collapsing ? 0.9f : 1.25f);
            _disk.localScale = Vector3.Lerp(_disk.localScale, Vector3.one * diskSize, 1f - Mathf.Exp(-8f * deltaSeconds));
            _disk.rotation = Quaternion.Euler(16f + (6f * Mathf.Sin(_clock * 1.7f)), _clock * 40f, 6f * Mathf.Cos(_clock * 1.3f));
            _diskPhase += deltaSeconds * (2.5f + (9f * unstable));
            _diskMaterial.SetFloat("_Phase", _diskPhase);
            _diskMaterial.SetFloat("_Intensity", 0.55f + (0.8f * unstable) + (0.12f * Mathf.Sin(_clock * 11f)));

            var up = _disk.up;
            _jetDebt += deltaSeconds * (70f + (120f * unstable));
            while (_jetDebt >= 1f)
            {
                _jetDebt -= 1f;
                var sign = Random.value < 0.5f ? 1f : -1f;
                var direction = (up * sign) + (Random.insideUnitSphere * 0.08f);
                ToolFx.Emit(_jets, position + (direction * diameter * 0.4f), direction * Random.Range(3f, 5f), Random.Range(0.03f, 0.06f), Color.Lerp(Violet, Color.white * 2.5f, Random.value * 0.4f), 0.35f);
            }

            if (Random.value < deltaSeconds * (10f + (40f * unstable)))
            {
                var orbit = Quaternion.AngleAxis(Random.Range(0f, 360f), up) * Vector3.Cross(up, Vector3.right).normalized;
                ToolFx.Emit(_sparks, position + (orbit * diskSize * 0.5f), Vector3.Cross(up, orbit) * 3f, Random.Range(0.04f, 0.08f), Gold, 0.5f);
            }

            var pulse = 0.5f + (0.5f * Mathf.Sin(_clock * (5f + (25f * unstable))));
            _light.intensity = (3f + (3f * pulse)) * (1f + unstable);
            Shake = unstable > 0f ? Random.insideUnitSphere * 0.03f * unstable * unstable : Vector3.zero;
            Pull(position, PullForce, deltaSeconds);
        }

        /// <summary>The collapse's end: the disk is gone and the energy is released in a detached burst that fades by itself.</summary>
        internal void Detonate()
        {
            var position = _root.position;
            var burst = new GameObject("BlackHoleBurst") { layer = _layer };
            burst.transform.position = position;
            var fade = burst.AddComponent<FxFade>();
            var rings = ToolFx.System("Shockwaves", burst.transform, _layer, fade.Own(ToolFx.Tint(_ring, Color.white)), 4, false, true, false);
            var grow = rings.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.05f, 1f, 1f));
            ToolFx.Emit(rings, position, Vector3.zero, 6f, Violet, 0.55f);
            ToolFx.Emit(rings, position, Vector3.zero, 3.5f, Gold, 0.4f);
            var sparks = ToolFx.System("Coins", burst.transform, _layer, fade.Own(ToolFx.Tint(_sparkle, Color.white)), 200, false, true, true);
            var main = sparks.main;
            main.gravityModifier = 0.6f;
            for (var i = 0; i < 120; i++)
            {
                var direction = Random.onUnitSphere;
                ToolFx.Emit(sparks, position, (direction * Random.Range(2f, 6f)) + (Vector3.up * 2f), Random.Range(0.05f, 0.12f), Random.value < 0.6f ? Gold : Violet, Random.Range(0.6f, 1.2f));
            }

            var glow = ToolFx.System("Flash", burst.transform, _layer, fade.Own(ToolFx.Tint(_dot, Color.white)), 4, false, true, false);
            ToolFx.Emit(glow, position, Vector3.zero, 2.5f, Color.white * 3f, 0.25f);
            var light = ToolFx.PointLight(burst.transform, new Color(1f, 0.8f, 1f), 8f);
            fade.Begin(light, 14f, 1.4f);
            Pull(position, -BlastForce, 1f);
        }

        public void Dispose()
        {
            foreach (var item in _owned)
            {
                if (item != null)
                {
                    Object.Destroy(item);
                }
            }

            _owned.Clear();
        }

        /// <summary>Landing: a shockwave across the floor and a spray of sparks.</summary>
        private void Land(Vector3 position)
        {
            _landed = true;
            _trail.emitting = false;
            ToolFx.Emit(_rings, position, Vector3.zero, 3f, Violet, 0.45f);
            for (var i = 0; i < 40; i++)
            {
                var direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) * 0.5f;
                ToolFx.Emit(_sparks, position, direction * Random.Range(1.5f, 4f), Random.Range(0.04f, 0.09f), Random.value < 0.5f ? Ember : Violet, 0.5f);
            }
        }

        /// <summary>Pulls (or, with a negative force, blasts) every loose rigidbody within reach.</summary>
        private static void Pull(Vector3 position, float force, float deltaSeconds)
        {
            var count = Physics.OverlapSphereNonAlloc(position, PullRadiusMeters, Nearby, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var body = Nearby[i].attachedRigidbody;
                if (body == null || body.isKinematic)
                {
                    continue;
                }

                var toward = position - body.worldCenterOfMass;
                var distance = Mathf.Max(0.3f, toward.magnitude);
                if (force > 0f)
                {
                    body.AddForce(toward.normalized * (force / distance) * deltaSeconds, ForceMode.VelocityChange);
                }
                else
                {
                    body.AddExplosionForce(-force, position, PullRadiusMeters, 0.5f, ForceMode.VelocityChange);
                }
            }
        }

        private Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }
    }

    /// <summary>A detached burst that fades its light and removes itself with its materials.</summary>
    internal sealed class FxFade : MonoBehaviour
    {
        private readonly List<Material> _owned = new List<Material>();
        private Light? _light;
        private float _peak;
        private float _seconds;
        private float _elapsed;

        internal Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }

        internal void Begin(Light light, float peak, float seconds)
        {
            _light = light;
            _peak = peak;
            _seconds = seconds;
            light.intensity = peak;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_light != null)
            {
                var t = Mathf.Clamp01(_elapsed / 0.5f);
                _light.intensity = _peak * (1f - t) * (1f - t);
            }

            if (_elapsed >= _seconds)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            foreach (var material in _owned)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
        }
    }
}
