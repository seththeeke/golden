using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Newtonsoft.Json.Linq;

namespace Golden.Core.Scenarios
{
    /// <summary>Runs a scenario's steps in order against a world (docs/specs/11-playground.md rule 3.2). Holds no Unity code.</summary>
    public sealed class ScenarioRunner
    {
        private const double DefaultLimitSeconds = 30;
        private const double HoldGraceSeconds = 2;
        private const double SecondsPerClick = 2;
        private const double ZoneApproachMeters = 0.5;
        private const double StationApproachMeters = 1.5;
        private const double CompareTolerance = 1e-6;
        private const double TimeEpsilon = 1e-9;
        private const string IgnoredSaveProperty = "lastSavedAtUtc";

        private readonly Scenario _scenario;
        private readonly IScenarioWorld _world;
        private readonly Dictionary<string, double> _rates = new Dictionary<string, double>(StringComparer.Ordinal);
        private StepStatus _status = StepStatus.RUNNING;
        private int _index;
        private bool _stepStarted;
        private double _stepElapsed;
        private int _usesDone;
        private double _hairAtStart;
        private bool _holding;
        private string? _pendingLabel;
        private JObject? _snapshot;

        /// <summary>Creates a runner at the first step of <paramref name="scenario"/>.</summary>
        public ScenarioRunner(Scenario scenario, IScenarioWorld world)
        {
            _scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        /// <summary>The index of the failed step, or -1.</summary>
        public int FailedStepIndex { get; private set; } = -1;

        /// <summary>Why the failed step failed, or empty.</summary>
        public string FailureDetail { get; private set; } = string.Empty;

        /// <summary>Hair per second recorded by each <c>measureRate</c> label.</summary>
        public IReadOnlyDictionary<string, double> Rates => _rates;

        /// <summary>Lets <paramref name="deltaSeconds"/> of play pass in the world, then advances the current step; steps that pass at once run in the same update. Returns <see cref="StepStatus.PASSED"/> after the last step and <see cref="StepStatus.FAILED"/> at the first failure, then stays there.</summary>
        public StepStatus Update(double deltaSeconds)
        {
            if (!(deltaSeconds >= 0) || double.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "must be finite and not negative");
            }

            if (_status != StepStatus.RUNNING)
            {
                return _status;
            }

            _world.Advance(deltaSeconds);
            if (_stepStarted)
            {
                _stepElapsed += deltaSeconds;
            }

            var steps = _scenario.Steps;
            while (_index < steps.Count)
            {
                var step = steps[_index];
                StepStatus result;
                string detail;
                try
                {
                    if (!_stepStarted)
                    {
                        Begin(step);
                    }

                    result = Run(step, out detail);
                }
                catch (Exception e)
                {
                    result = StepStatus.FAILED;
                    detail = $"{e.GetType().Name}: {e.Message}";
                }

                if (result == StepStatus.FAILED)
                {
                    return Fail(step, detail);
                }

                if (result == StepStatus.RUNNING)
                {
                    var limit = LimitSeconds(step);
                    return _stepElapsed >= limit ? Fail(step, $"did not pass within {Format(limit)} s") : StepStatus.RUNNING;
                }

                Finish(step);
                _index++;
                _stepStarted = false;
            }

            _status = StepStatus.PASSED;
            return _status;
        }

        private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static double Number(ScenarioStep step, string key) => double.Parse(step.Args[key], NumberStyles.Float, CultureInfo.InvariantCulture);

        private static int Count(ScenarioStep step) => int.Parse(step.Args["count"], NumberStyles.Integer, CultureInfo.InvariantCulture);

        private static double LimitSeconds(ScenarioStep step) => step.Op switch
        {
            ScenarioOp.COLLECT_UNTIL_FULL => Number(step, "maxSeconds"),
            ScenarioOp.HOLD => Number(step, "seconds") + HoldGraceSeconds,
            ScenarioOp.CLICK => Count(step) * SecondsPerClick,
            _ => DefaultLimitSeconds,
        };

        private static Vector3 Horizontal(Vector3 v) => new Vector3(v.X, 0, v.Z);

        /// <summary>The point at <paramref name="distance"/> from <paramref name="center"/> on the horizontal line toward the player (straight south when the player stands on the center).</summary>
        private static Vector3 Approach(Vector3 center, double distance, Vector3 player)
        {
            var toward = Horizontal(player - center);
            var direction = toward.LengthSquared() > 0 ? Vector3.Normalize(toward) : -Vector3.UnitZ;
            return center + (direction * (float)distance);
        }

        private StepStatus Fail(ScenarioStep step, string detail)
        {
            if (_holding)
            {
                _holding = false;
                _world.HoldFrame(false);
            }

            FailedStepIndex = step.Index;
            FailureDetail = detail;
            _status = StepStatus.FAILED;
            return _status;
        }

