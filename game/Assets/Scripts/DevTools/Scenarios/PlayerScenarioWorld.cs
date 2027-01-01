using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Scenarios;
using Golden.Core.Session;
using Golden.Runtime.Pantry;
using Golden.Runtime.Player;
using Golden.Runtime.Root;
using Golden.Runtime.Stations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Numerics = System.Numerics;

namespace Golden.DevTools.Scenarios
{
    /// <summary>Plays scenario steps in the real game with a virtual keyboard and mouse (docs/specs/11-playground.md rule 3.3.3).</summary>
    public sealed class PlayerScenarioWorld : IScenarioWorld, IDisposable
    {
        private const float ArriveMeters = 0.5f;
        private const float StationApproachMeters = 1.5f;
        private const float StationAimHeight = 1.0f;
        private const float ZoneAimRaise = 0.2f;
        private const float BlockedWalkSeconds = 1f;
        private const int PressFrames = 2;
        private const int UseTimeoutFrames = 30;
        private const double StepLimitSeconds = 30;
        private const string PantryStationId = "pantry";

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Key[] SlotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8,
        };

        private readonly Func<GameRoot?> _findRoot;
        private readonly Keyboard _keyboard;
        private readonly Mouse _mouse;
        private readonly HashSet<Key> _keys = new HashSet<Key>();
        private GameRoot? _root;
        private PlayerMotor? _motor;
        private PlayerLook? _look;
        private ZoneId? _target;
        private bool _mouseDown;
        private Key _pressedKey;

        private UsePhase _use;
        private int _useFrames;
        private double _hairAtPress;

        private Phase _phase;
        private int _phaseFrames;
        private double _phaseSeconds;
        private float _timeScaleBeforeReload = 1f;
        private bool _restoreTime;
        private GameSession? _sessionBeforeReload;

        /// <summary>Adds the virtual keyboard and mouse; <paramref name="findRoot"/> finds the scene's <see cref="GameRoot"/>, also after a reload.</summary>
        public PlayerScenarioWorld(Func<GameRoot?> findRoot)
        {
            _findRoot = findRoot;
            _keyboard = InputSystem.AddDevice<Keyboard>("ScenarioKeyboard");
            _mouse = InputSystem.AddDevice<Mouse>("ScenarioMouse");
        }

        private enum UsePhase
        {
            IDLE,
            PRESSED,
            RELEASED,
        }

        private enum Phase
        {
            IDLE,
            WALKING,
            PRESSING,
            WAITING,
        }

        /// <inheritdoc/>
        public GameSession Session => Root().Session ?? throw new InvalidOperationException("The session has not started.");

        /// <inheritdoc/>
        public Numerics.Vector3 PlayerPosition => ToCore(Motor().transform.position);

        /// <inheritdoc/>
        public void Advance(double deltaSeconds)
        {
            if (_restoreTime)
            {
                _restoreTime = false;
                Time.timeScale = _timeScaleBeforeReload;
            }

            _phaseSeconds += deltaSeconds;
            _phaseFrames++;
            if (_use != UsePhase.IDLE)
            {
                _useFrames++;
                if (_use == UsePhase.PRESSED && _useFrames >= PressFrames)
                {
                    SetMouse(false);
                    _use = UsePhase.RELEASED;
                }
            }
        }

        /// <inheritdoc/>
        public StepStatus NewGame()
        {
            if (_phase == Phase.IDLE)
            {
                _sessionBeforeReload = Root().Session;
                _sessionBeforeReload?.Saves.StartOver();
                Reload();
                return StepStatus.RUNNING;
            }

            return ReloadFinished();
        }

        /// <inheritdoc/>
        public StepStatus WalkTo(Numerics.Vector3 destination) => Walk(ToUnity(destination));

        /// <inheritdoc/>
        public void SetTarget(ZoneId zone)
        {
            ReleaseUse();
            _target = zone;
        }

        /// <inheritdoc/>
        public StepStatus Use()
        {
            switch (_use)
            {
                case UsePhase.IDLE:
                    AimAtTarget();
                    _hairAtPress = Session.State.Lifetime.HairCollected;
                    SetMouse(true);
                    _use = UsePhase.PRESSED;
                    _useFrames = 0;
                    return StepStatus.RUNNING;
                default:
                    if (Session.State.Lifetime.HairCollected > _hairAtPress)
                    {
                        ReleaseUse();
                        return StepStatus.PASSED;
                    }

                    if (_useFrames > UseTimeoutFrames)
                    {
                        ReleaseUse();
                        return StepStatus.FAILED;
                    }

                    return StepStatus.RUNNING;
            }
        }

        /// <inheritdoc/>
        public StepStatus HoldFrame(bool held)
        {
            if (!held)
            {
                SetMouse(false);
                return StepStatus.PASSED;
            }

            AimAtTarget();
            SetMouse(true);
            return StepStatus.PASSED;
        }

