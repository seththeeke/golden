using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The hand broom in the right hand and the dustpan in the left (docs/specs/16-equipment-tiers.md rule 3.5.4). A click sweeps the broom across and down toward the pan; the pan's tray holds a golden mound that grows with each use and empties at the bin.</summary>
    public sealed class BroomRig : ToolRig
    {
        private const float SweepYawDegrees = -35f;
        private const float SweepPitchDegrees = 20f;
        private const float SweepOutSeconds = 0.12f;
        private const float SweepBackSeconds = 0.16f;
        private const float BristleLagDegrees = 14f;
        private const float PanCatchDegrees = 6f;
        private const float GrowthPerUse = 0.15f;
        private const int BristleCount = 13;
        private const float HeadWidth = 0.13f;
        private const float BristleLength = 0.055f;

        private readonly List<Material> _materials = new List<Material>();
        private Transform? _broom;
        private Transform? _bristles;
        private Transform? _pan;
        private Transform? _mound;
        private Quaternion _panRest = Quaternion.identity;
        private bool _sweeping;
        private float _sweepSeconds;
        private float _fill;

        /// <inheritdoc/>
        public override ToolModelKind Kind => ToolModelKind.BROOM;

        /// <inheritdoc/>
        public override bool IsMoving => _sweeping;

        /// <inheritdoc/>
        public override float Fill => _fill;

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var wood = Own(materials.Tinted(new Color(0.55f, 0.36f, 0.2f), 0f, 0.35f));
            var plastic = Own(materials.Tinted(new Color(0.75f, 0.16f, 0.12f), 0f, 0.55f));
            var straw = Own(materials.Tinted(new Color(0.86f, 0.73f, 0.45f), 0f, 0.15f));
            var tin = Own(materials.Tinted(new Color(0.55f, 0.58f, 0.6f), 0.7f, 0.5f));
            var golden = Own(materials.Tinted(new Color(0.85f, 0.64f, 0.25f), 0.1f, 0.3f));

            Root = Node(model, "Broom", Vector3.zero, materials);

            _broom = Node(Root, "BroomPivot", Vector3.zero, materials);
            Part(_broom, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.022f, 0.08f, 0.022f), wood, materials, renderers);
            Part(_broom, "Ferrule", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.145f), new Vector3(90f, 0f, 0f), new Vector3(0.026f, 0.012f, 0.026f), tin, materials, renderers);
            var head = Node(_broom, "Head", new Vector3(0f, -0.01f, 0.17f), materials);
            head.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Part(head, "Block", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(HeadWidth + 0.01f, 0.025f, 0.04f), plastic, materials, renderers);
            _bristles = Node(head, "Bristles", new Vector3(0f, -0.0125f, 0f), materials);
            for (var i = 0; i < BristleCount; i++)
            {
                var x = Mathf.Lerp(-HeadWidth / 2f, HeadWidth / 2f, i / (float)(BristleCount - 1));
                var splay = Mathf.Lerp(-8f, 8f, i / (float)(BristleCount - 1));
                var tuft = Node(_bristles, $"Tuft{i}", new Vector3(x, 0f, 0f), materials);
                tuft.localRotation = Quaternion.Euler(((i % 3) - 1) * 4f, 0f, splay);
                Part(tuft, "Strands", PrimitiveType.Cube, new Vector3(0f, -BristleLength / 2f, 0f), Vector3.zero, new Vector3(0.007f, BristleLength, 0.032f), straw, materials, renderers);
            }

            _pan = Node(Root, "Dustpan", new Vector3(-0.3f, -0.08f, 0.22f), materials);
            _panRest = Quaternion.Euler(8f, 18f, 0f);
            _pan.localRotation = _panRest;
            Part(_pan, "Tray", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.006f, 0.15f), tin, materials, renderers);
            Part(_pan, "Back", PrimitiveType.Cube, new Vector3(0f, 0.03f, -0.075f), Vector3.zero, new Vector3(0.18f, 0.06f, 0.006f), tin, materials, renderers);
            Part(_pan, "SideLeft", PrimitiveType.Cube, new Vector3(-0.09f, 0.018f, -0.01f), new Vector3(-12f, 0f, 0f), new Vector3(0.006f, 0.036f, 0.135f), tin, materials, renderers);
            Part(_pan, "SideRight", PrimitiveType.Cube, new Vector3(0.09f, 0.018f, -0.01f), new Vector3(-12f, 0f, 0f), new Vector3(0.006f, 0.036f, 0.135f), tin, materials, renderers);
            Part(_pan, "Lip", PrimitiveType.Cube, new Vector3(0f, -0.002f, 0.082f), new Vector3(10f, 0f, 0f), new Vector3(0.18f, 0.003f, 0.018f), tin, materials, renderers);
            Part(_pan, "PanHandle", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, -0.13f), new Vector3(70f, 0f, 0f), new Vector3(0.022f, 0.055f, 0.022f), plastic, materials, renderers);
            _mound = Part(_pan, "Mound", PrimitiveType.Sphere, new Vector3(0f, 0.003f, -0.02f), Vector3.zero, Vector3.one, golden, materials, renderers).transform;
            Tip = Node(_pan, "ModelTip", new Vector3(0f, 0.01f, 0.08f), materials);
            SetFill(0f);
            SetSweep(0f);
        }

        /// <inheritdoc/>
        public override void Activated()
        {
            if (!_sweeping)
            {
                _sweeping = true;
                _sweepSeconds = 0f;
            }
        }

        /// <inheritdoc/>
        public override void Used(double collected)
        {
            if (collected > 0)
            {
                SetFill(_fill + (GrowthPerUse * (1f - _fill)));
            }
        }

        /// <inheritdoc/>
        public override void Emptied() => SetFill(0f);

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            if (!_sweeping)
            {
                return;
            }

            _sweepSeconds += deltaSeconds;
            _sweeping = _sweepSeconds < SweepOutSeconds + SweepBackSeconds;
            SetSweep(_sweeping ? SweepFraction(_sweepSeconds) : 0f);
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _sweeping = false;
            _sweepSeconds = 0f;
            SetSweep(0f);
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            foreach (var material in _materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            _materials.Clear();
        }

        /// <summary>0 at rest, 1 at the pan: out fast, back a little slower.</summary>
        private static float SweepFraction(float seconds)
        {
            var t = seconds < SweepOutSeconds ? seconds / SweepOutSeconds : 1f - ((seconds - SweepOutSeconds) / SweepBackSeconds);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        private void SetSweep(float fraction)
        {
            if (_broom != null)
            {
                _broom.localRotation = Quaternion.Euler(SweepPitchDegrees * fraction, SweepYawDegrees * fraction, 0f);
            }

            if (_bristles != null)
            {
                // The bristles trail the stroke: they bend most mid-sweep and straighten at either end.
                var lag = _sweepSeconds < SweepOutSeconds ? 1f : -1f;
                _bristles.localRotation = Quaternion.Euler(0f, BristleLagDegrees * lag * Mathf.Sin(fraction * Mathf.PI), 0f);
            }

            if (_pan != null)
            {
                _pan.localRotation = _panRest * Quaternion.Euler(-PanCatchDegrees * fraction, 0f, 0f);
            }
        }

        private void SetFill(float fill)
        {
            _fill = Mathf.Clamp01(fill);
            if (_mound == null)
            {
                return;
            }

            _mound.gameObject.SetActive(_fill > 0f);
            var spread = 0.5f + (0.5f * _fill);
            _mound.localScale = new Vector3(0.15f * spread, 0.05f * _fill, 0.12f * spread);
        }

        private Material Own(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
