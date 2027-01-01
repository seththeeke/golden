using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>How one suction utensil's effects look (docs/specs/27-tool-art.md section 4.1).</summary>
    internal readonly struct SuctionLook
    {
        public SuctionLook(Color mouth, Color far, Color light, float reach, float radius, float streaks, float sparkles, float ringSeconds, float lightIntensity, bool arcs, bool obliterate, bool rainbow)
        {
            Mouth = mouth;
            Far = far;
            Light = light;
            Reach = reach;
            Radius = radius;
            Streaks = streaks;
            Sparkles = sparkles;
            RingSeconds = ringSeconds;
            LightIntensity = lightIntensity;
            Arcs = arcs;
            Obliterate = obliterate;
            Rainbow = rainbow;
        }

        public Color Mouth { get; }

        public Color Far { get; }

        public Color Light { get; }

        public float Reach { get; }

        public float Radius { get; }

        public float Streaks { get; }

        public float Sparkles { get; }

        public float RingSeconds { get; }

        public float LightIntensity { get; }

        public bool Arcs { get; }

        public bool Obliterate { get; }

        public bool Rainbow { get; }

        /// <summary>Each suction utensil's look: brighter, wider and busier up the line.</summary>
        internal static SuctionLook For(ToolModelKind kind) => kind switch
        {
            ToolModelKind.HAND_VACUUM => new SuctionLook(new Color(0.6f, 2.2f, 1.8f), new Color(0.7f, 0.9f, 1.6f), new Color(0.6f, 1f, 0.9f), 1.6f, 0.35f, 70f, 28f, 0.45f, 1.6f, false, false, false),
            ToolModelKind.SHOP_VACUUM => new SuctionLook(new Color(2.4f, 1.9f, 0.5f), new Color(0.7f, 1.2f, 2.2f), new Color(1f, 0.85f, 0.45f), 2.4f, 0.6f, 120f, 45f, 0.36f, 2.2f, false, false, false),
            ToolModelKind.EXPERIMENT_G1 => new SuctionLook(new Color(3f, 1.2f, 0.25f), new Color(0.9f, 2.4f, 0.4f), new Color(1f, 0.55f, 0.2f), 3f, 0.9f, 160f, 70f, 0.3f, 3.2f, true, false, false),
            ToolModelKind.FURIMINATOR => new SuctionLook(new Color(0.4f, 2.6f, 3f), new Color(1.6f, 0.6f, 3f), new Color(0.4f, 0.9f, 1f), 3.6f, 1.2f, 220f, 90f, 0.26f, 3.4f, false, false, true),
            _ => new SuctionLook(new Color(3.2f, 0.6f, 2.8f), new Color(2.6f, 1.8f, 0.4f), new Color(1f, 0.4f, 0.9f), 4.5f, 1.5f, 280f, 110f, 0.2f, 4.2f, true, true, true),
        };
    }

    /// <summary>The impact of a suction utensil while it collects (docs/specs/27-tool-art.md section 4.1): a glowing spiral vortex reaching out to the hair, wind streaks rushing in, twinkling sparkles, rings collapsing into the mouth, a flickering colored light and a burst when the suction starts; the cannons crackle with electric arcs, and the obliterator's hair bursts into motes at the muzzle while gold coin glints fly off toward the bin.</summary>
    internal sealed class SuctionFx
    {
        private const int Arcs = 3;
        private const int ArcPoints = 9;

        private readonly SuctionLook _look;
        private readonly List<Object> _owned = new List<Object>();
        private readonly Transform _funnel;
        private readonly Material _vortex;
        private readonly ParticleSystem _streaks;
        private readonly ParticleSystem _sparkles;
        private readonly ParticleSystem _rings;
        private readonly ParticleSystem? _motes;
        private readonly Transform _root;
        private Light? _light;
        private readonly LineRenderer[] _arcs;
        private float _power;
        private float _phase;
        private float _streakDebt;
        private float _sparkleDebt;
        private float _moteDebt;
        private float _ringTimer;
        private float _arcTimer;
        private float _clock;
        private bool _was;

        private SuctionFx(Transform root, int layer, SuctionLook look, Material dot, Material ring, Material sparkle, Material streak, Material vortex)
        {
            _look = look;
            _root = root;
            var funnel = new GameObject("Vortex") { layer = layer };
            funnel.transform.SetParent(root, false);
            var cone = ToolFx.Cone();
            _owned.Add(cone);
            funnel.AddComponent<MeshFilter>().sharedMesh = cone;
            var coneRenderer = funnel.AddComponent<MeshRenderer>();
            _vortex = Own(new Material(vortex));
            // The vortex stays below white, so its color holds even where bands overlap.
            _vortex.SetColor("_ColorA", look.Mouth * 0.45f);
            _vortex.SetColor("_ColorB", look.Far * 0.4f);
            _vortex.SetFloat("_Bands", look.Rainbow ? 7f : 5f);
            _vortex.SetFloat("_Twist", 3f);
            coneRenderer.sharedMaterial = _vortex;
            coneRenderer.shadowCastingMode = ShadowCastingMode.Off;
            coneRenderer.receiveShadows = false;
            _funnel = funnel.transform;
            _streaks = ToolFx.System("WindStreaks", root, layer, Own(ToolFx.Tint(streak, Color.white)), 600, true);
            _sparkles = ToolFx.System("Sparkles", root, layer, Own(ToolFx.Tint(sparkle, Color.white)), 400, false, true, true);
            _rings = ToolFx.System("PullRings", root, layer, Own(ToolFx.Tint(ring, Color.white)), 40, false, true, true);
            if (look.Obliterate)
            {
                _motes = ToolFx.System("Motes", root, layer, Own(ToolFx.Tint(dot, Color.white)), 500, false, true, true);
            }

            _arcs = new LineRenderer[look.Arcs ? Arcs : 0];
            for (var i = 0; i < _arcs.Length; i++)
            {
                var go = new GameObject($"Arc{i}") { layer = layer };
                go.transform.SetParent(root, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = ArcPoints;
                line.widthMultiplier = 0.008f;
                line.sharedMaterial = Own(ToolFx.Tint(streak, look.Mouth * 1.5f));
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                _arcs[i] = line;
            }

            SetVisible(false);
        }

        /// <summary>Particles alive in the effect's systems, for tests.</summary>
        public int LiveParticles => _streaks.particleCount + _sparkles.particleCount + _rings.particleCount + (_motes != null ? _motes.particleCount : 0);

        /// <summary>The effect for <paramref name="kind"/>, or null when the view has no effect materials.</summary>
        internal static SuctionFx? Create(ToolModelKind kind, Transform root, ToolRigMaterials materials)
        {
            var dot = materials.Fx(FxKind.DOT);
            var ring = materials.Fx(FxKind.RING);
            var sparkle = materials.Fx(FxKind.SPARKLE);
            var streak = materials.Fx(FxKind.STREAK);
            var vortex = materials.Fx(FxKind.VORTEX);
            if (dot == null || ring == null || sparkle == null || streak == null || vortex == null)
            {
                return null;
            }

            return new SuctionFx(root, materials.Layer, SuctionLook.For(kind), dot, ring, sparkle, streak, vortex);
        }

        /// <summary>Advances the effect: it spins up over 0.25 s when collecting starts and dies away over 0.5 s after.</summary>
        public void Tick(float deltaSeconds, bool collecting, IReadOnlyList<Vector3> sources, Transform tip)
        {
            _clock += deltaSeconds;
            _power = Mathf.MoveTowards(_power, collecting ? 1f : 0f, deltaSeconds * (collecting ? 4f : 2f));
            if (collecting && !_was)
            {
                Whoomp(tip);
            }

            _was = collecting;
            var forward = tip.TransformDirection(Vector3.forward);
            var reach = _look.Reach;
            if (sources.Count > 0)
            {
                var centroid = Vector3.zero;
                foreach (var source in sources)
                {
                    centroid += source;
                }

                centroid /= sources.Count;
                var toward = centroid - tip.position;
                if (toward.sqrMagnitude > 0.01f)
                {
                    forward = Vector3.Slerp(forward, toward.normalized, 0.7f);
                    reach = Mathf.Clamp(toward.magnitude * 0.85f, 0.6f, _look.Reach);
                }
            }

            SetVisible(_power > 0.001f);
            if (_power <= 0.001f)
            {
                return;
            }

            // The vortex: a flaring cone from the mouth toward the hair, spinning faster as the suction builds.
            var ease = _power * _power * (3f - (2f * _power));
            _funnel.SetPositionAndRotation(tip.position, Quaternion.LookRotation(forward));
            var width = _look.Radius * 2f * (0.6f + (0.4f * ease));
            _funnel.localScale = new Vector3(width, width, reach * ease);
            _phase += deltaSeconds * (1.5f + (4.5f * ease));
            _vortex.SetFloat("_Phase", _phase);
            _vortex.SetFloat("_Intensity", ease * (0.7f + (0.2f * Mathf.Sin(_clock * 23f))));
            // The light exists only while the effect shines, so the house's lights stay the house's own.
            // It shines out in the vortex, half way to the hair: a light at the mouth, centimeters from the tool and the hands,
            // blew them out to white and flashed as the tool bobbed.
            _light ??= ToolFx.PointLight(_root, _look.Light, 3f);
            _light.range = reach + 1.2f;
            _light.transform.position = tip.position + (forward * Mathf.Max(0.5f, reach * 0.5f * ease));
            _light.intensity = _look.LightIntensity * 0.6f * ease * (0.93f + (0.14f * Mathf.PerlinNoise(_clock * 3f, 0.3f)));

            if (!collecting)
            {
                return;
            }

            var side = Vector3.Cross(forward, Vector3.up).sqrMagnitude > 1e-4f ? Vector3.Cross(forward, Vector3.up).normalized : Vector3.right;
            var up = Vector3.Cross(side, forward);
            _streakDebt += _look.Streaks * deltaSeconds;
            while (_streakDebt >= 1f)
            {
                _streakDebt -= 1f;
                var along = Random.Range(0.3f, 1f);
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var radius = _look.Radius * along * Random.Range(0.4f, 1f);
                var offset = (side * Mathf.Cos(angle)) + (up * Mathf.Sin(angle));
                var start = tip.position + (forward * (reach * along)) + (offset * radius);
                var inward = (tip.position - start).normalized;
                var swirl = Vector3.Cross(forward, offset).normalized;
                var speed = (reach * along) / 0.32f;
                ToolFx.Emit(_streaks, start, (inward * speed) + (swirl * speed * 0.45f), Random.Range(0.012f, 0.026f), Color.Lerp(Color.white, _look.Far * 0.6f, Random.value), 0.32f);
            }

            _sparkleDebt += _look.Sparkles * deltaSeconds;
            while (_sparkleDebt >= 1f)
            {
                _sparkleDebt -= 1f;
                Vector3 start;
                if (sources.Count > 0 && Random.value < 0.6f)
                {
                    start = sources[Random.Range(0, sources.Count)] + (Random.insideUnitSphere * 0.3f);
                }
                else
                {
                    start = tip.position + (forward * (reach * Random.Range(0.2f, 0.9f))) + (Random.insideUnitSphere * _look.Radius * 0.6f);
                }

                var toTip = tip.position - start;
                var life = Random.Range(0.35f, 0.7f);
                var color = _look.Rainbow ? Color.HSVToRGB(Random.value, 0.55f, 1f) * 2.2f : Color.Lerp(_look.Mouth, Color.white * 2f, Random.value * 0.5f);
                ToolFx.Emit(_sparkles, start, (toTip / life) + (Random.insideUnitSphere * 0.4f), Random.Range(0.03f, 0.07f), color, life);
            }

            _ringTimer -= deltaSeconds;
            if (_ringTimer <= 0f)
            {
                _ringTimer = _look.RingSeconds;
                var start = tip.position + (forward * reach * 0.7f);
                ToolFx.Emit(_rings, start, (tip.position - start) / 0.45f, _look.Radius * 1.6f, _look.Mouth * 0.7f, 0.45f);
            }

            if (_motes != null)
            {
                // The obliterator: hair bursts into violet and gold motes at the muzzle, and coin glints fly up and back toward the bin.
                _moteDebt += 240f * deltaSeconds;
                while (_moteDebt >= 1f)
                {
                    _moteDebt -= 1f;
                    var burst = Random.onUnitSphere;
                    var color = Random.value < 0.5f ? new Color(2.6f, 0.5f, 2.4f) : new Color(3f, 2.1f, 0.5f);
                    ToolFx.Emit(_motes, tip.position + (forward * 0.05f) + (burst * 0.02f), (burst * Random.Range(0.4f, 1.4f)) + (Vector3.Cross(forward, burst) * 1.2f), Random.Range(0.012f, 0.03f), color, Random.Range(0.25f, 0.5f));
                }

                if (Random.value < deltaSeconds * 14f)
                {
                    var back = (-forward * 1.5f) + (Vector3.up * 2.2f) + (Random.insideUnitSphere * 0.5f);
                    ToolFx.Emit(_sparkles, tip.position - (forward * 0.15f) + (up * 0.06f), back, 0.06f, new Color(3f, 2.3f, 0.6f), 0.8f);
                }
            }

            TickArcs(deltaSeconds, tip, forward, side, up, reach);
        }

        /// <summary>Hides the effect at once.</summary>
        public void Clear()
        {
            _power = 0f;
            _was = false;
            _streaks.Clear();
            _sparkles.Clear();
            _rings.Clear();
            _motes?.Clear();
            SetVisible(false);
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

        /// <summary>The start of a hold: a big ring snaps into the mouth and a spray of sparkles bursts out and is pulled back in.</summary>
        private void Whoomp(Transform tip)
        {
            var forward = tip.TransformDirection(Vector3.forward);
            ToolFx.Emit(_rings, tip.position + (forward * 0.5f), -forward * 1.6f, _look.Radius * 2.6f, _look.Mouth, 0.3f);
            for (var i = 0; i < 36; i++)
            {
                var direction = (forward + (Random.insideUnitSphere * 0.9f)).normalized;
                var color = _look.Rainbow ? Color.HSVToRGB(Random.value, 0.5f, 1f) * 2.5f : _look.Mouth;
                ToolFx.Emit(_sparkles, tip.position + (forward * 0.04f), direction * Random.Range(0.8f, 2.2f), Random.Range(0.03f, 0.06f), color, Random.Range(0.25f, 0.45f));
            }
        }

        /// <summary>Electric arcs crackle from the muzzle's rim to points down the vortex, re-struck 20 times a second.</summary>
        private void TickArcs(float deltaSeconds, Transform tip, Vector3 forward, Vector3 side, Vector3 up, float reach)
        {
            if (_arcs.Length == 0)
            {
                return;
            }

            _arcTimer -= deltaSeconds;
            if (_arcTimer > 0f)
            {
                return;
            }

            _arcTimer = 0.05f;
            foreach (var arc in _arcs)
            {
                arc.enabled = Random.value < 0.8f;
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var start = tip.position + (((side * Mathf.Cos(angle)) + (up * Mathf.Sin(angle))) * 0.03f);
                var end = tip.position + (forward * reach * Random.Range(0.25f, 0.6f)) + (Random.insideUnitSphere * _look.Radius * 0.4f);
                for (var i = 0; i < ArcPoints; i++)
                {
                    var t = i / (float)(ArcPoints - 1);
                    var jitter = (i == 0 || i == ArcPoints - 1) ? Vector3.zero : Random.insideUnitSphere * 0.035f;
                    arc.SetPosition(i, Vector3.Lerp(start, end, t) + jitter);
                }
            }
        }

        private void SetVisible(bool visible)
        {
            _funnel.gameObject.SetActive(visible);
            if (!visible && _light != null)
            {
                Object.Destroy(_light.gameObject);
                _light = null;
            }
            foreach (var arc in _arcs)
            {
                if (!visible)
                {
                    arc.enabled = false;
                }
            }
        }

        private Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }
    }
}