        private void Begin(ScenarioStep step)
        {
            _stepStarted = true;
            _stepElapsed = 0;
            _usesDone = 0;
            _hairAtStart = _world.Session.State.Lifetime.HairCollected;
            _snapshot = step.Op == ScenarioOp.SAVE_AND_RELOAD ? SaveDocument() : null;
        }

        private void Finish(ScenarioStep step)
        {
            var collects = step.Op == ScenarioOp.CLICK || step.Op == ScenarioOp.HOLD || step.Op == ScenarioOp.COLLECT_UNTIL_FULL;
            if (!collects || _pendingLabel == null)
            {
                return;
            }

            var hair = _world.Session.State.Lifetime.HairCollected - _hairAtStart;
            _rates[_pendingLabel] = _stepElapsed > 0 ? hair / _stepElapsed : 0;
            _pendingLabel = null;
        }

        private StepStatus Run(ScenarioStep step, out string detail)
        {
            var args = step.Args;
            detail = $"{step.Op} failed";
            switch (step.Op)
            {
                case ScenarioOp.NEW_GAME:
                    return _world.NewGame();
                case ScenarioOp.WALK_TO:
                    return _world.WalkTo(Destination(step));
                case ScenarioOp.TARGET:
                    _world.SetTarget(new ZoneId(args["zone"]));
                    return StepStatus.PASSED;
                case ScenarioOp.CLICK:
                    return Click(Count(step), out detail);
                case ScenarioOp.HOLD:
                    return Hold(Number(step, "seconds"), out detail);
                case ScenarioOp.COLLECT_UNTIL_FULL:
                    return CollectUntilFull(out detail);
                case ScenarioOp.INTERACT:
                    detail = $"interact {args["station"]} did not run";
                    return _world.Interact(args["station"]);
                case ScenarioOp.BUY:
                    detail = $"buy {args["item"]} was not purchased";
                    return _world.Buy(new CatalogItemId(args["item"]));
                case ScenarioOp.EQUIP:
                    return Equip(new EquipmentId(args["equipment"]), out detail);
                case ScenarioOp.SAVE_AND_RELOAD:
                    return SaveAndReload(out detail);
                case ScenarioOp.EXPECT:
                    return Expect(args["path"], args["cmp"], args["value"], out detail);
                case ScenarioOp.EXPECT_BLOCKED:
                    return _world.CheckBlocked(new ZoneId(args["zone"]), args["blocked"] == "true", out detail);
                case ScenarioOp.MEASURE_RATE:
                    _pendingLabel = args["label"];
                    return StepStatus.PASSED;
                case ScenarioOp.COLLECT_FINDS:
                    return CollectFinds(out detail);
                default:
                    return ExpectRatio(args["numerator"], args["denominator"], Number(step, "min"), out detail);
            }
        }

        private StepStatus CollectFinds(out string detail)
        {
            var finds = _world.Session.Finds;
            foreach (var find in finds.Pending.ToList())
            {
                if (!finds.Collect(find.Id))
                {
                    detail = $"collectFinds could not collect find {find.Id}";
                    return StepStatus.FAILED;
                }
            }

            detail = string.Empty;
            return StepStatus.PASSED;
        }

        private Vector3 Destination(ScenarioStep step)
        {
            var player = _world.PlayerPosition;
            if (step.Args.TryGetValue("zone", out var zoneId))
            {
                var zone = _world.Session.Definition.Level.Zones[new ZoneId(zoneId)];
                return Approach(zone.Center, zone.RadiusMeters + ZoneApproachMeters, player);
            }

            if (step.Args.TryGetValue("station", out var station))
            {
                return Approach(_world.StationPosition(station), StationApproachMeters, player);
            }

            return new Vector3((float)Number(step, "x"), player.Y, (float)Number(step, "z"));
        }

        private bool CoolingDown => _world.Session.Collection.CooldownRemainingSeconds > 0;

        private StepStatus Click(int count, out string detail)
        {
            detail = string.Empty;
            if (_usesDone < count && !CoolingDown)
            {
                var use = _world.Use();
                if (use == StepStatus.FAILED)
                {
                    detail = $"use {_usesDone + 1} of {count} did not collect";
                    return StepStatus.FAILED;
                }

                if (use == StepStatus.PASSED)
                {
                    _usesDone++;
                }
            }

            return _usesDone == count && !CoolingDown ? StepStatus.PASSED : StepStatus.RUNNING;
        }

        private StepStatus Hold(double seconds, out string detail)
        {
            detail = "the hold frame did not collect";
            if (_stepElapsed < seconds - TimeEpsilon)
            {
                _holding = true;
                return _world.HoldFrame(true) == StepStatus.FAILED ? StepStatus.FAILED : StepStatus.RUNNING;
            }

            _holding = false;
            detail = "the hold did not end";
            return _world.HoldFrame(false);
        }