        /// <inheritdoc/>
        public StepStatus Interact(string stationId) => PressAtStation(stationId, Key.E);

        /// <inheritdoc/>
        public StepStatus Buy(CatalogItemId item)
        {
            var status = PressAtStation(PantryStationId, Key.E);
            if (status != StepStatus.PASSED)
            {
                return status;
            }

            var panel = UnityEngine.Object.FindAnyObjectByType<PantryPanel>();
            if (panel == null || !panel.IsOpen)
            {
                return StepStatus.FAILED;
            }

            var level = Session.Market.Level(item);
            panel.ClickBuy(item);
            panel.Close();
            return Session.Market.Level(item) > level ? StepStatus.PASSED : StepStatus.FAILED;
        }

        /// <inheritdoc/>
        public StepStatus Equip(EquipmentId equipment)
        {
            var loadout = Session.Loadout;
            if (loadout.Equipped.Id == equipment)
            {
                return EndPhase(StepStatus.PASSED);
            }

            if (_phase == Phase.IDLE)
            {
                var slot = -1;
                var owned = loadout.OwnedInTierOrder;
                for (var i = 0; i < owned.Count && i < SlotKeys.Length; i++)
                {
                    if (owned[i].Id == equipment)
                    {
                        slot = i;
                    }
                }

                if (slot < 0)
                {
                    return StepStatus.FAILED;
                }

                SetKey(SlotKeys[slot], true);
                StartPhase(Phase.PRESSING);
                _pressedKey = SlotKeys[slot];
                return StepStatus.RUNNING;
            }

            if (_phaseFrames >= PressFrames)
            {
                SetKey(_pressedKey, false);
            }

            return _phaseFrames > UseTimeoutFrames ? EndPhase(StepStatus.FAILED) : StepStatus.RUNNING;
        }

        /// <inheritdoc/>
        public StepStatus SaveAndReload()
        {
            if (_phase == Phase.IDLE)
            {
                // Time stands still across the reload, so the reloaded state matches the save to the last second of playtime.
                _timeScaleBeforeReload = Time.timeScale;
                Time.timeScale = 0f;
                _sessionBeforeReload = Root().Session;
                _sessionBeforeReload?.Saves.SaveNow(SaveTrigger.MANUAL);
                Reload();
                return StepStatus.RUNNING;
            }

            var status = ReloadFinished();
            if (status != StepStatus.RUNNING)
            {
                _restoreTime = true;
            }

            return status;
        }

        /// <inheritdoc/>
        public StepStatus CheckBlocked(ZoneId zone, bool blocked, out string detail)
        {
            detail = string.Empty;
            var hair = Session.Hair;
            if (hair.IsBlocking(zone) != blocked)
            {
                detail = $"{zone} {(blocked ? "does not block" : "blocks")}";
                return EndPhase(StepStatus.FAILED);
            }

            if (!blocked)
            {
                return EndPhase(StepStatus.PASSED);
            }

            var definition = Session.Definition.Level.Zones[zone];
            var center = ToUnity(definition.Center);
            if (_phase == Phase.IDLE)
            {
                StartPhase(Phase.WALKING);
            }

            AimFlat(center);
            SetKey(Key.W, true);
            if (Flat(Motor().transform.position - center).magnitude < definition.RadiusMeters)
            {
                SetKey(Key.W, false);
                detail = $"the player walked into {zone}";
                return EndPhase(StepStatus.FAILED);
            }

            if (_phaseSeconds < BlockedWalkSeconds)
            {
                return StepStatus.RUNNING;
            }

            SetKey(Key.W, false);
            return EndPhase(StepStatus.PASSED);
        }

        /// <inheritdoc/>
        public Numerics.Vector3 StationPosition(string stationId) => ToCore(Station(stationId).position);

        /// <summary>Releases every key and button and removes the virtual devices.</summary>
        public void Dispose()
        {
            _keys.Clear();
            SetMouse(false);
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
        }

        private GameRoot Root()
        {
            if (_root == null)
            {
                _root = _findRoot() ?? throw new InvalidOperationException("The scene has no GameRoot.");
                _motor = null;
                _look = null;
            }

            return _root;
        }

        private PlayerMotor Motor()
        {
            if (_motor == null)
            {
                _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>() ?? throw new InvalidOperationException("The scene has no player.");
            }

            return _motor;
        }

        private PlayerLook Look()
        {
            if (_look == null)
            {
                _look = Motor().GetComponent<PlayerLook>();
            }

            return _look;
        }

        private Transform Station(string stationId)
        {
            foreach (var bin in UnityEngine.Object.FindObjectsByType<GarbageBinStation>(FindObjectsInactive.Exclude))
            {
                if (bin.StationId == stationId)
                {
                    return bin.transform;
                }
            }

            foreach (var pantry in UnityEngine.Object.FindObjectsByType<PantryStation>(FindObjectsInactive.Exclude))
            {
                if (pantry.StationId == stationId)
                {
                    return pantry.transform;
                }
            }

            throw new InvalidOperationException($"The scene has no station {stationId}.");
        }

