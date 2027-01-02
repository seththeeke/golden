using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Events;
using Golden.Core.Finds;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;
using Golden.Core.Stats;

namespace Golden.Core.Collection
{
    /// <summary>Moves hair from zones into the container (docs/specs/05-collection-and-equipment.md sections 3.2 to 3.4), or clears and discards it for a zone-clearing tool (rule 3.7). Boss piles are collected by the same rules but never enter the container (docs/specs/27-final-boss.md rules 3.3.3 and 3.3.4).</summary>
    public sealed class CollectionSystem
    {
        private readonly GameState _state;
        private readonly HairWorld _hair;
        private readonly ContainerSystem _container;
        private readonly Loadout _loadout;
        private readonly StatSheet _stats;
        private readonly IGameEvents _events;
        private readonly Func<bool> _isPaused;
        private readonly EconomySystem? _bank;
        private readonly BossHair? _bossHair;
        private readonly FindSystem? _finds;
        private readonly List<ZoneId> _candidates = new List<ZoneId>();
        private readonly List<ZoneId> _touched = new List<ZoneId>();
        private readonly List<ZoneId> _bossCandidates = new List<ZoneId>();
        private EquipmentId _collectingTool;
        private bool _fullDeniedSinceHold;
        private bool _holdActivated;

        /// <summary>Creates the system; it clears the cooldown and hold state when the equipped tool changes. <paramref name="bank"/> pays for a banking tool's hair (docs/specs/16-equipment-tiers.md rule 3.2.5); <paramref name="bossHair"/> holds the final battle's piles.</summary>
        public CollectionSystem(GameState state, HairWorld hair, ContainerSystem container, Loadout loadout, StatSheet stats, IGameEvents events, Func<bool> isPaused, EconomySystem? bank = null, BossHair? bossHair = null, FindSystem? finds = null)
        {
            _bank = bank;
            _bossHair = bossHair;
            _finds = finds;
            _state = state;
            _hair = hair;
            _container = container;
            _loadout = loadout;
            _stats = stats;
            _events = events;
            _isPaused = isPaused;
            loadout.EquippedChanged += OnEquippedChanged;
        }

        /// <summary>True while a hold tool collects.</summary>
        public bool IsCollecting { get; private set; }

        /// <summary>Seconds until the click tool can be used again.</summary>
        public double CooldownRemainingSeconds { get; private set; }

        /// <summary>Remaining over full cooldown; 0 for a tool without cooldown.</summary>
        public double CooldownFraction
        {
            get
            {
                var cooldown = _loadout.Equipped.CooldownSeconds;
                return cooldown > 0 ? CooldownRemainingSeconds / cooldown : 0;
            }
        }

        /// <summary>The zones the last call took hair from.</summary>
        public IReadOnlyList<ZoneId> LastTouchedZones => _touched;

        /// <summary>Hair per use, after stats.</summary>
        public double EffectiveAmountPerUse => _stats.Effective(StatId.COLLECTION_RATE, _loadout.Equipped.BaseAmountPerUse);

        /// <summary>Hair per second, after stats.</summary>
        public double EffectiveRatePerSecond => _stats.Effective(StatId.COLLECTION_RATE, _loadout.Equipped.BaseRatePerSecond);

        /// <summary>Reach, after stats.</summary>
        public double EffectiveRangeMeters => _stats.Effective(StatId.COLLECTION_RANGE, _loadout.Equipped.BaseRangeMeters);

        /// <summary>Area radius, after stats.</summary>
        public double EffectiveRadiusMeters => _stats.Effective(StatId.COLLECTION_RADIUS, _loadout.Equipped.BaseRadiusMeters);

