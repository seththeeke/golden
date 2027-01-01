using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.State;

namespace Golden.Core.Boss
{
    /// <summary>The final battle against Goldie: the intro, three timed phases, losing, winning and the concession (docs/specs/27-final-boss.md rules 3.4 to 3.7 and 3.9.1). A fixed script over the random source; every length comes from the level's <see cref="BossDefinition"/>.</summary>
    public sealed class BossEncounter
    {
        /// <summary>How far short of the player Goldie's stroll ends, in meters (presentation).</summary>
        private const double StrollStopMeters = 3;

        /// <summary>The share of the grow step Goldie walks to the center, then the share she grows by (presentation).</summary>
        private const double GrowWalkShare = 1.0 / 3;

        /// <summary>The share of the rage step Goldie grows, before she roars (presentation).</summary>
        private const double RageGrowShare = 0.5;

        /// <summary>Goldie shrinks back to normal over this many seconds at the start of the concession (rule 3.4.2).</summary>
        private const double ShrinkSeconds = 2;

        /// <summary>A hole opens at least this far from the bed's edge, every open hole and mound, and the player (rule 3.6.2).</summary>
        private const double HoleClearanceMeters = 4;

        /// <summary>Random points tried for a hole before the one with the most clearance is taken.</summary>
        private const int HolePlacementTries = 32;

        /// <summary>Hair within this of the overflow amount counts as overflowing, against rounding.</summary>
        private const double OverflowSlackHair = 1e-9;

        /// <summary>A share whose product with the hairball count lies within this of a whole number rounds to it before rounding up.</summary>
        private const double AimedSlack = 1e-9;

        private readonly BossDefinition? _boss;
        private readonly GameState _state;
        private readonly BossHair _hair;
        private readonly IRandom _random;
        private readonly IGameEvents _events;
        private readonly float _floorY;
        private readonly List<ZoneId> _openHoles = new List<ZoneId>();
        private readonly List<Hairball> _inFlight = new List<Hairball>();
        private readonly List<Vector3> _obstacles = new List<Vector3>();
        private double _stepSeconds;
        private double _timer;
        private Vector3 _position;
        private double _facing;
        private double _scale = 1;
        private GoldieAction _action;
        private Vector3 _player;
        private Vector3 _playerVelocity;
        private Vector3 _strollFrom;
        private Vector3 _strollTo;
        private Vector3 _growFrom;
        private int _route;
        private int _routeTarget;
        private int _dropped;
        private double _nextRouteChange;
        private bool _toBed;
        private Vector3 _bedPoint;
        private int _holesOpened;
        private double _nextHole;
        private Vector3 _boundTarget;
        private int _launched;
        private int _nextHairballId = 1;
        private double _concedePlaytime;

        /// <summary>Creates the encounter with no attempt running; Goldie sleeps in her bed when the campaign is complete, else she is hidden.</summary>
        public BossEncounter(GameDefinition definition, GameState state, BossHair hair, IRandom random, IGameEvents events)
        {
            _boss = definition.Level.Boss;
            _state = state;
            _hair = hair;
            _random = random;
            _events = events;
            if (_boss != null)
            {
                _floorY = _boss.ArenaCenter.Y;
                _position = Floor(_boss.DogFlap);
                if (state.Boss.CampaignComplete)
                {
                    _position = _boss.FinalBedPoint;
                    _action = GoldieAction.ASLEEP;
                }
            }
        }

        /// <summary>The running step; <see cref="BossStep.IDLE"/> with no attempt.</summary>
        public BossStep Step { get; private set; }

        /// <summary>1 to 3 while an attempt runs, else 0: <c>INTRO</c> and <c>RUN</c> are Phase 1, <c>GROW</c> and <c>DIG</c> Phase 2, <c>RAGE</c>, <c>STORM</c> and <c>CONCEDE</c> Phase 3.</summary>
        public int Phase => Step switch
        {
            BossStep.INTRO => 1,
            BossStep.RUN => 1,
            BossStep.GROW => 2,
            BossStep.DIG => 2,
            BossStep.RAGE => 3,
            BossStep.STORM => 3,
            BossStep.CONCEDE => 3,
            _ => 0,
        };

