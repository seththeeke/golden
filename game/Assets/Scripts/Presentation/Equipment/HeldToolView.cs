using System;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The first-person hands and the equipped tool's model in view, with the pinch and push of each use (docs/specs/05-collection-and-equipment.md rules 3.6.1 to 3.6.4, docs/specs/22-art-pipeline.md section 6).</summary>
    public sealed class HeldToolView : MonoBehaviour, IGameRootConsumer
    {
        private const float OpenYawDegrees = 3f;
        private const float ClosedYawDegrees = -2.1f;
        private const float CloseSeconds = 0.05f;
        private const float ClosedSeconds = 0.05f;
        private const float OpenSeconds = 0.08f;
        private const float PushMeters = 0.05f;
        private const float PushSeconds = 0.12f;
        private const float FallbackSize = 0.1f;
        private const float FullBlendShape = 100f;
        private const string LogCategory = "Equipment";
        private const string PinchShape = "Pinch";

        [SerializeField] private ToolVisualCatalog? catalog;
        [SerializeField] private GameObject? handsModel;
        [SerializeField] private GameObject? tweezersModel;
        [SerializeField] private Material? toolMaterial;

        private readonly List<Renderer> _renderers = new List<Renderer>();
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
        private Transform? _rightHand;
        private SkinnedMeshRenderer? _gripSkin;
        private int _pinchShape = -1;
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

        /// <summary>The right hand's <c>Pinch</c> blend shape weight: 0 with the arms open, 100 closed; -1 when the hands model has no such shape.</summary>
        public float PinchWeight => _gripSkin == null || _pinchShape < 0 ? -1f : _gripSkin.GetBlendShapeWeight(_pinchShape);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            if (handsModel == null || tweezersModel == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HeldToolView)} needs handsModel and tweezersModel");
            }

            _toolActivated?.Dispose();
            _equipped?.Dispose();
            _toolActivated = session.Events.Subscribe<ToolActivated>(OnToolActivated);
            _equipped = session.Events.Subscribe<EquipmentEquipped>(OnEquipped);
            ShowModel(session.Loadout.Equipped.Id);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(ToolVisualCatalog? catalog, GameObject? handsModel, GameObject? tweezersModel, Material? toolMaterial)
        {
            this.catalog = catalog;
            this.handsModel = handsModel;
            this.tweezersModel = tweezersModel;
            this.toolMaterial = toolMaterial;
        }

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_model != null)
            {
                return;
            }

            if (handsModel != null)
            {
                var hands = Spawn(handsModel, "Hands", transform);
                _rightHand = hands.Find("RightHand");
                _gripSkin = _rightHand == null ? null : _rightHand.GetComponent<SkinnedMeshRenderer>();
                _pinchShape = _gripSkin == null || _gripSkin.sharedMesh == null ? -1 : _gripSkin.sharedMesh.GetBlendShapeIndex(PinchShape);
            }

            _model = PrimitiveFactory.Empty("Model", transform, Vector3.zero);
            if (tweezersModel != null)
            {
                var tweezers = Spawn(tweezersModel, "Tweezers", _model);
                _tweezers = tweezers.gameObject;
                _armLeft = tweezers.Find("ArmLeft");
                _armRight = tweezers.Find("ArmRight");
                _tweezersTip = tweezers.Find("ModelTip");
            }

            var fallback = PrimitiveFactory.Empty("Fallback", _model, Vector3.zero);
            _fallback = fallback.gameObject;
            _renderers.Add(PrimitiveFactory.Create(PrimitiveType.Cube, "Box", fallback, toolMaterial, false));
            _renderers[_renderers.Count - 1].transform.localScale = Vector3.one * FallbackSize;
            _fallbackTip = PrimitiveFactory.Empty("ModelTip", fallback, new Vector3(0f, 0f, FallbackSize / 2f));

            ShowTweezers(false);
            SetArmYaw(OpenYawDegrees);
            SetRenderersEnabled(enabled);
        }

        /// <summary>An instance of <paramref name="prefab"/> under <paramref name="parent"/> on this object's layer, with its renderers casting no shadows and listed for the presentation toggle.</summary>
        private Transform Spawn(GameObject prefab, string instanceName, Transform parent)
        {
            var instance = Instantiate(prefab, parent, false);
            instance.name = instanceName;
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = gameObject.layer;
            }

            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renderers.Add(renderer);
            }

            return instance.transform;
        }

        private void ShowModel(EquipmentId id)
        {
            ShowTweezers(catalog != null && catalog.TryGetKind(id, out var kind) && kind == ToolModelKind.TWEEZERS);
        }

        private void ShowTweezers(bool tweezers)
        {
            if (_fallback == null)
            {
                return;
            }

            tweezers = tweezers && _tweezers != null;
            _showsTweezers = tweezers;
            if (_tweezers != null)
            {
                _tweezers.SetActive(tweezers);
            }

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
                SetPush(offset);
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

            if (_gripSkin != null && _pinchShape >= 0)
            {
                var closed = Mathf.InverseLerp(OpenYawDegrees, ClosedYawDegrees, yaw);
                _gripSkin.SetBlendShapeWeight(_pinchShape, closed * FullBlendShape);
            }
        }

        /// <summary>Moves the model, and the right hand that holds it, <paramref name="meters"/> forward.</summary>
        private void SetPush(float meters)
        {
            var offset = new Vector3(0f, 0f, meters);
            if (_model != null)
            {
                _model.localPosition = offset;
            }

            if (_rightHand != null)
            {
                _rightHand.localPosition = offset;
            }
        }

        private void ResetMotion()
        {
            _pinching = false;
            _pushing = false;
            SetArmYaw(OpenYawDegrees);
            SetPush(0f);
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