        /// <summary>Evaluates one request (rule 3.3).</summary>
        public CollectionResult Collect(in CollectionRequest request)
        {
            var tool = _loadout.Equipped;
            if (tool.Activation == Activation.THROW)
            {
                throw new ArgumentException($"{tool.Id} is thrown; use BlackHoleSystem.TryThrow.", nameof(request));
            }

            var expected = tool.Activation == Activation.CLICK ? RequestKind.USE : RequestKind.HOLD_FRAME;
            if (request.Kind != expected)
            {
                throw new ArgumentException($"{tool.Id} takes {expected} requests, not {request.Kind}.", nameof(request));
            }

            if (request.Kind == RequestKind.HOLD_FRAME && (!(request.DeltaSeconds >= 0) || double.IsInfinity(request.DeltaSeconds)))
            {
                throw new ArgumentOutOfRangeException(nameof(request), request.DeltaSeconds, "DeltaSeconds must be finite and not negative");
            }

            _touched.Clear();
            if (!_isPaused() && (request.Kind == RequestKind.USE || !_holdActivated))
            {
                _holdActivated = request.Kind == RequestKind.HOLD_FRAME;
                _events.Publish(new ToolActivated(tool.Id));
            }

            var outcome = Evaluate(request, tool, out var collected);
            if (request.Kind == RequestKind.HOLD_FRAME)
            {
                SetCollecting(tool.Id, outcome == CollectionOutcome.COLLECTED);
            }

            if (outcome == CollectionOutcome.COOLING_DOWN || (outcome == CollectionOutcome.CONTAINER_FULL && (request.Kind == RequestKind.USE || !_fullDeniedSinceHold)))
            {
                if (request.Kind == RequestKind.HOLD_FRAME)
                {
                    _fullDeniedSinceHold = true;
                }

                _events.Publish(new CollectionDenied(tool.Id, outcome));
            }

            return new CollectionResult(outcome, collected);
        }

        /// <summary>Ends a hold: collecting stops and the next full frame is denied again.</summary>
        public void EndHold()
        {
            _fullDeniedSinceHold = false;
            _holdActivated = false;
            SetCollecting(_collectingTool, false);
        }

        /// <summary>Lowers the cooldown by <paramref name="deltaSeconds"/>, to a minimum of 0.</summary>
        public void Tick(double deltaSeconds)
        {
            CooldownRemainingSeconds = Math.Max(0, CooldownRemainingSeconds - deltaSeconds);
        }

