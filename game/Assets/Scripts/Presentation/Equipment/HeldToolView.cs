using System;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Two placeholder hands and the equipped tool's model in view, with the pinch and push of each use (docs/specs/05-collection-and-equipment.md rules 3.6.1 to 3.6.4).</summary>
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

        [SerializeField] private ToolVisualCatalog? catalog;
        [SerializeField] private Material? skinMaterial;
        [SerializeField] private Material? toolMaterial;

        private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        private IDisposable? _toolActivated;
        private IDisposable? _equipped;
        private Transform? _model;
        private GameObject? _tweezers;
        private Transform? _armLeft;
        private Transform? _armRight;
        private Transform? _tweezersTip;
        private GameObject? _fallback;
        private Transform? _fallbackTip;
        private Transform? _tip;
        private bool _showsTweezers;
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

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _toolActivated?.Dispose();
            _equipped?.Dispose();
            _toolActivated = session.Events.Subscribe<ToolActivated>(OnToolActivated);
            _equipped = session.Events.Subscribe<EquipmentEquipped>(OnEquipped);
            ShowModel(session.Loadout.Equipped.Id);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(ToolVisualCatalog? catalog, Material? skinMaterial, Material? toolMaterial)
        {
            this.catalog = catalog;
            this.skinMaterial = skinMaterial;
            this.toolMaterial = toolMaterial;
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

            var fallback = PrimitiveFactory.Empty("Fallback", _model, Vector3.zero);
            _fallback = fallback.gameObject;
            Part(fallback, "Box", PrimitiveType.Cube, Vector3.zero, Vector3.zero, Vector3.one * FallbackSize, toolMaterial);
            _fallbackTip = PrimitiveFactory.Empty("ModelTip", fallback, new Vector3(0f, 0f, FallbackSize / 2f));

            ShowTweezers(false);
            SetArmYaw(OpenYawDegrees);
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
            ShowTweezers(catalog != null && catalog.TryGetKind(id, out var kind) && kind == ToolModelKind.TWEEZERS);
        }

        private void ShowTweezers(bool tweezers)
        {
            if (_tweezers == null || _fallback == null)
            {
                return;
            }

            _showsTweezers = tweezers;
            _tweezers.SetActive(tweezers);
            _fallback.SetActive(!tweezers);
            _tip = tweezers ? _tweezersTip : _fallbackTip;
            ResetMotion();
        }

        private void OnEquipped(EquipmentEquipped equipped) => ShowModel(equipped.EquipmentId);

        private void OnToolActivated(ToolActivated activated)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            _pushing = true;
            _pushSeconds = 0f;
            if (_showsTweezers && !_pinching)
            {
                _pinching = true;
                _pinchSeconds = 0f;
            }
        }

        private void Update()
        {
            var deltaSeconds = Time.deltaTime;
            if (_pinching)
            {
                _pinchSeconds += deltaSeconds;
                _pinching = _pinchSeconds < CloseSeconds + ClosedSeconds + OpenSeconds;
                SetArmYaw(PinchYaw(_pinchSeconds));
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
            SetArmYaw(OpenYawDegrees);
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
            _toolActivated?.Dispose();
            _equipped?.Dispose();
        }
    }
}