        /// <summary>The running phase's timer during <c>RUN</c>, <c>DIG</c> and <c>STORM</c>, else 0.</summary>
        public double TimeRemainingSeconds => IsPhaseStep ? _timer : 0;

        /// <summary>The storm's waves launched so far in this attempt.</summary>
        public int WavesLaunched { get; private set; }

        /// <summary>Goldie's pose, for the scene.</summary>
        public GoldiePose Goldie => new GoldiePose(_position, _facing, _scale, _action);

        /// <summary>True during the intro of any attempt after the first (rule 3.4.3).</summary>
        public bool CanSkipIntro => Step == BossStep.INTRO && _state.Boss.Attempts > 1;

        /// <summary>True during <c>INTRO</c>, <c>GROW</c>, <c>RAGE</c> and <c>CONCEDE</c>: the player looks around and cannot move.</summary>
        public bool MovementLocked => Step == BossStep.INTRO || Step == BossStep.GROW || Step == BossStep.RAGE || Step == BossStep.CONCEDE;

        private bool IsPhaseStep => Step == BossStep.RUN || Step == BossStep.DIG || Step == BossStep.STORM;

        private BossDefinition Boss => _boss ?? throw new InvalidOperationException("The level has no boss.");

        /// <summary>Why an attempt would not begin with the player at <paramref name="player"/>, or <see cref="BossRefusal.NONE"/>.</summary>
        public BossRefusal Check(Vector3 player)
        {
            if (_boss == null)
            {
                return BossRefusal.NO_BOSS;
            }

            if (Step != BossStep.IDLE)
            {
                return BossRefusal.RUNNING;
            }

            if (_state.Boss.CampaignComplete)
            {
                return BossRefusal.COMPLETE;
            }

            return BossGeometry.BoxDistance(player, _boss.BedCenter, _boss.BedHalfExtents) > _boss.BedReachMeters ? BossRefusal.TOO_FAR : BossRefusal.NONE;
        }

        /// <summary>Starts an attempt at <c>INTRO</c> when <see cref="Check"/> allows it (rule 3.4.1); returns the refusal either way.</summary>
        public BossRefusal TryBegin(Vector3 player)
        {
            var refusal = Check(player);
            if (refusal == BossRefusal.NONE)
            {
                _player = player;
                StartAttempt();
                EnterIntro();
            }

            return refusal;
        }

        /// <summary>Skips a skippable intro to the end of the bark; does nothing otherwise (rule 3.4.3).</summary>
        public void SkipIntro()
        {
            if (CanSkipIntro)
            {
                _position = _strollTo;
                EnterRun();
            }
        }

        /// <summary>The player's position and velocity, reported by the scene every frame before the tick (rule 3.4.7).</summary>
        public void SetPlayer(Vector3 position, Vector3 velocity)
        {
            _player = position;
            _playerVelocity = velocity;
        }

        /// <summary>Advances the running attempt by <paramref name="deltaSeconds"/>; throws for a negative, NaN or infinite delta.</summary>
        public void Tick(double deltaSeconds)
        {
            if (!(deltaSeconds >= 0) || double.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "must be finite and not negative");
            }

            var left = deltaSeconds;
            while (Step != BossStep.IDLE)
            {
                left = Advance(left);
                if (!(left > 0))
                {
                    break;
                }
            }
        }

        /// <summary>Ends any running attempt, then starts one at <paramref name="phase"/>'s opening step with no intro, whatever the level's cleanliness, counting an attempt (section 7.6): Phase 1 opens with <c>RUN</c>, Phase 2 with <c>GROW</c> and Phase 3 with <c>RAGE</c>. Throws for a level with no boss or a phase outside 1 to 3.</summary>
        public void DevBegin(int phase)
        {
            var boss = Boss;
            if (phase < 1 || phase > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(phase), phase, "must be within 1 and 3");
            }