        private StepStatus CollectUntilFull(out string detail)
        {
            detail = string.Empty;
            if (!(_world.Session.Container.SpaceHair > 0))
            {
                if (_holding)
                {
                    _holding = false;
                    detail = "the hold did not end";
                    return _world.HoldFrame(false);
                }

                return StepStatus.PASSED;
            }

            if (_world.Session.Loadout.Equipped.Activation == Activation.HOLD)
            {
                _holding = true;
                detail = "the hold frame did not collect";
                return _world.HoldFrame(true) == StepStatus.FAILED ? StepStatus.FAILED : StepStatus.RUNNING;
            }

            if (CoolingDown)
            {
                return StepStatus.RUNNING;
            }

            var use = _world.Use();
            if (use == StepStatus.FAILED)
            {
                detail = $"use {_usesDone + 1} did not collect";
                return StepStatus.FAILED;
            }

            if (use == StepStatus.PASSED)
            {
                _usesDone++;
            }

            return StepStatus.RUNNING;
        }

        private StepStatus Equip(EquipmentId equipment, out string detail)
        {
            detail = $"{equipment} is not equipped";
            var status = _world.Equip(equipment);
            return status == StepStatus.PASSED && _world.Session.Loadout.Equipped.Id != equipment ? StepStatus.FAILED : status;
        }

        private StepStatus SaveAndReload(out string detail)
        {
            detail = "the reload failed";
            var status = _world.SaveAndReload();
            if (status != StepStatus.PASSED)
            {
                return status;
            }

            var after = SaveDocument();
            var differing = new List<string>();
            foreach (var property in _snapshot!.Properties())
            {
                if (!JToken.DeepEquals(property.Value, after[property.Name]))
                {
                    differing.Add(property.Name);
                }
            }

            detail = $"the reloaded save differs at {string.Join(", ", differing)}";
            return differing.Count == 0 ? StepStatus.PASSED : StepStatus.FAILED;
        }

        /// <summary>The save JSON of the current state without <c>lastSavedAtUtc</c>.</summary>
        private JObject SaveDocument()
        {
            var session = _world.Session;
            var document = SaveJson.Parse(SaveJson.Serialize(SaveMapper.ToSave(session.State, session.Services.Clock.UtcNow)));
            document.Remove(IgnoredSaveProperty);
            return document;
        }

        private StepStatus Expect(string path, string cmp, string expected, out string detail)
        {
            JToken? token = SaveDocument();
            foreach (var part in path.Split('.'))
            {
                token = token is JObject node ? node[part] : null;
            }

            if (token == null)
            {
                detail = $"no value at {path}";
                return StepStatus.FAILED;
            }

            if (token.Type == JTokenType.String)
            {
                var actualText = (string)token!;
                detail = $"{path} is \"{actualText}\", expected {cmp} \"{expected}\"";
                if (cmp != "==")
                {
                    detail = $"{path} is a string; strings support == only";
                    return StepStatus.FAILED;
                }

                return string.Equals(actualText, expected, StringComparison.Ordinal) ? StepStatus.PASSED : StepStatus.FAILED;
            }

            if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)
            {
                detail = $"{path} is not a number or a string";
                return StepStatus.FAILED;
            }

            var actual = (double)token;
            if (!double.TryParse(expected, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                detail = $"{path} is a number, expected \"{expected}\"";
                return StepStatus.FAILED;
            }

            detail = $"{path} is {Format(actual)}, expected {cmp} {expected}";
            return Compare(actual, cmp, value) ? StepStatus.PASSED : StepStatus.FAILED;
        }

        private static bool Compare(double actual, string cmp, double expected) => cmp switch
        {
            "==" => Math.Abs(actual - expected) <= CompareTolerance,
            ">=" => actual >= expected - CompareTolerance,
            "<=" => actual <= expected + CompareTolerance,
            ">" => actual > expected + CompareTolerance,
            _ => actual < expected - CompareTolerance,
        };

        private StepStatus ExpectRatio(string numerator, string denominator, double min, out string detail)
        {
            if (!_rates.TryGetValue(numerator, out var top) || !_rates.TryGetValue(denominator, out var bottom))
            {
                detail = $"no rate recorded for {(_rates.ContainsKey(numerator) ? denominator : numerator)}";
                return StepStatus.FAILED;
            }

            if (!(bottom > 0))
            {
                detail = $"the rate of {denominator} is 0";
                return StepStatus.FAILED;
            }

            var ratio = top / bottom;
            detail = $"{numerator} / {denominator} is {Format(ratio)}, expected at least {Format(min)}";
            return ratio >= min ? StepStatus.PASSED : StepStatus.FAILED;
        }
    }
}
