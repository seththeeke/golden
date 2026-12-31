using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The hand vacuum: a compact body with a clear dust cup, a handle and a nozzle (docs/specs/16-equipment-tiers.md rule 3.5.5). While it collects, hair streams into the nozzle, the body jitters, the motor fan spins up and the cup's golden fill rises; the bin empties it.</summary>
    public sealed class HandVacuumRig : ToolRig
    {
        private const float StreamPerSecond = 70f;
        private const float StreamGravity = 6f;
        private const float StreamVortex = 0f;
        private const float JitterMeters = 0.004f;
        private const float FanTopDegreesPerSecond = 2400f;
        private const float FanSpinUpPerSecond = 6f;
        private const float FanSpinDownPerSecond = 1.5f;
        private const float CupHair = 150f;
        private const float CupRadius = 0.028f;
        private const float CupLength = 0.09f;
        private const float CupCenterY = 0.02f;
        private const float CupCenterZ = 0.1f;

        private readonly List<Material> _materials = new List<Material>();
        private Transform? _body;
        private Transform? _fan;
        private Transform? _cupFill;
        private SuctionStream? _stream;
        private float _fanSpeed;
        private float _fanAngle;
        private float _fill;

        /// <inheritdoc/>
        public override ToolModelKind Kind => ToolModelKind.HAND_VACUUM;

        /// <inheritdoc/>
        public override float Fill => _fill;

        /// <inheritdoc/>
        public override int StreamParticleCount => _stream?.ParticleCount ?? 0;

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var shell = Own(materials.Tinted(new Color(0.18f, 0.5f, 0.72f), 0.1f, 0.6f));
            var rubber = Own(materials.Tinted(new Color(0.12f, 0.12f, 0.13f), 0f, 0.25f));
            var steel = Own(materials.Tinted(new Color(0.7f, 0.72f, 0.75f), 0.85f, 0.6f));
            var glass = Own(Transparent(materials.Tinted(new Color(0.8f, 0.9f, 0.95f, 0.28f), 0f, 0.9f)));
            var golden = Own(materials.Tinted(new Color(0.85f, 0.64f, 0.25f), 0.1f, 0.3f));

            Root = Node(model, "HandVacuum", Vector3.zero, materials);
            _body = Node(Root, "Body", Vector3.zero, materials);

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

            _stream = new SuctionStream(Root, materials.Hair, materials.Layer, StreamPerSecond, StreamGravity, StreamVortex, false);
            SetFill(0f);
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

            if (_body != null)
            {
                _body.localPosition = collecting ? Random.insideUnitSphere * JitterMeters : Vector3.zero;
            }

            var tip = Tip;
            if (_stream != null && tip != null)
            {
                _stream.Tick(deltaSeconds, collecting, frame.Sources, tip);
            }
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _fanSpeed = 0f;
            if (_body != null)
            {
                _body.localPosition = Vector3.zero;
            }

            _stream?.Clear();
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            _stream?.Dispose();
            _stream = null;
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
            _cupFill.localScale = new Vector3(radius * 2f, CupLength * 0.46f, radius * 2f);
        }

        private Material Own(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
