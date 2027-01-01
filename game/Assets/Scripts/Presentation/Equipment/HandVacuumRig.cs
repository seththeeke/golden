using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The hand vacuum: a compact body with a clear dust cup, a handle and a nozzle (docs/specs/16-equipment-tiers.md rule 3.5.5). While it collects, hair streams into the nozzle, the body jitters, the motor fan spins up and the cup's golden fill rises; the bin empties it.</summary>
    public sealed class HandVacuumRig : ToolRig
    {
        private const float StreamPerSecond = 110f;
        private const float StreamGravity = 6f;
        private const float StreamVortex = 4f;
        private const float JitterMeters = 0.004f;
        private const float FanTopDegreesPerSecond = 2400f;
        private const float FanSpinUpPerSecond = 6f;
        private const float FanSpinDownPerSecond = 1.5f;
        private const float CupHair = 150f;
        private const float CupRadius = 0.028f;
        private const float CupLength = 0.09f;
        private const float CupCenterY = 0.02f;
        private const float CupCenterZ = 0.1f;

        private const float TriggerSqueezeDegrees = -16f;
        private const float KickMeters = 0.007f;
        private static readonly Color BarGlow = new Color(0.35f, 1f, 0.5f);

        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Material> _bars = new List<Material>();
        private Transform? _trigger;
        private bool _fillAlongZ;
        private bool _wasCollecting;
        private float _squeeze;
        private float _kick;
        private float _swirl;
        private float _clock;
        private Transform? _body;
        private Transform? _fan;
        private Transform? _cupFill;
        private SuctionStream? _stream;
        private SuctionFx? _fx;
        private float _fanSpeed;
        private float _fanAngle;
        private float _fill;

        /// <inheritdoc/>
        public override ToolModelKind Kind => ToolModelKind.HAND_VACUUM;

        /// <inheritdoc/>
        public override float Fill => _fill;

        /// <inheritdoc/>
        public override float TriggerPull => _squeeze;

        /// <inheritdoc/>
        public override int StreamParticleCount => _stream?.ParticleCount ?? 0;

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            Root = Node(model, "HandVacuum", Vector3.zero, materials);
            if (SpawnModel(Kind, Root, materials, renderers))
            {
                // The Blender hand vacuum (docs/specs/27-tool-art.md section 4).
                HoldPose(Root, new Vector3(-0.01f, 0.06f, 0.02f), new Vector3(5f, -12f, 0f));
                _body = Require(Root, "Body");
                _fan = Require(Root, "Body/Fan");
                _trigger = Require(Root, "Body/Trigger");
                _cupFill = Require(Root, "Body/CupFill");
                _fillAlongZ = true;
                Tip = Require(Root, "Body/ModelTip");
                GripRight = Node(_body, "GripRight", new Vector3(0f, -0.046f, -0.03f), materials);
                var cup = Own(OwnCopy(Require(Root, "Body/DustCup").GetComponent<Renderer>()));
                cup.SetColor("_BaseColor", new Color(0.85f, 0.93f, 0.97f, 0.22f));
                cup.SetFloat("_Smoothness", 0.92f);
                Transparent(cup);
                for (var i = 0; i < 4; i++)
                {
                    var bar = Own(OwnCopy(Require(Root, $"Body/Bar{i}").GetComponent<Renderer>()));
                    _bars.Add(bar);
                    SetGlow(bar, BarGlow, 0.6f);
                }
            }
            else
            {
                BuildPrimitives(materials, renderers);
            }

            _stream = new SuctionStream(Root, materials.Hair, materials.Layer, StreamPerSecond, StreamGravity, StreamVortex, false);
            _fx = SuctionFx.Create(Kind, Root, materials);
            SetFill(0f);
        }

        private void BuildPrimitives(ToolRigMaterials materials, List<Renderer> renderers)
        {
            var shell = Own(materials.Tinted(new Color(0.18f, 0.5f, 0.72f), 0.1f, 0.6f));
            var rubber = Own(materials.Tinted(new Color(0.12f, 0.12f, 0.13f), 0f, 0.25f));
            var steel = Own(materials.Tinted(new Color(0.7f, 0.72f, 0.75f), 0.85f, 0.6f));
            var glass = Own(Transparent(materials.Tinted(new Color(0.8f, 0.9f, 0.95f, 0.28f), 0f, 0.9f)));
            var golden = Own(materials.Tinted(new Color(0.85f, 0.64f, 0.25f), 0.1f, 0.3f));

            _body = Node(Root!, "Body", Vector3.zero, materials);

            Part(_body, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.025f), new Vector3(-18f, 0f, 0f), new Vector3(0.028f, 0.085f, 0.034f), rubber, materials, renderers);
            Part(_body, "Trigger", PrimitiveType.Cube, new Vector3(0f, -0.012f, 0.0f), new Vector3(-18f, 0f, 0f), new Vector3(0.012f, 0.02f, 0.012f), shell, materials, renderers);
            Part(_body, "Motor", PrimitiveType.Cylinder, new Vector3(0f, CupCenterY, -0.005f), new Vector3(90f, 0f, 0f), new Vector3(0.066f, 0.05f, 0.066f), shell, materials, renderers);
            Part(_body, "Battery", PrimitiveType.Cube, new Vector3(0f, -0.085f, -0.04f), new Vector3(-18f, 0f, 0f), new Vector3(0.04f, 0.022f, 0.06f), shell, materials, renderers);
            Part(_body, "VentRing", PrimitiveType.Cylinder, new Vector3(0f, CupCenterY, -0.056f), new Vector3(90f, 0f, 0f), new Vector3(0.06f, 0.003f, 0.06f), rubber, materials, renderers);
            _fan = Node(_body, "Fan", new Vector3(0f, CupCenterY, -0.06f), materials);
            for (var i = 0; i < 3; i++)
            {
                Part(_fan, $"Blade{i}", PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 0f, i * 60f), new Vector3(0.05f, 0.008f, 0.003f), steel, materials, renderers);
            }

            Part(_fan, "Hub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.014f, 0.003f, 0.014f), shell, materials, renderers);

            Part(_body, "DustCup", PrimitiveType.Cylinder, new Vector3(0f, CupCenterY, CupCenterZ), new Vector3(90f, 0f, 0f), new Vector3(CupRadius * 2f, CupLength / 2f, CupRadius * 2f), glass, materials, renderers);
            _cupFill = Part(_body, "CupFill", PrimitiveType.Cylinder, new Vector3(0f, CupCenterY, CupCenterZ), new Vector3(90f, 0f, 0f), Vector3.one, golden, materials, renderers).transform;
            Part(_body, "CupBand", PrimitiveType.Cylinder, new Vector3(0f, CupCenterY, CupCenterZ - (CupLength / 2f)), new Vector3(90f, 0f, 0f), new Vector3(0.062f, 0.004f, 0.062f), rubber, materials, renderers);

            Part(_body, "Nozzle", PrimitiveType.Cube, new Vector3(0f, 0.012f, 0.175f), new Vector3(8f, 0f, 0f), new Vector3(0.046f, 0.024f, 0.06f), shell, materials, renderers);
            Part(_body, "NozzleMouth", PrimitiveType.Cube, new Vector3(0f, 0.006f, 0.207f), new Vector3(8f, 0f, 0f), new Vector3(0.05f, 0.016f, 0.008f), rubber, materials, renderers);
            Tip = Node(_body, "ModelTip", new Vector3(0f, 0.006f, 0.215f), materials);

        }

        /// <inheritdoc/>
        public override void Used(double collected)
        {
            if (collected > 0)
            {
                SetFill(1f - ((1f - _fill) * Mathf.Exp(-(float)collected / CupHair)));
            }
        }

        /// <inheritdoc/>
        public override void Emptied() => SetFill(0f);

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            var collecting = frame.Collecting;
            var target = collecting ? FanTopDegreesPerSecond : 0f;
            var rate = collecting ? FanSpinUpPerSecond : FanSpinDownPerSecond;
            _fanSpeed = Mathf.Lerp(_fanSpeed, target, 1f - Mathf.Exp(-rate * deltaSeconds));
            _fanAngle = Mathf.Repeat(_fanAngle + (_fanSpeed * deltaSeconds), 360f);
            if (_fan != null)
            {
                _fan.localRotation = Quaternion.Euler(0f, 0f, _fanAngle);
            }

            // The trigger squeezes in fast and lets go a little slower; the start of a hold kicks the body back.
            _squeeze = Mathf.MoveTowards(_squeeze, collecting ? 1f : 0f, deltaSeconds * (collecting ? 14f : 8f));
            if (_trigger != null)
            {
                _trigger.localRotation = Quaternion.Euler(TriggerSqueezeDegrees * _squeeze, 0f, 0f);
            }

            if (collecting && !_wasCollecting)
            {
                _kick = 1f;
            }

            _wasCollecting = collecting;
            _kick *= Mathf.Exp(-9f * deltaSeconds);
            if (_body != null)
            {
                var jitter = collecting ? Random.insideUnitSphere * JitterMeters : Vector3.zero;
                _body.localPosition = jitter + new Vector3(0f, 0.002f * _kick, -KickMeters * _kick);
            }

            // The charge bars chase while the motor runs and sit steady at rest; the fill swirls with the fan.
            _clock += deltaSeconds;
            for (var i = 0; i < _bars.Count; i++)
            {
                var chase = 0.5f + (0.5f * Mathf.Sin((_clock * 9f) - (i * 1.2f)));
                SetGlow(_bars[i], BarGlow, collecting ? 0.5f + (2.5f * chase) : 0.6f);
            }

            _swirl = Mathf.Repeat(_swirl + (_fanSpeed * 0.08f * deltaSeconds), 360f);
            if (_cupFill != null && _fillAlongZ)
            {
                _cupFill.localRotation = Quaternion.Euler(0f, 0f, _swirl);
            }

            var tip = Tip;
            if (_stream != null && tip != null)
            {
                _stream.Tick(deltaSeconds, collecting, frame.Sources, tip);
                _fx?.Tick(deltaSeconds, collecting, frame.Sources, tip);
            }
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _fanSpeed = 0f;
            _squeeze = 0f;
            _kick = 0f;
            _wasCollecting = false;
            if (_body != null)
            {
                _body.localPosition = Vector3.zero;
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
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            _materials.Clear();
        }

        /// <summary>Turns a tinted copy into an alpha-blended URP surface, for the clear cup.</summary>
        private static Material Transparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            return material;
        }

        /// <summary>Sets the cup's fill: a golden core resting on the cup's floor that widens as it fills.</summary>
        private void SetFill(float fill)
        {
            _fill = Mathf.Clamp01(fill);
            if (_cupFill == null)
            {
                return;
            }

            _cupFill.gameObject.SetActive(_fill > 0f);
            var radius = CupRadius * 0.95f * Mathf.Sqrt(_fill);
            _cupFill.localPosition = new Vector3(0f, CupCenterY - (CupRadius * 0.95f) + radius, CupCenterZ);
            _cupFill.localScale = _fillAlongZ ? new Vector3(radius * 2f, radius * 2f, CupLength * 0.46f) : new Vector3(radius * 2f, CupLength * 0.46f, radius * 2f);
        }

        private Material Own(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