        private CollectionOutcome Evaluate(in CollectionRequest request, EquipmentDefinition tool, out double collected)
        {
            collected = 0;
            if (_isPaused())
            {
                return CollectionOutcome.PAUSED;
            }

            if (request.Kind == RequestKind.USE && CooldownRemainingSeconds > 0)
            {
                return CollectionOutcome.COOLING_DOWN;
            }

            _candidates.Clear();
            if (tool.Targeting == Targeting.TARGETED)
            {
                if (request.TargetZone == null)
                {
                    return CollectionOutcome.NO_TARGET;
                }

                if (request.HitDistanceMeters > EffectiveRangeMeters)
                {
                    return CollectionOutcome.OUT_OF_RANGE;
                }

                _candidates.Add(request.TargetZone.Value);
            }
            else
            {
                _hair.ZonesIntersecting(request.AreaCenter, EffectiveRadiusMeters, _candidates);
                if (_bossHair != null)
                {
                    _bossHair.PilesIntersecting(request.AreaCenter, EffectiveRadiusMeters, _bossCandidates);
                    _candidates.AddRange(_bossCandidates);
                }

                // The zone under the crosshair within range is in the area however tall its heap stands (docs/specs/05-collection-and-equipment.md rule 3.3.4.2).
                if (request.TargetZone is { } aimed && request.HitDistanceMeters <= EffectiveRangeMeters && !_candidates.Contains(aimed))
                {
                    _candidates.Add(aimed);
                }
            }

            var available = 0.0;
            var bossAvailable = 0.0;
            foreach (var zone in _candidates)
            {
                var remaining = Remaining(zone);
                available += remaining;
                if (IsBoss(zone))
                {
                    bossAvailable += remaining;
                }
            }

            if (!(available > 0))
            {
                return CollectionOutcome.NO_TARGET;
            }

            if (tool.ClearsZone)
            {
                collected = ClearCandidates();
                _events.Publish(new ToolUsed(tool.Id, collected));
                return CollectionOutcome.COLLECTED;
            }

            if (tool.BanksHair && _bank == null)
            {
                throw new InvalidOperationException($"{tool.Id} banks hair, but the collection system has no economy.");
            }

            var space = tool.BanksHair ? double.PositiveInfinity : _container.SpaceHair;
            if (!(space > 0) && !(bossAvailable > 0))
            {
                return CollectionOutcome.CONTAINER_FULL;
            }

            var requested = request.Kind == RequestKind.USE ? EffectiveAmountPerUse : EffectiveRatePerSecond * request.DeltaSeconds;
            var removed = 0.0;
            var bossRemoved = 0.0;
            if (bossAvailable > 0)
            {
                // Level hair takes its share of the amount up to the container's space; boss hair takes its share whatever the space.
                var total = Math.Min(requested, available);
                var levelAvailable = available - bossAvailable;
                var levelShare = total * levelAvailable / available;
                var levelScale = levelShare > 0 ? Math.Min(1, Math.Max(0, space) / levelShare) : 0;
                foreach (var zone in _candidates)
                {
                    var boss = IsBoss(zone);
                    var share = total * Remaining(zone) / available * (boss ? 1 : levelScale);
                    if (share > 0)
                    {
                        if (boss)
                        {
                            bossRemoved += _bossHair!.Remove(zone, share);
                        }
                        else
                        {
                            removed += Take(zone, share);
                        }

                        _touched.Add(zone);
                    }
                }
            }
            else
            {
                var actual = Math.Min(requested, Math.Min(available, space));
                foreach (var zone in _candidates)
                {
                    var share = actual * _hair.Remaining(zone) / available;
                    if (share > 0)
                    {
                        removed += Take(zone, share);
                        _touched.Add(zone);
                    }
                }
            }

            var levelCollected = tool.BanksHair ? removed : _container.Add(removed);
            if (tool.BanksHair && (removed > 0 || !(bossAvailable > 0)))
            {
                _bank!.Bank(removed);
            }

            _state.Lifetime.HairCollected += levelCollected;
            collected = levelCollected + bossRemoved;
            if (request.Kind == RequestKind.USE)
            {
                CooldownRemainingSeconds = tool.CooldownSeconds;
                _events.Publish(new ToolUsed(tool.Id, collected));
            }

            return CollectionOutcome.COLLECTED;
        }

        /// <summary>Removes all remaining hair of every candidate and discards it (rule 3.7): the container, the level hair total and the cooldown stay unchanged; boss hair adds to the boss hair total. Every candidate has hair here: a target without hair stopped at <c>NO_TARGET</c>, and an area lists only zones with hair.</summary>
        private double ClearCandidates()
        {
            var removed = 0.0;
            foreach (var zone in _candidates)
            {
                removed += IsBoss(zone) ? _bossHair!.Remove(zone, _bossHair.Remaining(zone)) : Take(zone, _hair.Remaining(zone));
                _touched.Add(zone);
            }

            return removed;
        }

        /// <summary>True for a boss pile, and for an id that is neither a level zone nor a standing pile: a pile already cleared.</summary>
        /// <summary>Removes level hair and counts it toward finds (docs/specs/32-hair-finds.md rule 3.1.1).</summary>
        private double Take(ZoneId zone, double amount)
        {
            var taken = _hair.Remove(zone, amount);
            _finds?.Progress(zone, taken);
            return taken;
        }

        private bool IsBoss(ZoneId zone) => _bossHair != null && (_bossHair.Contains(zone) || !_state.Zones.ContainsKey(zone));

        private double Remaining(ZoneId zone) => IsBoss(zone) ? _bossHair!.Remaining(zone) : _hair.Remaining(zone);

        private void SetCollecting(EquipmentId tool, bool collecting)
        {
            if (collecting == IsCollecting)
            {
                return;
            }

            IsCollecting = collecting;
            _collectingTool = tool;
            _events.Publish(new CollectingChanged(tool, collecting));
        }

        private void OnEquippedChanged()
        {
            CooldownRemainingSeconds = 0;
            _holdActivated = false;
            SetCollecting(_collectingTool, false);
        }
    }
}
