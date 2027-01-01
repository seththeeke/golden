using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The shop vacuum's handle, wand and hose (docs/specs/16-equipment-tiers.md rule 3.5.6). The hose is a 16-segment Verlet chain in world space, pinned at the handle's rear and pulled toward a point behind and below the camera, so it sags and swings as the player turns; while collecting, hair streams into the nozzle and the hose shudders.</summary>
    public sealed class ShopVacuumRig : ToolRig
    {
        private const int Segments = 16;
        private const float SegmentMeters = 0.15f;
        private const float HoseWidth = 0.035f;
        private const float StepSeconds = 1f / 90f;
        private const int MaxStepsPerTick = 24;
        private const int ConstraintIterations = 8;
        private const float Gravity = 9.81f;
        private const float Damping = 0.98f;
        private const float EndPull = 0.12f;
        private const float AnchorBehindMeters = 1.2f;
        private const float AnchorBelowMeters = 1.2f;
        private const float ShudderMeters = 0.0035f;
        private const float WandShudderMeters = 0.0015f;
        private const float StreamPerSecond = 200f;
        private const float StreamGravity = 9f;
        private const float StreamVortex = 6f;

        private readonly List<Material> _materials = new List<Material>();
        private readonly Vector3[] _points = new Vector3[Segments + 1];
        private readonly Vector3[] _previous = new Vector3[Segments + 1];
        private Transform? _wand;
        private Transform? _mount;
        private LineRenderer? _hose;
        private HoseTube? _tube;
        private Transform? _brush;
        private float _clock;
        private float _pull;
        private SuctionStream? _stream;
        private SuctionFx? _fx;
        private bool _laid;
        private float _stepDebt;

        /// <inheritdoc/>
        public override ToolModelKind Kind => ToolModelKind.SHOP_VACUUM;

        /// <inheritdoc/>
        public override int StreamParticleCount => _stream?.ParticleCount ?? 0;

        /// <inheritdoc/>
        public override float TriggerPull => _pull;

        /// <summary>The hose's free end, in world space.</summary>
        public Vector3 HoseEnd => _points[Segments];

        /// <summary>How far the hose's lowest point hangs below its pinned end at the handle, in meters.</summary>
        public float HoseSag
        {
            get
            {
                var lowest = _points[0].y;
                for (var i = 1; i <= Segments; i++)
                {
                    lowest = Mathf.Min(lowest, _points[i].y);
                }

                return _points[0].y - lowest;
            }
        }

        /// <inheritdoc/>
        public override void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers)
        {
            Root = Node(model, "ShopVacuum", Vector3.zero, materials);
            var hose = Own(materials.Tinted(new Color(0.2f, 0.2f, 0.22f), 0f, 0.3f));
            if (SpawnModel(Kind, Root, materials, renderers))
            {
                // The Blender wand (docs/specs/27-tool-art.md section 4); its hose is a corrugated tube drawn along the chain.
                HoldPose(Root, Vector3.zero, new Vector3(6f, -10f, 0f));
                _wand = Require(Root, "Wand");
                var head = Require(Root, "Wand/NozzleHead");
                head.localRotation = Quaternion.Euler(10f, 0f, 0f);
                _brush = Require(Root, "Wand/NozzleHead/Brush");
                Tip = Require(Root, "Wand/NozzleHead/ModelTip");
                _mount = Require(Root, "Wand/HoseMount");
                GripRight = Node(_wand, "GripRight", new Vector3(0f, -0.005f, 0.0f), materials);
                GripLeft = Node(_wand, "GripLeft", new Vector3(0f, -0.005f, 0.2f), materials);
                var tubeObject = new GameObject("Hose") { layer = materials.Layer };
                tubeObject.transform.SetParent(Root, false);
                var filter = tubeObject.AddComponent<MeshFilter>();
                var tubeRenderer = tubeObject.AddComponent<MeshRenderer>();
                hose.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.19f));
                hose.SetFloat("_Smoothness", 0.42f);
                tubeRenderer.sharedMaterial = hose;
                tubeRenderer.shadowCastingMode = ShadowCastingMode.Off;
                tubeRenderer.receiveShadows = false;
                renderers.Add(tubeRenderer);
                _tube = new HoseTube(Root, filter);
            }
            else
            {
                BuildPrimitives(hose, materials, renderers);
            }

            _stream = new SuctionStream(Root, materials.Hair, materials.Layer, StreamPerSecond, StreamGravity, StreamVortex, false);
            _fx = SuctionFx.Create(Kind, Root, materials);
        }

        private void BuildPrimitives(Material hose, ToolRigMaterials materials, List<Renderer> renderers)
        {
            var housing = Own(materials.Tinted(new Color(0.85f, 0.62f, 0.12f), 0.05f, 0.45f));
            var rubber = Own(materials.Tinted(new Color(0.13f, 0.13f, 0.14f), 0f, 0.25f));
            var steel = Own(materials.Tinted(new Color(0.72f, 0.74f, 0.77f), 0.85f, 0.6f));

            _wand = Node(Root!, "Wand", Vector3.zero, materials);
            Part(_wand, "Grip", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.034f, 0.07f, 0.034f), housing, materials, renderers);
            Part(_wand, "GripPad", PrimitiveType.Cube, new Vector3(0f, -0.022f, 0f), Vector3.zero, new Vector3(0.026f, 0.012f, 0.09f), rubber, materials, renderers);
            Part(_wand, "Cuff", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, -0.075f), new Vector3(90f, 0f, 0f), new Vector3(0.042f, 0.012f, 0.042f), rubber, materials, renderers);
            Part(_wand, "Tube", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, 0.19f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.12f, 0.03f), steel, materials, renderers);
            Part(_wand, "Collar", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, 0.075f), new Vector3(90f, 0f, 0f), new Vector3(0.038f, 0.008f, 0.038f), rubber, materials, renderers);
            var head = Node(_wand, "NozzleHead", new Vector3(0f, -0.01f, 0.32f), materials);
            head.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Part(head, "Nozzle", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.1f, 0.026f, 0.05f), housing, materials, renderers);
            Part(head, "Mouth", PrimitiveType.Cube, new Vector3(0f, 0f, 0.027f), Vector3.zero, new Vector3(0.104f, 0.02f, 0.006f), rubber, materials, renderers);
            Tip = Node(head, "ModelTip", new Vector3(0f, 0f, 0.035f), materials);
            _mount = Node(_wand, "HoseMount", new Vector3(0f, -0.005f, -0.082f), materials);

            var hoseObject = new GameObject("Hose");
            hoseObject.layer = materials.Layer;
            hoseObject.transform.SetParent(Root, false);
            _hose = hoseObject.AddComponent<LineRenderer>();
            _hose.useWorldSpace = true;
            _hose.positionCount = Segments + 1;
            _hose.widthMultiplier = HoseWidth;
            _hose.numCornerVertices = 3;
            _hose.numCapVertices = 3;
            _hose.alignment = LineAlignment.View;
            _hose.sharedMaterial = hose;
            _hose.shadowCastingMode = ShadowCastingMode.Off;
            _hose.receiveShadows = false;
            _hose.generateLightingData = true;
            renderers.Add(_hose);
        }

        /// <inheritdoc/>
        public override void Tick(float deltaSeconds, in ToolRigFrame frame)
        {
            var root = Root;
            if (_mount == null || root == null)
            {
                return;
            }

            var viewCamera = frame.ViewCamera;
            var view = viewCamera != null ? viewCamera : root;
            var back = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            back = back.sqrMagnitude > 1e-6f ? -back.normalized : -view.forward;
            var anchor = view.position + (back * AnchorBehindMeters) + (Vector3.down * AnchorBelowMeters);
            if (!_laid)
            {
                Lay(_mount.position, anchor);
            }

            var collecting = frame.Collecting;
            _stepDebt = Mathf.Min(_stepDebt + deltaSeconds, StepSeconds * MaxStepsPerTick);
            while (_stepDebt >= StepSeconds)
            {
                _stepDebt -= StepSeconds;
                Step(_mount.position, anchor, collecting);
            }

            if (_wand != null)
            {
                _wand.localPosition = collecting ? Random.insideUnitSphere * WandShudderMeters : Vector3.zero;
            }

            if (_hose != null)
            {
                _hose.SetPositions(_points);
            }

            _tube?.Draw(_points);
            _pull = Mathf.MoveTowards(_pull, collecting ? 1f : 0f, deltaSeconds * 10f);
            _clock += deltaSeconds;
            if (_brush != null)
            {
                // The brush strip flutters in the airflow while sucking.
                _brush.localRotation = Quaternion.Euler(collecting ? 7f * Mathf.Sin(_clock * 47f) * (0.6f + (0.4f * Mathf.Sin(_clock * 5f))) : 0f, 0f, 0f);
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
            _laid = false;
            _stepDebt = 0f;
            if (_wand != null)
            {
                _wand.localPosition = Vector3.zero;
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
            _tube?.Dispose();
            _tube = null;
            foreach (var material in _materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            _materials.Clear();
        }

        /// <summary>Lays the hose at rest on a straight line from the mount toward the anchor; gravity then lets it fall into its sag.</summary>
        private void Lay(Vector3 mount, Vector3 anchor)
        {
            var direction = anchor - mount;
            direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.down;
            for (var i = 0; i <= Segments; i++)
            {
                _points[i] = mount + (direction * (SegmentMeters * i * 0.8f));
                _previous[i] = _points[i];
            }

            _laid = true;
        }

        /// <summary>One Verlet step: integrate with gravity and damping, shudder, pull the free end toward the anchor, then hold each segment at its length with the first point pinned.</summary>
        private void Step(Vector3 mount, Vector3 anchor, bool collecting)
        {
            var gravityStep = Vector3.down * (Gravity * StepSeconds * StepSeconds);
            for (var i = 1; i <= Segments; i++)
            {
                var current = _points[i];
                var velocity = (current - _previous[i]) * Damping;
                if (collecting)
                {
                    velocity += Random.insideUnitSphere * ShudderMeters * (i / (float)Segments);
                }

                _previous[i] = current;
                _points[i] = current + velocity + gravityStep;
            }

            _points[Segments] = Vector3.Lerp(_points[Segments], anchor, EndPull);
            for (var iteration = 0; iteration < ConstraintIterations; iteration++)
            {
                _points[0] = mount;
                for (var i = 0; i < Segments; i++)
                {
                    var delta = _points[i + 1] - _points[i];
                    var length = delta.magnitude;
                    if (length < 1e-6f)
                    {
                        continue;
                    }

                    var correction = delta * ((length - SegmentMeters) / length);
                    if (i == 0)
                    {
                        _points[i + 1] -= correction;
                    }
                    else
                    {
                        _points[i] += correction * 0.5f;
                        _points[i + 1] -= correction * 0.5f;
                    }
                }
            }

            _points[0] = mount;
            _previous[0] = mount;
        }

        private Material Own(Material material)
        {
            _materials.Add(material);
            return material;
        }
    }
}
