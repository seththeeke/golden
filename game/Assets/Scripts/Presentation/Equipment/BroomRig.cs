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

        private const float AnticipationSeconds = 0.035f;
        private const float AnticipationFraction = -0.15f;
        private const float TuftStiffness = 520f;
        private const float TuftDamping = 9f;
        private const float TuftDrive = 0.05f;
        private const float TuftMaxDegrees = 22f;
        private const float PopSeconds = 0.35f;

        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Transform> _tufts = new List<Transform>();
        private readonly List<Quaternion> _tuftRest = new List<Quaternion>();
        private float[] _tuftAngle = System.Array.Empty<float>();
        private float[] _tuftSpeed = System.Array.Empty<float>();
        private float _lastYaw;
        private float _popSeconds = PopSeconds;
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
            Root = Node(model, "Broom", Vector3.zero, materials);
            if (SpawnModel(Kind, Root, materials, renderers))
            {
                // The Blender broom and dustpan (docs/specs/27-tool-art.md section 4): each straw tuft is its own part, so each springs.
                HoldPose(Root, new Vector3(0.02f, 0.07f, 0.02f), new Vector3(-6f, -8f, 0f), 1.45f);
                _broom = Require(Root, "BroomPivot");
                _bristles = Require(Root, "BroomPivot/Head/Bristles");
                _pan = Require(Root, "Dustpan");
                _panRest = Quaternion.Euler(-14f, 22f, 0f);
                _pan.localRotation = _panRest;
                _mound = Require(Root, "Dustpan/Mound");
                Tip = Require(Root, "Dustpan/ModelTip");
                GripRight = Node(_broom, "GripRight", new Vector3(0f, 0f, 0.045f), materials);
                GripLeft = Node(_pan, "GripLeft", new Vector3(0f, 0.052f, -0.135f), materials);
            }
            else
            {
                BuildPrimitives(materials, renderers);
            }

            foreach (Transform tuft in _bristles!)
            {
                _tufts.Add(tuft);
                _tuftRest.Add(tuft.localRotation);
            }

            _tuftAngle = new float[_tufts.Count];
            _tuftSpeed = new float[_tufts.Count];
            SetFill(0f);
            SetSweep(0f);
        }

        private void BuildPrimitives(ToolRigMaterials materials, List<Renderer> renderers)
        {
            var wood = Own(materials.Tinted(new Color(0.55f, 0.36f, 0.2f), 0f, 0.35f));
            var plastic = Own(materials.Tinted(new Color(0.75f, 0.16f, 0.12f), 0f, 0.55f));
            var straw = Own(materials.Tinted(new Color(0.86f, 0.73f, 0.45f), 0f, 0.15f));
            var tin = Own(materials.Tinted(new Color(0.55f, 0.58f, 0.6f), 0.7f, 0.5f));
            var golden = Own(materials.Tinted(new Color(0.85f, 0.64f, 0.25f), 0.1f, 0.3f));

            _broom = Node(Root!, "BroomPivot", Vector3.zero, materials);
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

            _pan = Node(Root!, "Dustpan", new Vector3(-0.3f, -0.08f, 0.22f), materials);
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
                _popSeconds = 0f;
                SetFill(_fill + (GrowthPerUse * (1f - _fill)));
            }
        }

        /// <inheritdoc/>
        public override void Emptied() => SetFill(0f);

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            if (_sweeping)
            {
                _sweepSeconds += deltaSeconds;
                _sweeping = _sweepSeconds < SweepOutSeconds + SweepBackSeconds;
                SetSweep(_sweeping ? SweepFraction(_sweepSeconds) : 0f);
            }

            TickTufts(deltaSeconds);
            if (_popSeconds < PopSeconds)
            {
                _popSeconds += deltaSeconds;
                SetFill(_fill);
            }
        }

        /// <summary>Each tuft is a damped spring driven by the broom's yaw speed, so the straw trails the stroke and flicks back past rest.</summary>
        private void TickTufts(float deltaSeconds)
        {
            if (_broom == null || deltaSeconds <= 0f)
            {
                return;
            }

            var yaw = Mathf.DeltaAngle(0f, _broom.localEulerAngles.y);
            var yawSpeed = (yaw - _lastYaw) / deltaSeconds;
            _lastYaw = yaw;
            for (var i = 0; i < _tufts.Count; i++)
            {
                var share = 0.8f + (0.4f * (((i * 7) % 5) / 4f));
                var target = Mathf.Clamp(-yawSpeed * TuftDrive * share, -TuftMaxDegrees, TuftMaxDegrees);
                _tuftSpeed[i] += ((TuftStiffness * (target - _tuftAngle[i])) - (TuftDamping * _tuftSpeed[i])) * deltaSeconds;
                _tuftAngle[i] += _tuftSpeed[i] * deltaSeconds;
                _tufts[i].localRotation = _tuftRest[i] * Quaternion.Euler(_tuftAngle[i] * 0.35f, _tuftAngle[i], 0f);
            }
        }

        /// <inheritdoc/>
        public override void ResetMotion()
        {
            _sweeping = false;
            _sweepSeconds = 0f;
            SetSweep(0f);
            for (var i = 0; i < _tufts.Count; i++)
            {
                _tuftAngle[i] = 0f;
                _tuftSpeed[i] = 0f;
                _tufts[i].localRotation = _tuftRest[i];
            }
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

        /// <summary>0 at rest, 1 at the pan (docs/specs/27-tool-art.md rule 3.2.1): a short wind-up away from the pan, a fast strike easing out, and a return that overshoots a little and settles exactly at rest.</summary>
        private static float SweepFraction(float seconds)
        {
            if (seconds < AnticipationSeconds)
            {
                return AnticipationFraction * Mathf.SmoothStep(0f, 1f, seconds / AnticipationSeconds);
            }

            if (seconds < SweepOutSeconds)
            {
                var u = (seconds - AnticipationSeconds) / (SweepOutSeconds - AnticipationSeconds);
                var ease = 1f - Mathf.Pow(1f - u, 3f);
                return Mathf.Lerp(AnticipationFraction, 1f, ease);
            }

            var back = Mathf.Clamp01((seconds - SweepOutSeconds) / SweepBackSeconds);
            return 1f - EaseInOutBack(back);
        }

        /// <summary>An ease that overshoots its end by about 10 percent before arriving exactly at 1.</summary>
        private static float EaseInOutBack(float t)
        {
            const float c = 1.2f * 1.525f;
            return t < 0.5f
                ? Mathf.Pow(2f * t, 2f) * (((c + 1f) * 2f * t) - c) / 2f
                : ((Mathf.Pow((2f * t) - 2f, 2f) * (((c + 1f) * ((t * 2f) - 2f)) + c)) + 2f) / 2f;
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
            // A fresh sweep lands on the mound: it pops up and wobbles back to its size.
            var t = Mathf.Min(_popSeconds, PopSeconds);
            var pop = 1f + (0.25f * Mathf.Exp(-t * 14f) * Mathf.Cos(t * 34f));
            _mound.localScale = new Vector3(0.15f * spread / Mathf.Sqrt(pop), 0.05f * _fill * pop, 0.12f * spread / Mathf.Sqrt(pop));
        }

        private Material Own(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
