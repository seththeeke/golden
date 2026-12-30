using System;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Two placeholder hands and the equipped tool's model in view, with the pinch and push of each use (docs/specs/05-collection-and-equipment.md rules 3.6.1 to 3.6.4 and 3.6.7).</summary>
    public sealed class HeldToolView : MonoBehaviour, IGameRootConsumer
    {
        private const float OpenYawDegrees = 3f;
        private const float ClosedYawDegrees = -2.1f;
        private const float CloseSeconds = 0.05f;
        private const float ClosedSeconds = 0.05f;
        private const float OpenSeconds = 0.08f;
        private const float PushMeters = 0.05f;
        private const float PushSeconds = 0.12f;
        private const float ArmThickness = 0.006f;
        private const float ArmLength = 0.16f;
        private const float FallbackSize = 0.1f;
        private const float StrokeMeters = 0.12f;
        private const float StrokeOutSeconds = 0.15f;
        private const float StrokeBackSeconds = 0.15f;
        private const float StrokeTiltDegrees = 12f;
        private const float DrumRadiusMeters = 0.03f;
        private const float BuildupPerRoll = 0.15f;

        [SerializeField] private ToolVisualCatalog? catalog;
        [SerializeField] private Material? skinMaterial;
        [SerializeField] private Material? toolMaterial;
        [SerializeField] private Material? rollerMaterial;

        private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        private IDisposable? _toolActivated;
        private IDisposable? _equipped;
        private IDisposable? _toolUsed;
        private IDisposable? _deposited;
        private Transform? _model;
        private GameObject? _tweezers;
        private Transform? _armLeft;
        private Transform? _armRight;
        private Transform? _tweezersTip;
        private GameObject? _lintRoller;
        private Transform? _drum;
        private Material? _rollMaterial;
        private GameObject? _fallback;
        private Transform? _fallbackTip;
        private Transform? _tip;
        private ToolModelKind? _shown;
        private bool _rolling;
        private float _rollSeconds;
        private float _drumAngle;
        private float _buildup;
        private float _armYaw = OpenYawDegrees;
        private bool _pinching;
        private float _pinchSeconds;
        private bool _pushing;
        private float _pushSeconds;

        /// <summary>The front end of the shown model, where collected strands arrive.</summary>
        public Transform? ModelTip => _tip;

        /// <summary>True from a tweezers <c>ToolActivated</c> until the arms are open again.</summary>
        public bool IsPinching => _pinching;

        /// <summary>The right tweezers arm's current yaw: 3 open, -2.1 closed.</summary>
        public float ArmYawDegrees => _armYaw;

        /// <summary>True from a lint roller <c>ToolActivated</c> until the stroke is back (rule 3.6.7).</summary>
        public bool IsRolling => _rolling;

        /// <summary>The drum's current turn around its axle, in degrees.</summary>
        public float DrumAngleDegrees => _drumAngle;

        /// <summary>How much hair shows on the roll: 0 clean, 1 golden.</summary>
        public float RollerBuildup => _buildup;

        /// <summary>The model kind shown for the equipped tool, or null for the fallback box.</summary>
        public ToolModelKind? ShownKind => _shown;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            DisposeSubscriptions();
            _toolActivated = session.Events.Subscribe<ToolActivated>(OnToolActivated);
            _equipped = session.Events.Subscribe<EquipmentEquipped>(OnEquipped);
            _toolUsed = session.Events.Subscribe<ToolUsed>(OnToolUsed);
            _deposited = session.Events.Subscribe<HairDeposited>(_ => SetBuildup(0f));
            ShowModel(session.Loadout.Equipped.Id);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(ToolVisualCatalog? catalog, Material? skinMaterial, Material? toolMaterial, Material? rollerMaterial = null)
        {
            this.catalog = catalog;
            this.skinMaterial = skinMaterial;
            this.toolMaterial = toolMaterial;
            this.rollerMaterial = rollerMaterial;
        }

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_model != null)
            {
                return;
            }

            var hands = PrimitiveFactory.Empty("Hands", transform, Vector3.zero);
            Part(hands, "RightHand", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.045f, 0.1f), skinMaterial);
            Part(hands, "RightThumb", PrimitiveType.Cube, new Vector3(-0.045f, 0.015f, 0.03f), new Vector3(0f, -20f, 0f), new Vector3(0.022f, 0.022f, 0.06f), skinMaterial);
            Part(hands, "RightForearm", PrimitiveType.Cylinder, new Vector3(0.01f, -0.06f, -0.17f), new Vector3(65f, 0f, 0f), new Vector3(0.065f, 0.13f, 0.065f), skinMaterial);
            Part(hands, "LeftHand", PrimitiveType.Cube, new Vector3(-0.56f, -0.04f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.045f, 0.1f), skinMaterial);
            Part(hands, "LeftThumb", PrimitiveType.Cube, new Vector3(-0.515f, -0.025f, 0.03f), new Vector3(0f, 20f, 0f), new Vector3(0.022f, 0.022f, 0.06f), skinMaterial);
            Part(hands, "LeftForearm", PrimitiveType.Cylinder, new Vector3(-0.57f, -0.1f, -0.17f), new Vector3(65f, 0f, 0f), new Vector3(0.065f, 0.13f, 0.065f), skinMaterial);

            _model = PrimitiveFactory.Empty("Model", transform, Vector3.zero);

            var tweezers = PrimitiveFactory.Empty("Tweezers", _model, Vector3.zero);
            _tweezers = tweezers.gameObject;
            _armLeft = PrimitiveFactory.Empty("ArmLeft", tweezers, new Vector3(-0.006f, 0.03f, 0.02f));
            _armRight = PrimitiveFactory.Empty("ArmRight", tweezers, new Vector3(0.006f, 0.03f, 0.02f));
            var armSize = new Vector3(ArmThickness, ArmThickness, ArmLength);
            Part(_armLeft, "Blade", PrimitiveType.Cube, new Vector3(0f, 0f, ArmLength / 2f), Vector3.zero, armSize, toolMaterial);
            Part(_armRight, "Blade", PrimitiveType.Cube, new Vector3(0f, 0f, ArmLength / 2f), Vector3.zero, armSize, toolMaterial);
            _tweezersTip = PrimitiveFactory.Empty("ModelTip", tweezers, new Vector3(0f, 0.03f, 0.18f));

            var roller = PrimitiveFactory.Empty("LintRoller", _model, Vector3.zero);
            _lintRoller = roller.gameObject;
            Part(roller, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.06f, 0.03f), toolMaterial);
            Part(roller, "Arm", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.12f), Vector3.zero, new Vector3(0.008f, 0.08f, 0.008f), toolMaterial);
            _drum = PrimitiveFactory.Empty("Drum", roller, new Vector3(0f, 0.08f, 0.15f));
            _rollMaterial = rollerMaterial != null ? new Material(rollerMaterial) : null;
            Part(_drum, "Roll", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.06f, 0.06f), _rollMaterial);

            var fallback = PrimitiveFactory.Empty("Fallback", _model, Vector3.zero);
            _fallback = fallback.gameObject;
            Part(fallback, "Box", PrimitiveType.Cube, Vector3.zero, Vector3.zero, Vector3.one * FallbackSize, toolMaterial);
            _fallbackTip = PrimitiveFactory.Empty("ModelTip", fallback, new Vector3(0f, 0f, FallbackSize / 2f));

            Show(null);
            SetArmYaw(OpenYawDegrees);
            SetBuildup(0f);
            SetRenderersEnabled(enabled);
        }

        private void Part(Transform parent, string partName, PrimitiveType type, Vector3 position, Vector3 rotation, Vector3 scale, Material? material)
        {
            var part = PrimitiveFactory.Create(type, partName, parent, material, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.transform.localScale = scale;
            _renderers.Add(part);
        }

        private void ShowModel(EquipmentId id)
        {
            Show(catalog != null && catalog.TryGetKind(id, out var kind) ? kind : (ToolModelKind?)null);
        }

        private void Show(ToolModelKind? kind)
        {
            if (_tweezers == null || _fallback == null || _lintRoller == null)
            {
                return;
            }

            _shown = kind;
            _tweezers.SetActive(kind == ToolModelKind.TWEEZERS);
            _lintRoller.SetActive(kind == ToolModelKind.LINT_ROLLER);
            _fallback.SetActive(kind == null);
            _tip = kind == ToolModelKind.TWEEZERS ? _tweezersTip : kind == ToolModelKind.LINT_ROLLER ? _drum : _fallbackTip;
            ResetMotion();
        }

        private void OnEquipped(EquipmentEquipped equipped) => ShowModel(equipped.EquipmentId);

        private void OnToolActivated(ToolActivated activated)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_shown == ToolModelKind.LINT_ROLLER)
            {
                if (!_rolling)
                {
                    _rolling = true;
                    _rollSeconds = 0f;
                }

                return;
            }

            _pushing = true;
            _pushSeconds = 0f;
            if (_shown == ToolModelKind.TWEEZERS && !_pinching)
            {
                _pinching = true;
                _pinchSeconds = 0f;
            }
        }

        private void OnToolUsed(ToolUsed used)
        {
            if (_shown == ToolModelKind.LINT_ROLLER)
            {
                SetBuildup(_buildup + (BuildupPerRoll * (1f - _buildup)));
            }
        }

        private void SetBuildup(float buildup)
        {
            _buildup = Mathf.Clamp01(buildup);
            if (_rollMaterial != null)
            {
                _rollMaterial.SetColor("_BaseColor", Color.Lerp(RollerClean, RollerGolden, _buildup));
            }
        }

        private static Color RollerClean => new Color32(0xF4, 0xF1, 0xE8, 0xFF);

        private static Color RollerGolden => new Color32(0xD9, 0xA4, 0x41, 0xFF);

        private void Update()
        {
            var deltaSeconds = Time.deltaTime;
            if (_pinching)
            {
                _pinchSeconds += deltaSeconds;
                _pinching = _pinchSeconds < CloseSeconds + ClosedSeconds + OpenSeconds;
                SetArmYaw(PinchYaw(_pinchSeconds));
            }

            if (_rolling && _lintRoller != null && _drum != null)
            {
                _rollSeconds += deltaSeconds;
                _rolling = _rollSeconds < StrokeOutSeconds + StrokeBackSeconds;
                SetStroke(_rolling ? StrokeFraction(_rollSeconds) : 0f);
            }

            if (_pushing && _model != null)
            {
                _pushSeconds += deltaSeconds;
                _pushing = _pushSeconds < PushSeconds;
                var offset = _pushing ? PushMeters * (1f - Mathf.Abs((2f * _pushSeconds / PushSeconds) - 1f)) : 0f;
                _model.localPosition = new Vector3(0f, 0f, offset);
            }
        }

        /// <summary>The right arm's yaw <paramref name="seconds"/> after a use: close, stay closed, open.</summary>
        private static float PinchYaw(float seconds)
        {
            if (seconds < CloseSeconds)
            {
                return Mathf.Lerp(OpenYawDegrees, ClosedYawDegrees, seconds / CloseSeconds);
            }

            if (seconds < CloseSeconds + ClosedSeconds)
            {
                return ClosedYawDegrees;
            }

            return Mathf.Lerp(ClosedYawDegrees, OpenYawDegrees, (seconds - CloseSeconds - ClosedSeconds) / OpenSeconds);
        }

        /// <summary>0 at rest, 1 at the far end of the stroke, eased out and back.</summary>
        private static float StrokeFraction(float seconds)
        {
            var t = seconds < StrokeOutSeconds ? seconds / StrokeOutSeconds : 1f - ((seconds - StrokeOutSeconds) / StrokeBackSeconds);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        private void SetStroke(float fraction)
        {
            if (_lintRoller == null || _drum == null)
            {
                return;
            }

            var distance = StrokeMeters * fraction;
            _lintRoller.transform.localPosition = new Vector3(0f, 0f, distance);
            _lintRoller.transform.localRotation = Quaternion.Euler(StrokeTiltDegrees * fraction, 0f, 0f);
            _drumAngle = distance / DrumRadiusMeters * Mathf.Rad2Deg;
            _drum.localRotation = Quaternion.Euler(_drumAngle, 0f, 0f);
        }

        private void SetArmYaw(float yaw)
        {
            _armYaw = yaw;
            if (_armLeft != null && _armRight != null)
            {
                _armRight.localRotation = Quaternion.Euler(0f, yaw, 0f);
                _armLeft.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            }
        }

        private void ResetMotion()
        {
            _pinching = false;
            _pushing = false;
            _rolling = false;
            SetArmYaw(OpenYawDegrees);
            SetStroke(0f);
            if (_model != null)
            {
                _model.localPosition = Vector3.zero;
            }
        }

        private void SetRenderersEnabled(bool visible)
        {
            for (var i = 0; i < _renderers.Count; i++)
            {
                _renderers[i].enabled = visible;
            }
        }

        private void OnEnable() => SetRenderersEnabled(true);

        private void OnDisable()
        {
            ResetMotion();
            SetRenderersEnabled(false);
        }

        private void OnDestroy()
        {
            DisposeSubscriptions();
            if (_rollMaterial != null)
            {
                Destroy(_rollMaterial);
            }
        }

        private void DisposeSubscriptions()
        {
            _toolActivated?.Dispose();
            _equipped?.Dispose();
            _toolUsed?.Dispose();
            _deposited?.Dispose();
        }
    }
}