        /// <summary>Walks to the point 1.5 m from the station toward the player, aims at its center at 1.0 m, and taps <paramref name="key"/>.</summary>
        private StepStatus PressAtStation(string stationId, Key key)
        {
            var station = Station(stationId).position;
            switch (_phase)
            {
                case Phase.IDLE:
                case Phase.WALKING:
                    var away = Flat(Motor().transform.position - station);
                    var approach = station + (away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.back) * StationApproachMeters;
                    if (_phase == Phase.IDLE)
                    {
                        StartPhase(Phase.WALKING);
                    }

                    if (Walk(approach) != StepStatus.PASSED)
                    {
                        return _phaseSeconds > StepLimitSeconds ? EndPhase(StepStatus.FAILED) : StepStatus.RUNNING;
                    }

                    AimAt(station + Vector3.up * StationAimHeight);
                    SetKey(key, true);
                    _pressedKey = key;
                    StartPhase(Phase.PRESSING);
                    return StepStatus.RUNNING;
                case Phase.PRESSING:
                    AimAt(station + Vector3.up * StationAimHeight);
                    if (_phaseFrames >= PressFrames)
                    {
                        SetKey(key, false);
                        StartPhase(Phase.WAITING);
                    }

                    return StepStatus.RUNNING;
                default:
                    return _phaseFrames >= PressFrames ? EndPhase(StepStatus.PASSED) : StepStatus.RUNNING;
            }
        }

        private StepStatus Walk(Vector3 destination)
        {
            // A step that ends mid-click, such as collectUntilFull filling the bag, leaves no stale press for the next click.
            ReleaseUse();
            var offset = Flat(destination - Motor().transform.position);
            if (offset.magnitude <= ArriveMeters)
            {
                SetKey(Key.W, false);
                return StepStatus.PASSED;
            }

            AimFlat(destination);
            SetKey(Key.W, true);
            return StepStatus.RUNNING;
        }

        private void Reload()
        {
            ReleaseAll();
            StartPhase(Phase.WAITING);
            _root = null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private StepStatus ReloadFinished()
        {
            var root = _findRoot();
            if (root == null || root.Session == null || root.Session == _sessionBeforeReload)
            {
                return StepStatus.RUNNING;
            }

            _root = root;
            _motor = null;
            _look = null;
            _sessionBeforeReload = null;
            return EndPhase(StepStatus.PASSED);
        }

        /// <summary>The zone's aim point: its center moved toward the player by half its radius and raised 0.2 m.</summary>
        private void AimAtTarget()
        {
            if (_target is not { } zone)
            {
                return;
            }

            var definition = Session.Definition.Level.Zones[zone];
            var center = ToUnity(definition.Center);
            var toward = Flat(Motor().transform.position - center);
            var point = center + (toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.zero) * ((float)definition.RadiusMeters * 0.5f);
            AimAt(point + Vector3.up * ZoneAimRaise);
        }

        private void AimAt(Vector3 point)
        {
            var eye = Look().ViewCamera.transform.position;
            var direction = point - eye;
            var flat = Flat(direction);
            var yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            var pitch = -Mathf.Atan2(direction.y, flat.magnitude) * Mathf.Rad2Deg;
            Look().SetAim(yaw, pitch);
        }

        private void AimFlat(Vector3 point)
        {
            var flat = Flat(point - Motor().transform.position);
            if (flat.sqrMagnitude > 1e-6f)
            {
                Look().SetAim(Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 0f);
            }
        }

        private void StartPhase(Phase phase)
        {
            _phase = phase;
            _phaseFrames = 0;
            _phaseSeconds = 0;
        }

        private StepStatus EndPhase(StepStatus status)
        {
            StartPhase(Phase.IDLE);
            return status;
        }

        private void ReleaseUse()
        {
            SetMouse(false);
            _use = UsePhase.IDLE;
        }

        private void ReleaseAll()
        {
            _keys.Clear();
            QueueKeyboard();
            SetMouse(false);
            _use = UsePhase.IDLE;
        }

        private void SetKey(Key key, bool down)
        {
            if (down ? _keys.Add(key) : _keys.Remove(key))
            {
                QueueKeyboard();
            }
        }

        private void QueueKeyboard()
        {
            var keys = new Key[_keys.Count];
            _keys.CopyTo(keys);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        private void SetMouse(bool down)
        {
            if (_mouseDown == down)
            {
                return;
            }

            _mouseDown = down;
            InputSystem.QueueStateEvent(_mouse, new MouseState().WithButton(MouseButton.Left, down));
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);

        private static Vector3 ToUnity(Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);

        private static Numerics.Vector3 ToCore(Vector3 value) => new Numerics.Vector3(value.x, value.y, value.z);
    }
}
