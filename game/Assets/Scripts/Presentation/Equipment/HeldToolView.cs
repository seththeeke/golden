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
    /// <summary>The first-person hands and the equipped tool's model in view, with the pinch, push, roll and swing of each use (docs/specs/05-collection-and-equipment.md rules 3.6.1 to 3.6.4, 3.6.7 and 3.6.9, docs/specs/25-art-pipeline.md section 6).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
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
        private const float StrokeMeters = 0.12f;
        private const float StrokeOutSeconds = 0.15f;
        private const float StrokeBackSeconds = 0.15f;
        private const float StrokeTiltDegrees = 12f;
        private const float DrumRadiusMeters = 0.03f;
        private const float BuildupPerRoll = 0.15f;
        private const float SwingDegrees = 50f;
        private const float SwingDownSeconds = 0.08f;
        private const float SwingBackSeconds = 0.2f;
        private const float FullBlendShape = 100f;
        private const string LogCategory = "Equipment";
        private const string PinchShape = "Pinch";
        private const float SourceRiseMeters = 0.3f;

        [SerializeField] private ToolVisualCatalog? catalog;
        [SerializeField] private GameObject? handsModel;
        [SerializeField] private GameObject? tweezersModel;
        [SerializeField] private Material? toolMaterial;
        [SerializeField] private Material? rollerMaterial;
        [SerializeField] private Material? mjolnirHeadMaterial;
        [SerializeField] private Material? mjolnirGripMaterial;
        [SerializeField] private Material? mjolnirBandMaterial;
        [SerializeField] private Material? hairMaterial;
        [SerializeField] private ToolModelSet? toolModels;

        /// <summary>Which grip hand holds each tool and how it turns on the tool's grip point (docs/specs/27-tool-art.md rule 3.3): the right hand's grip and Euler angles, then the left's, or null to leave the left hand resting.</summary>
        private static readonly Dictionary<ToolModelKind, (string Right, Vector3 RightEuler, string? Left, Vector3 LeftEuler)> HandGrips = new Dictionary<ToolModelKind, (string, Vector3, string?, Vector3)>
        {
            { ToolModelKind.LINT_ROLLER, ("RightWand", new Vector3(-32f, 0f, 0f), null, Vector3.zero) },
            { ToolModelKind.MJOLNIR, ("RightPistol", Vector3.zero, null, Vector3.zero) },
            { ToolModelKind.BROOM, ("RightWand", Vector3.zero, "LeftWand", new Vector3(20f, 0f, 0f)) },
            { ToolModelKind.HAND_VACUUM, ("RightPistol", new Vector3(18f, 0f, 0f), null, Vector3.zero) },
            { ToolModelKind.SHOP_VACUUM, ("RightWand", Vector3.zero, "LeftWand", Vector3.zero) },
            { ToolModelKind.EXPERIMENT_G1, ("RightPistol", new Vector3(-15f, 0f, 0f), null, Vector3.zero) },
            { ToolModelKind.FURIMINATOR, ("RightPistol", new Vector3(12f, 0f, 0f), null, Vector3.zero) },
            { ToolModelKind.PARTICLE_OBLITERATOR, ("RightPistol", new Vector3(12f, 0f, 0f), "LeftPistol", Vector3.zero) },
            { ToolModelKind.POCKET_BLACK_HOLES, ("RightOpen", Vector3.zero, null, Vector3.zero) },
        };

        private const string TriggerShape = "Trigger";

        private readonly Dictionary<string, Transform> _gripHands = new Dictionary<string, Transform>();
        private Transform? _handsRoot;
        private Transform? _heldRight;
        private Transform? _heldLeft;
        private Transform? _lintGrip;
        private Transform? _mjolnirGrip;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private IDisposable? _toolActivated;
        private IDisposable? _equipped;
        private IDisposable? _toolUsed;
        private IDisposable? _deposited;
        private IDisposable? _banked;
        private readonly List<Vector3> _sources = new List<Vector3>();
        private IReadOnlyList<ToolRig> _rigs = Array.Empty<ToolRig>();
        private ToolRig? _shownRig;
        private GameSession? _session;
        private double _lastCollectedHair = -1;
        private Transform? _model;
        private GameObject? _tweezers;
        private Transform? _armLeft;
        private Transform? _armRight;
        private Transform? _tweezersTip;
        private Transform? _rightHand;
        private SkinnedMeshRenderer? _gripSkin;
        private int _pinchShape = -1;
        private GameObject? _lintRoller;
        private bool _rollerModel;
        private Transform? _drum;
        private Material? _rollMaterial;
        private GameObject? _mjolnir;
        private Transform? _mjolnirTip;
        private bool _swinging;
        private float _swingSeconds;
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

        /// <summary>The right hand's <c>Pinch</c> blend shape weight: 0 with the arms open, 100 closed; -1 when the hands model has no such shape.</summary>
        public float PinchWeight => _gripSkin == null || _pinchShape < 0 ? -1f : _gripSkin.GetBlendShapeWeight(_pinchShape);

        /// <summary>True from a lint roller <c>ToolActivated</c> until the stroke is back (rule 3.6.7).</summary>
        public bool IsRolling => _rolling;

        /// <summary>The drum's current turn around its axle, in degrees.</summary>
        public float DrumAngleDegrees => _drumAngle;

        /// <summary>How much hair shows on the roll: 0 clean, 1 golden.</summary>
        public float RollerBuildup => _buildup;

        /// <summary>True from a Mjolnir <c>ToolActivated</c> until the hammer is back at rest (rule 3.6.9).</summary>
        public bool IsSwinging => _swinging;

        /// <summary>The rig shown for the equipped tool, or null for the tweezers, lint roller, Mjolnir and the fallback (docs/specs/16-equipment-tiers.md rule 3.5.1).</summary>
        public ToolRig? ShownRig => _shownRig;

        /// <summary>Every rig the view built.</summary>
        public IReadOnlyList<ToolRig> Rigs => _rigs;

        /// <summary>The model kind shown for the equipped tool, or null for the fallback box.</summary>
        public ToolModelKind? ShownKind => _shown;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            if (handsModel == null || tweezersModel == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HeldToolView)} needs handsModel and tweezersModel");
            }

            DisposeSubscriptions();
            _toolActivated = session.Events.Subscribe<ToolActivated>(OnToolActivated);
            _equipped = session.Events.Subscribe<EquipmentEquipped>(OnEquipped);
            _toolUsed = session.Events.Subscribe<ToolUsed>(OnToolUsed);
            _deposited = session.Events.Subscribe<HairDeposited>(_ => Emptied());
            _banked = session.Events.Subscribe<HairBanked>(_ => _shownRig?.Emptied());
            _session = session;
            ShowModel(session.Loadout.Equipped.Id);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(ToolVisualCatalog? catalog, GameObject? handsModel, GameObject? tweezersModel, Material? toolMaterial, Material? rollerMaterial = null)
        {
            this.catalog = catalog;
            this.handsModel = handsModel;
            this.tweezersModel = tweezersModel;
            this.toolMaterial = toolMaterial;
            this.rollerMaterial = rollerMaterial;
        }

        /// <summary>Sets the hair material the rigs' particles use (docs/specs/16-equipment-tiers.md rule 3.5.2). For tests and Editor tooling.</summary>
        internal void ConfigureRigs(Material? hair)
        {
            hairMaterial = hair;
        }

        /// <summary>Sets the Blender tool models (docs/specs/27-tool-art.md rule 3.1.1). For tests and Editor tooling.</summary>
        internal void ConfigureModels(ToolModelSet? models)
        {
            toolModels = models;
        }

        /// <summary>Sets the Mjolnir materials (rule 3.6.9); a missing one falls back to <c>toolMaterial</c>. For tests and Editor tooling.</summary>
        internal void ConfigureMjolnir(Material? head, Material? grip, Material? bands)
        {
            mjolnirHeadMaterial = head;
            mjolnirGripMaterial = grip;
            mjolnirBandMaterial = bands;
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
                _handsRoot = hands;
                foreach (var grip in new[] { "RightPistol", "RightWand", "LeftWand", "LeftPistol", "RightOpen" })
                {
                    var hand = hands.Find(grip);
                    if (hand != null)
                    {
                        _gripHands[grip] = hand;
                        hand.gameObject.SetActive(false);
                    }
                }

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

            if (toolModels != null && toolModels.TryGet(ToolModelKind.LINT_ROLLER, out var rollerModel))
            {
                // The Blender roller (docs/specs/27-tool-art.md section 4): its drum turns and its sheet takes the buildup color.
                var roller = Spawn(rollerModel, "LintRoller", _model);
                ToolRig.Nest(roller);
                _lintRoller = roller.gameObject;
                _rollerModel = true;
                _lintGrip = PrimitiveFactory.Empty("GripRight", roller, new Vector3(0f, 0.002f, 0.021f));
                _drum = roller.Find("Drum");
                var sheet = _drum == null ? null : _drum.Find("Roll")?.GetComponent<Renderer>();
                if (sheet != null)
                {
                    _rollMaterial = new Material(sheet.sharedMaterial);
                    sheet.sharedMaterial = _rollMaterial;
                }
            }
            else
            {
                var roller = PrimitiveFactory.Empty("LintRoller", _model, Vector3.zero);
                _lintRoller = roller.gameObject;
                Part(roller, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.06f, 0.03f), toolMaterial);
                Part(roller, "Arm", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.12f), Vector3.zero, new Vector3(0.008f, 0.08f, 0.008f), toolMaterial);
                _drum = PrimitiveFactory.Empty("Drum", roller, new Vector3(0f, 0.08f, 0.15f));
                _rollMaterial = rollerMaterial != null ? new Material(rollerMaterial) : null;
                Part(_drum, "Roll", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.06f, 0.06f), _rollMaterial);
            }

            if (toolModels != null && toolModels.TryGet(ToolModelKind.MJOLNIR, out var hammerModel))
            {
                var hammer = PrimitiveFactory.Empty(MjolnirModel.RootName, _model, new Vector3(0f, 0f, 0.06f));
                hammer.localRotation = Quaternion.Euler(MjolnirModel.RestPitchDegrees, 0f, 0f);
                ToolRig.MoveModel(hammerModel, hammer, gameObject.layer, _renderers);
                _mjolnir = hammer.gameObject;
                _mjolnirTip = hammer.Find("Head/ModelTip");
                _mjolnirGrip = PrimitiveFactory.Empty("GripRight", hammer, new Vector3(0f, 0.005f, 0f));
            }
            else
            {
                var hammer = MjolnirModel.Build(
                    _model, mjolnirHeadMaterial ?? toolMaterial, mjolnirGripMaterial ?? toolMaterial, mjolnirBandMaterial ?? toolMaterial, _renderers, out var hammerTip);
                _mjolnir = hammer.gameObject;
                _mjolnirTip = hammerTip;
            }

            var rigMaterials = new ToolRigMaterials(toolMaterial, hairMaterial, gameObject.layer, toolModels);
            _rigs = ToolRigs.CreateAll();
            foreach (var rig in _rigs)
            {
                rig.Build(_model, rigMaterials, _renderers);
            }

            var fallback = PrimitiveFactory.Empty("Fallback", _model, Vector3.zero);
            _fallback = fallback.gameObject;
            Part(fallback, "Box", PrimitiveType.Cube, Vector3.zero, Vector3.zero, Vector3.one * FallbackSize, toolMaterial);
            _fallbackTip = PrimitiveFactory.Empty("ModelTip", fallback, new Vector3(0f, 0f, FallbackSize / 2f));

            Show(null);
            SetArmYaw(OpenYawDegrees);
            SetBuildup(0f);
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
            if (_fallback == null || _lintRoller == null)
            {
                return;
            }

            if (kind == ToolModelKind.TWEEZERS && _tweezers == null)
            {
                kind = null;
            }

            _shown = kind;
            if (_tweezers != null)
            {
                _tweezers.SetActive(kind == ToolModelKind.TWEEZERS);
            }

            _lintRoller.SetActive(kind == ToolModelKind.LINT_ROLLER);
            if (_mjolnir != null)
            {
                _mjolnir.SetActive(kind == ToolModelKind.MJOLNIR);
            }

            _shownRig = null;
            foreach (var rig in _rigs)
            {
                var shown = kind == rig.Kind;
                if (shown)
                {
                    _shownRig = rig;
                }

                if (rig.Root != null)
                {
                    rig.Root.gameObject.SetActive(shown);
                }
            }

            _fallback.SetActive(kind == null);
            _tip = kind switch
            {
                ToolModelKind.TWEEZERS => _tweezersTip,
                ToolModelKind.LINT_ROLLER => _drum,
                ToolModelKind.MJOLNIR => _mjolnirTip,
                null => _fallbackTip,
                _ => _shownRig?.Tip ?? _fallbackTip,
            };
            ResetMotion();
            HoldWithHands(kind);
        }

        /// <summary>Puts the tool's grip hands on its grip points and hides the hands they replace (docs/specs/27-tool-art.md rule 3.3): the hand rides the grip point, so it moves with every sweep, recoil and swing.</summary>
        private void HoldWithHands(ToolModelKind? kind)
        {
            Park(ref _heldRight);
            Park(ref _heldLeft);
            var rightGrip = kind switch
            {
                ToolModelKind.LINT_ROLLER => _lintGrip,
                ToolModelKind.MJOLNIR => _mjolnirGrip,
                _ => _shownRig?.GripRight,
            };
            var holds = kind != null && HandGrips.TryGetValue(kind.Value, out var grips) && rightGrip != null && _gripHands.ContainsKey(grips.Right);
            var right = _rightHand;
            var left = _handsRoot == null ? null : _handsRoot.Find("LeftHand");
            if (right != null)
            {
                right.gameObject.SetActive(!holds);
            }

            if (!holds)
            {
                if (left != null)
                {
                    left.gameObject.SetActive(true);
                }

                return;
            }

            var config = HandGrips[kind!.Value];
            _heldRight = Attach(config.Right, rightGrip!, config.RightEuler);
            var leftGrip = _shownRig?.GripLeft;
            var leftHeld = config.Left != null && leftGrip != null && _gripHands.ContainsKey(config.Left);
            if (left != null)
            {
                left.gameObject.SetActive(!leftHeld);
            }

            if (leftHeld)
            {
                _heldLeft = Attach(config.Left!, leftGrip!, config.LeftEuler);
            }
        }

        private Transform Attach(string grip, Transform point, Vector3 euler)
        {
            var hand = _gripHands[grip];
            hand.SetParent(point, false);
            hand.localPosition = Vector3.zero;
            hand.localRotation = Quaternion.Euler(euler);
            hand.gameObject.SetActive(true);
            return hand;
        }

        /// <summary>Returns a grip hand from its tool to the hands root, hidden.</summary>
        private void Park(ref Transform? hand)
        {
            if (hand == null)
            {
                return;
            }

            hand.gameObject.SetActive(false);
            if (_handsRoot != null)
            {
                hand.SetParent(_handsRoot, false);
            }

            hand = null;
        }

        /// <summary>The held right hand's trigger finger follows the rig's trigger pull.</summary>
        private void PullTrigger()
        {
            if (_heldRight == null)
            {
                return;
            }

            var skin = _heldRight.GetComponent<SkinnedMeshRenderer>();
            var index = skin == null || skin.sharedMesh == null ? -1 : skin.sharedMesh.GetBlendShapeIndex(TriggerShape);
            if (index >= 0)
            {
                skin!.SetBlendShapeWeight(index, FullBlendShape * (_shownRig?.TriggerPull ?? 0f));
            }
        }

        private void OnEquipped(EquipmentEquipped equipped) => ShowModel(equipped.EquipmentId);

        private void OnToolActivated(ToolActivated activated)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            _clickPull = 0.3f;

            if (_shownRig != null)
            {
                _shownRig.Activated();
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

            if (_shown == ToolModelKind.MJOLNIR)
            {
                if (!_swinging)
                {
                    _swinging = true;
                    _swingSeconds = 0f;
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
            _shownRig?.Used(used.CollectedHair);
            if (_shown == ToolModelKind.LINT_ROLLER)
            {
                SetBuildup(_buildup + (BuildupPerRoll * (1f - _buildup)));
            }
        }

        private void Emptied()
        {
            SetBuildup(0f);
            _shownRig?.Emptied();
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
            ReportPull(_session != null && _session.Collection.IsCollecting, deltaSeconds);
            if (_shownRig != null)
            {
                TickRig(deltaSeconds);
                PullTrigger();
            }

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

            if (_swinging)
            {
                _swingSeconds += deltaSeconds;
                _swinging = _swingSeconds < SwingDownSeconds + SwingBackSeconds;
                SetSwing(_swinging ? SwingFraction(_swingSeconds) : 0f);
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

        /// <summary>0 at rest, 1 at the far end of the stroke, eased out and back.</summary>
        private static float StrokeFraction(float seconds)
        {
            var t = seconds < StrokeOutSeconds ? seconds / StrokeOutSeconds : 1f - ((seconds - StrokeOutSeconds) / StrokeBackSeconds);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        /// <summary>0 at rest, 1 at the bottom of the swing: down fast, back slower.</summary>
        private static float SwingFraction(float seconds)
        {
            var t = seconds < SwingDownSeconds ? seconds / SwingDownSeconds : 1f - ((seconds - SwingDownSeconds) / SwingBackSeconds);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        private void SetSwing(float fraction)
        {
            if (_mjolnir != null)
            {
                _mjolnir.transform.localRotation = Quaternion.Euler(MjolnirModel.RestPitchDegrees + (SwingDegrees * fraction), 0f, 0f);
            }
        }

        private void SetStroke(float fraction)
        {
            if (_lintRoller == null || _drum == null)
            {
                return;
            }

            var distance = StrokeMeters * fraction;
            _drumAngle = distance / DrumRadiusMeters * Mathf.Rad2Deg;
            if (_rollerModel)
            {
                // The Blender roller's drum stands upright: it strokes across toward the screen's center and back, leaning into the stroke (docs/specs/27-tool-art.md section 4).
                _lintRoller.transform.localPosition = new Vector3(-distance, 0f, 0.02f * fraction);
                _lintRoller.transform.localRotation = Quaternion.Euler(0f, 0f, StrokeTiltDegrees * fraction);
                _drum.localRotation = Quaternion.Euler(0f, _drumAngle, 0f);
            }
            else
            {
                _lintRoller.transform.localPosition = new Vector3(0f, 0f, distance);
                _lintRoller.transform.localRotation = Quaternion.Euler(StrokeTiltDegrees * fraction, 0f, 0f);
                _drum.localRotation = Quaternion.Euler(_drumAngle, 0f, 0f);
            }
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

        /// <summary>How far each held tool's pull reaches, in meters (docs/specs/28-hair-at-scale.md rule 3.3).</summary>
        private static float PullReach(ToolModelKind? kind) => kind switch
        {
            ToolModelKind.HAND_VACUUM => 1.6f,
            ToolModelKind.SHOP_VACUUM => 2.4f,
            ToolModelKind.EXPERIMENT_G1 => 3f,
            ToolModelKind.FURIMINATOR => 3.6f,
            ToolModelKind.PARTICLE_OBLITERATOR => 4.5f,
            _ => 1.2f,
        };

        private float _clickPull;

        /// <summary>Tells the hair field where the tool pulls this frame: a collecting tool's mouth, or a click's tip for a moment after it.</summary>
        private void ReportPull(bool collecting, float deltaSeconds)
        {
            _clickPull = Mathf.Max(0f, _clickPull - deltaSeconds);
            if (_tip == null)
            {
                return;
            }

            if (collecting)
            {
                Golden.Presentation.Hair.HairField.AddPull(_tip.position, 1f, PullReach(_shown));
            }
            else if (_clickPull > 0f)
            {
                Golden.Presentation.Hair.HairField.AddPull(_tip.position, 0.5f * (_clickPull / 0.3f), 1.2f);
            }
        }

        private void TickRig(float deltaSeconds)
        {
            _sources.Clear();
            var collecting = false;
            if (_session != null)
            {
                var collection = _session.Collection;
                collecting = collection.IsCollecting;
                var zones = collection.LastTouchedZones;
                var level = _session.Definition.Level;
                for (var i = 0; i < zones.Count; i++)
                {
                    if (level.Zones.TryGet(zones[i], out var zone))
                    {
                        var center = zone.Center;
                        _sources.Add(new Vector3(center.X, center.Y + SourceRiseMeters, center.Z));
                    }
                }
            }

            // A hold tool publishes no ToolUsed (docs/specs/05-collection-and-equipment.md rule 3.3), so the rig hears each frame's hair here.
            if (_session != null)
            {
                var total = _session.State.Lifetime.HairCollected;
                if (_lastCollectedHair >= 0 && total > _lastCollectedHair && _session.Loadout.Equipped.Activation == Activation.HOLD)
                {
                    _shownRig!.Used(total - _lastCollectedHair);
                }

                _lastCollectedHair = total;
            }

            var viewCamera = Camera.main != null ? Camera.main.transform : transform.parent;
            _shownRig!.Tick(deltaSeconds, new ToolRigFrame(collecting, _sources, viewCamera));
        }

        private void ResetMotion()
        {
            foreach (var rig in _rigs)
            {
                rig.ResetMotion();
            }

            _pinching = false;
            _pushing = false;
            _rolling = false;
            _swinging = false;
            SetSwing(0f);
            SetArmYaw(OpenYawDegrees);
            SetStroke(0f);
            SetPush(0f);
        }

        private void SetRenderersEnabled(bool visible)
        {
            // Rigs add particle and line renderers after building; take them in too.
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!_renderers.Contains(renderer))
                {
                    _renderers.Add(renderer);
                }
            }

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
            foreach (var rig in _rigs)
            {
                rig.Dispose();
            }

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
            _banked?.Dispose();
        }
    }
}