            if (Step != BossStep.IDLE)
            {
                _hair.ClearAll();
                EndAttempt();
            }

            StartAttempt();
            _scale = 1;
            _position = Floor(boss.DogFlap);
            if (phase == 1)
            {
                EnterRun();
            }
            else if (phase == 2)
            {
                EnterGrow();
            }
            else
            {
                _position = Floor(boss.ArenaCenter);
                _scale = boss.Dig.Scale;
                EnterRage();
            }
        }

        /// <summary>Clears boss hair and wins the running phase at once; throws with no attempt running or during the concession.</summary>
        public void DevWinPhase()
        {
            RequirePhase();
            _hair.ClearAll();
            WinPhase();
        }

        /// <summary>Sets the running phase's timer to 0 and loses it at once; throws with no attempt running or during the concession.</summary>
        public void DevLosePhase()
        {
            RequirePhase();
            _timer = 0;
            Lose();
        }

        /// <summary>Runs the victory of rule 3.9.1 at once, ending any running attempt; the campaign time is the playtime now. Does nothing for a complete campaign; throws for a level with no boss.</summary>
        public void DevCompleteCampaign()
        {
            _ = Boss;
            if (_state.Boss.CampaignComplete)
            {
                return;
            }

            if (Step != BossStep.IDLE)
            {
                _hair.ClearAll();
            }

            _concedePlaytime = _state.ActivePlaytimeSeconds;
            Complete();
        }

        private void RequirePhase()
        {
            if (Step == BossStep.IDLE)
            {
                throw new InvalidOperationException("No attempt is running.");
            }

            if (Step == BossStep.CONCEDE)
            {
                throw new InvalidOperationException("Every phase is won: Goldie is conceding.");
            }
        }

        private void StartAttempt()
        {
            _state.Boss.Attempts++;
            WavesLaunched = 0;
            _events.Publish(new BossAttemptStarted(_state.Boss.Attempts));
        }

        /// <summary>Runs the current step for up to <paramref name="seconds"/> and returns the seconds left over when the step ends early.</summary>
        private double Advance(double seconds)
        {
            var boss = Boss;
            switch (Step)
            {
                case BossStep.INTRO:
                    return AdvanceIntro(boss, seconds);
                case BossStep.GROW:
                    return AdvanceGrow(boss, seconds);
                case BossStep.RAGE:
                    return AdvanceRage(boss, seconds);
                case BossStep.CONCEDE:
                    return AdvanceConcede(boss, seconds);
                default:
                    return AdvancePhase(seconds);
            }
        }

        private double AdvancePhase(double seconds)
        {
            var take = Math.Min(seconds, _timer);
            var end = _stepSeconds + take;
            if (Step == BossStep.RUN)
            {
                RunUntil(end);
            }
            else if (Step == BossStep.DIG)
            {
                DigUntil(end);
            }
            else
            {
                StormUntil(end);
            }

            _timer = seconds >= _timer ? 0 : _timer - take;
            if (PhaseWon())
            {
                WinPhase();
            }
            else if (!(_timer > 0))
            {
                Lose();
            }

            return 0;
        }

        private bool PhaseWon()
        {
            if (_hair.Piles.Count > 0)
            {
                return false;
            }

            var boss = Boss;
            return Step switch
            {
                BossStep.RUN => _dropped >= boss.Run.ClumpCount,
                BossStep.DIG => _holesOpened >= boss.Dig.HoleCount,
                _ => _launched >= boss.Storm.WaveCount * boss.Storm.HairballsPerWave && _inFlight.Count == 0,
            };
        }

        private void WinPhase()
        {
            var phase = Phase;
            _events.Publish(new BossPhaseWon(phase));
            if (phase == 1)
            {
                EnterGrow();
            }
            else if (phase == 2)
            {
                EnterRage();
            }
            else
            {
                EnterConcede();
            }
        }

        private void Lose()
        {
            _events.Publish(new BossAttemptLost(Phase));
            _hair.ClearAll();
            EndAttempt();
        }

        private void EndAttempt()
        {
            _timer = 0;
            _inFlight.Clear();
            _openHoles.Clear();
            _scale = 1;
            _position = Floor(Boss.DogFlap);
            _action = GoldieAction.HIDDEN;
            SetStep(BossStep.IDLE);
        }

        private void Complete()
        {
            var boss = Boss;
            _state.Boss.CampaignComplete = true;
            _state.ActivePlaytimeSeconds = _concedePlaytime;
            _timer = 0;
            _inFlight.Clear();
            _openHoles.Clear();
            _scale = 1;
            _position = boss.FinalBedPoint;
            _action = GoldieAction.ASLEEP;
            SetStep(BossStep.IDLE);
            _events.Publish(new BossVictory(_concedePlaytime));
        }

        private void SetStep(BossStep step)
        {
            _stepSeconds = 0;
            if (Step != step)
            {
                Step = step;
                _events.Publish(new BossStepChanged(step));
            }
        }

        /// <summary>Consumes up to the step's <paramref name="length"/>; returns the seconds left over, and sets <paramref name="finished"/> when the step reached its end.</summary>
        private double Consume(double seconds, double length, out bool finished)
        {
            var left = length - _stepSeconds;
            if (seconds >= left)
            {
                _stepSeconds = length;
                finished = true;
                return seconds - Math.Max(0, left);
            }

            _stepSeconds += seconds;
            finished = false;
            return 0;
        }

        // INTRO

        private void EnterIntro()
        {
            var boss = Boss;
            _strollFrom = Floor(boss.DogFlap);
            var player = Floor(_player);
            var distance = BossGeometry.Flat(_strollFrom, player);
            _strollTo = distance > StrollStopMeters ? BossGeometry.Lerp(player, _strollFrom, StrollStopMeters / distance) : _strollFrom;
            _position = _strollFrom;
            _scale = 1;
            SetStep(BossStep.INTRO);
            PoseIntro(boss);
        }

        private double AdvanceIntro(BossDefinition boss, double seconds)
        {
            var intro = boss.Intro;
            var left = Consume(seconds, intro.StrollSeconds + intro.LookSeconds + intro.BarkSeconds, out var finished);
            PoseIntro(boss);
            if (finished)
            {
                EnterRun();
            }

            return left;
        }

        private void PoseIntro(BossDefinition boss)
        {
            var intro = boss.Intro;
            if (_stepSeconds < intro.StrollSeconds)
            {
                _position = BossGeometry.Lerp(_strollFrom, _strollTo, _stepSeconds / intro.StrollSeconds);
                _facing = BossGeometry.Facing(_strollFrom, _player, _facing);
                _action = GoldieAction.STROLL;
                return;
            }

            _position = _strollTo;
            _facing = BossGeometry.Facing(_position, _player, _facing);
            _action = _stepSeconds < intro.StrollSeconds + intro.LookSeconds ? GoldieAction.LOOK : GoldieAction.BARK;
        }

        // RUN

        private void EnterRun()
        {
            var run = Boss.Run;
            _timer = run.TimeLimitSeconds;
            _dropped = 0;
            _toBed = false;
            _nextRouteChange = run.RouteChangeSeconds;
            _scale = 1;
            _position = Floor(_position);
            SetStep(BossStep.RUN);
            _action = GoldieAction.RUN;
            _route = _random.Next(0, run.Routes.Count);
            _routeTarget = NearestPoint(run.Routes[_route]);
            RunUntil(0);
        }

        private void RunUntil(double end)
        {
            var run = Boss.Run;
            while (true)
            {
                var next = end;
                if (_dropped < run.ClumpCount)
                {
                    next = Math.Min(next, DropTime(run, _dropped));
                }

                if (!_toBed)
                {
                    next = Math.Min(next, _nextRouteChange);
                }

                MoveRun(run, Math.Max(0, next - _stepSeconds));
                _stepSeconds = Math.Max(_stepSeconds, next);
                if (_dropped < run.ClumpCount && DropTime(run, _dropped) <= _stepSeconds)
                {
                    _hair.Add(BossPileKind.CLUMP, _position, run.ClumpRadiusMeters, run.ClumpHair);
                    _dropped++;
                    if (_dropped >= run.ClumpCount)
                    {
                        _toBed = true;
                        _bedPoint = BossGeometry.NearestBoxEdge(_position, Boss.BedCenter, Boss.BedHalfExtents, _floorY);
                    }

                    continue;
                }

                if (!_toBed && _nextRouteChange <= _stepSeconds)
                {
                    ChangeRoute(run);
                    _nextRouteChange += run.RouteChangeSeconds;
                    continue;
                }

                break;
            }
        }

        private static double DropTime(BossRunDefinition run, int index) => index * run.DropSeconds / run.ClumpCount;

        private void ChangeRoute(BossRunDefinition run)
        {
            if (run.Routes.Count < 2)
            {
                return;
            }

            var next = _random.Next(0, run.Routes.Count - 1);
            _route = next >= _route ? next + 1 : next;
            _routeTarget = NearestPoint(run.Routes[_route]);
        }

        private int NearestPoint(IReadOnlyList<Vector3> route)
        {
            var best = 0;
            var bestDistance = double.PositiveInfinity;
            for (var i = 0; i < route.Count; i++)
            {
                var distance = BossGeometry.Flat(_position, route[i]);
                if (distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void MoveRun(BossRunDefinition run, double seconds)
        {
            var meters = run.SpeedMetersPerSecond * seconds;
            if (_toBed)
            {
                if (_action == GoldieAction.PANT)
                {
                    _facing = BossGeometry.Facing(_position, _player, _facing);
                    return;
                }

                _facing = BossGeometry.Facing(_position, _bedPoint, _facing);
                if (BossGeometry.MoveToward(ref _position, _bedPoint, meters))
                {
                    _action = GoldieAction.PANT;
                    _facing = BossGeometry.Facing(_position, _player, _facing);
                }

                return;
            }

            // A route whose points all coincide would never use up the distance: stop after a lap that covers none.
            var route = run.Routes[_route];
            var emptyHops = 0;
            while (meters > 0 && emptyHops <= route.Count)
            {
                var target = Floor(route[_routeTarget]);
                var distance = BossGeometry.Flat(_position, target);
                _facing = BossGeometry.Facing(_position, target, _facing);
                if (!BossGeometry.MoveToward(ref _position, target, meters))
                {
                    break;
                }

                meters -= distance;
                _routeTarget = (_routeTarget + 1) % route.Count;
                emptyHops = distance > 0 ? 0 : emptyHops + 1;
            }
        }

        // GROW

        private void EnterGrow()
        {
            _growFrom = Floor(_position);
            SetStep(BossStep.GROW);
            PoseGrow(Boss);
        }

        private double AdvanceGrow(BossDefinition boss, double seconds)
        {
            var left = Consume(seconds, boss.Intro.GrowSeconds, out var finished);
            PoseGrow(boss);
            if (finished)
            {
                EnterDig();
            }

            return left;
        }

        private void PoseGrow(BossDefinition boss)
        {
            var t = _stepSeconds / boss.Intro.GrowSeconds;
            var center = Floor(boss.ArenaCenter);
            _position = BossGeometry.Lerp(_growFrom, center, t / GrowWalkShare);
            _scale = BossGeometry.Lerp(1, boss.Dig.Scale, (t - GrowWalkShare) / GrowWalkShare);
            if (t < GrowWalkShare)
            {
                _facing = BossGeometry.Facing(_growFrom, center, _facing);
                _action = GoldieAction.STROLL;
                return;
            }

            _facing = BossGeometry.Facing(_position, _player, _facing);
            _action = t < 2 * GrowWalkShare ? GoldieAction.GROW : GoldieAction.BARK;
        }

        // DIG

        private void EnterDig()
        {
            var dig = Boss.Dig;
            _timer = dig.TimeLimitSeconds;
            _holesOpened = 0;
            _nextHole = 0;
            _openHoles.Clear();
            _scale = dig.Scale;
            _boundTarget = _position;
            SetStep(BossStep.DIG);
            _action = GoldieAction.DIG;
            DigUntil(0);
        }

        private void DigUntil(double end)
        {
            var dig = Boss.Dig;
            for (var i = _openHoles.Count - 1; i >= 0; i--)
            {
                if (!_hair.Contains(_openHoles[i]))
                {
                    HoleLeft(dig, i);
                }
            }

            while (true)
            {
                var next = end;
                var canOpen = _holesOpened < dig.HoleCount && _openHoles.Count < dig.MaxActiveHoles;
                if (canOpen)
                {
                    next = Math.Min(next, _nextHole);
                }

                foreach (var hole in _openHoles)
                {
                    next = Math.Min(next, _stepSeconds + ((dig.OverflowHair - _hair.Remaining(hole)) / dig.GrowthHairPerSecond));
                }

                var seconds = Math.Max(0, next - _stepSeconds);
                foreach (var hole in _openHoles)
                {
                    _hair.Grow(hole, dig.GrowthHairPerSecond * seconds);
                }

                MoveDig(seconds);
                _stepSeconds = Math.Max(_stepSeconds, next);
                var overflowed = false;
                for (var i = _openHoles.Count - 1; i >= 0; i--)
                {
                    var hole = _openHoles[i];
                    if (_hair.Remaining(hole) >= dig.OverflowHair - OverflowSlackHair)
                    {
                        var center = Center(hole);
                        _hair.Discard(hole);
                        HoleLeft(dig, i);
                        _hair.Add(BossPileKind.MOUND, center, dig.MoundRadiusMeters, dig.MoundHair);
                        overflowed = true;
                    }
                }

                if (overflowed)
                {
                    continue;
                }

                if (canOpen && _nextHole <= _stepSeconds)
                {
                    OpenHole(dig);
                    _nextHole += dig.IntervalSeconds;
                    continue;
                }

                break;
            }
        }

        /// <summary>A hole at <paramref name="index"/> was cleared or overflowed: with every hole open, the next opens an interval later (rule 3.6.1).</summary>
        private void HoleLeft(BossDigDefinition dig, int index)
        {
            if (_openHoles.Count >= dig.MaxActiveHoles)
            {
                _nextHole = _stepSeconds + dig.IntervalSeconds;
            }

            _openHoles.RemoveAt(index);
        }

        private Vector3 Center(ZoneId pile)
        {
            foreach (var candidate in _hair.Piles)
            {
                if (candidate.Id == pile)
                {
                    return candidate.Center;
                }
            }

            return _position;
        }

        private void OpenHole(BossDigDefinition dig)
        {
            var boss = Boss;
            _obstacles.Clear();
            foreach (var pile in _hair.Piles)
            {
                if (pile.Kind != BossPileKind.CLUMP)
                {
                    _obstacles.Add(pile.Center);
                }
            }

            var best = Floor(boss.ArenaCenter);
            var bestClearance = double.NegativeInfinity;
            for (var i = 0; i < HolePlacementTries; i++)
            {
                var point = BossGeometry.InDisk(boss.ArenaCenter, dig.DigRadiusMeters, _random.NextDouble(), _random.NextDouble(), _floorY);
                var clearance = Math.Min(BossGeometry.BoxDistance(point, boss.BedCenter, boss.BedHalfExtents), BossGeometry.Flat(point, _player));
                foreach (var obstacle in _obstacles)
                {
                    clearance = Math.Min(clearance, BossGeometry.Flat(point, obstacle));
                }

                if (clearance > bestClearance)
                {
                    best = point;
                    bestClearance = clearance;
                }

                if (clearance >= HoleClearanceMeters)
                {
                    break;
                }
            }

            var hole = _hair.Add(BossPileKind.HOLE, best, dig.HoleRadiusMeters, dig.StartHair);
            _openHoles.Add(hole.Id);
            _holesOpened++;
            _boundTarget = best;
            _action = GoldieAction.BOUND;
            MoveDig(0);
        }

        private void MoveDig(double seconds)
        {
            if (_action != GoldieAction.BOUND)
            {
                return;
            }

            _facing = BossGeometry.Facing(_position, _boundTarget, _facing);
            if (BossGeometry.MoveToward(ref _position, _boundTarget, Boss.Run.SpeedMetersPerSecond * seconds))
            {
                _action = GoldieAction.DIG;
            }
        }

        // RAGE

        private void EnterRage()
        {
            _position = Floor(Boss.ArenaCenter);
            SetStep(BossStep.RAGE);
            PoseRage(Boss);
        }

        private double AdvanceRage(BossDefinition boss, double seconds)
        {
            var left = Consume(seconds, boss.Intro.RageSeconds, out var finished);
            PoseRage(boss);
            if (finished)
            {
                EnterStorm();
            }

            return left;
        }

        private void PoseRage(BossDefinition boss)
        {
            var t = _stepSeconds / boss.Intro.RageSeconds;
            _scale = BossGeometry.Lerp(boss.Dig.Scale, boss.Storm.Scale, t / RageGrowShare);
            _facing = BossGeometry.Facing(_position, _player, _facing);
            _action = t < RageGrowShare ? GoldieAction.GROW : GoldieAction.ROAR;
        }

        // STORM

        private void EnterStorm()
        {
            var storm = Boss.Storm;
            _timer = storm.TimeLimitSeconds;
            _launched = 0;
            _inFlight.Clear();
            _scale = storm.Scale;
            SetStep(BossStep.STORM);
            StormUntil(0);
        }

        private void StormUntil(double end)
        {
            var boss = Boss;
            var storm = boss.Storm;
            var total = storm.WaveCount * storm.HairballsPerWave;
            while (true)
            {
                var next = end;
                if (_launched < total)
                {
                    next = Math.Min(next, LaunchTime(storm, _launched));
                }

                if (_inFlight.Count > 0)
                {
                    next = Math.Min(next, _inFlight[0].LandsAt);
                }

                _stepSeconds = Math.Max(_stepSeconds, next);
                if (_inFlight.Count > 0 && _inFlight[0].LandsAt <= _stepSeconds)
                {
                    var hairball = _inFlight[0];
                    _inFlight.RemoveAt(0);
                    Land(storm, hairball);
                    continue;
                }

                if (_launched < total && LaunchTime(storm, _launched) <= _stepSeconds)
                {
                    Launch(boss, storm);
                    continue;
                }

                break;
            }

            _facing = BossGeometry.Facing(_position, _player, _facing);
            var wave = Math.Min(Math.Max(WavesLaunched - 1, 0), storm.WaveCount - 1);
            var sinceWave = _stepSeconds - (wave * storm.WaveIntervalSeconds);
            _action = WavesLaunched > 0 && sinceWave < storm.LaunchSpreadSeconds ? GoldieAction.HURL : GoldieAction.LOOK;
        }

        private static double LaunchTime(BossStormDefinition storm, int index)
        {
            var wave = index / storm.HairballsPerWave;
            var inWave = index % storm.HairballsPerWave;
            return (wave * storm.WaveIntervalSeconds) + (inWave * storm.LaunchSpreadSeconds / storm.HairballsPerWave);
        }

        private void Launch(BossDefinition boss, BossStormDefinition storm)
        {
            var inWave = _launched % storm.HairballsPerWave;
            if (inWave == 0)
            {
                WavesLaunched++;
            }

            var aimed = (int)Math.Ceiling((storm.HairballsPerWave * storm.AimedFraction) - AimedSlack);
            Vector3 target;
            if (inWave < aimed)
            {
                var lead = _player + (_playerVelocity * (float)storm.LeadSeconds);
                target = BossGeometry.InDisk(lead, storm.AimJitterMeters, _random.NextDouble(), _random.NextDouble(), _floorY);
            }
            else
            {
                target = BossGeometry.InDisk(boss.ArenaCenter, storm.StormRadiusMeters, _random.NextDouble(), _random.NextDouble(), _floorY);
            }

            target = Allowed(boss, target);
            var id = _nextHairballId++;
            _launched++;
            _inFlight.Add(new Hairball(id, target, _stepSeconds + storm.FlightSeconds));
            _events.Publish(new HairballLaunched(id, _position, target, storm.FlightSeconds));
        }

        /// <summary>The target moved radially outward out of the cloud and the bed onto the nearest allowed point, then kept within the storm radius (rule 3.7.3).</summary>
        private Vector3 Allowed(BossDefinition boss, Vector3 target)
        {
            var center = Floor(boss.ArenaCenter);
            target = BossGeometry.OutOfCircle(Floor(target), center, boss.CloudRadiusMeters);
            target = BossGeometry.OutOfBox(target, boss.BedCenter, boss.BedHalfExtents);
            target = BossGeometry.OutOfCircle(target, center, boss.CloudRadiusMeters);
            return BossGeometry.IntoCircle(target, center, boss.Storm.StormRadiusMeters);
        }

        private void Land(BossStormDefinition storm, Hairball hairball)
        {
            var mound = _hair.Add(BossPileKind.MOUND, hairball.Target, storm.MoundRadiusMeters, storm.MoundHair);
            _events.Publish(new HairballLanded(hairball.Id, mound.Id));
            if (BossGeometry.Flat(_player, hairball.Target) <= storm.HitRadiusMeters)
            {
                _events.Publish(new PlayerSplatted());
            }
        }

        // CONCEDE

        private void EnterConcede()
        {
            _concedePlaytime = _state.ActivePlaytimeSeconds;
            _position = Floor(Boss.ArenaCenter);
            _inFlight.Clear();
            SetStep(BossStep.CONCEDE);
            PoseConcede(Boss);
        }

        private double AdvanceConcede(BossDefinition boss, double seconds)
        {
            var left = Consume(seconds, boss.ConcedeSeconds, out var finished);
            PoseConcede(boss);
            if (finished)
            {
                _hair.ClearAll();
                Complete();
            }

            return left;
        }

        private void PoseConcede(BossDefinition boss)
        {
            var shrink = Math.Min(ShrinkSeconds, boss.ConcedeSeconds);
            _scale = BossGeometry.Lerp(boss.Storm.Scale, 1, _stepSeconds / shrink);
            _facing = BossGeometry.Facing(_position, _player, _facing);
            _action = _stepSeconds < shrink ? GoldieAction.SHRINK : GoldieAction.BELLY_UP;
        }

        private Vector3 Floor(Vector3 point) => BossGeometry.Floor(point, _floorY);

        /// <summary>A hairball in flight.</summary>
        private sealed class Hairball
        {
            public Hairball(int id, Vector3 target, double landsAt)
            {
                Id = id;
                Target = target;
                LandsAt = landsAt;
            }

            public int Id { get; }

            public Vector3 Target { get; }

            public double LandsAt { get; }
        }
    }
}
