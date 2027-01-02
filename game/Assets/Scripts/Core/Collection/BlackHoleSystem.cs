using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Boss;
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
    /// <summary>Thrown black holes: throwing, flight, landing, pulling hair into the wallet and collapse (docs/specs/16-equipment-tiers.md rule 3.3).</summary>
    public sealed class BlackHoleSystem
    {
        /// <summary>Seconds a body may fly before it lands where it is.</summary>
        public const double MaxFlightSeconds = 3.0;

        private readonly GameState _state;
        private readonly HairWorld _hair;
        private readonly Loadout _loadout;
        private readonly StatSheet _stats;
        private readonly EconomySystem _economy;
        private readonly IGameEvents _events;
        private readonly Func<bool> _isPaused;
        private readonly List<BlackHole> _bodies = new List<BlackHole>();
        private readonly List<ZoneId> _candidates = new List<ZoneId>();
        private readonly List<BlackHole> _collapsed = new List<BlackHole>();
        private readonly List<ZoneId> _bossCandidates = new List<ZoneId>();
        private readonly BossHair? _bossHair;
        private readonly FindSystem? _finds;
        private int _nextId = 1;
        private double _lastRadius;
        private double _lastRate;
        private double _lastLifetime;

        /// <summary>Creates the system with no bodies; bodies also pull from <paramref name="bossHair"/>'s piles, which bank nothing (docs/specs/27-final-boss.md rules 3.3.3 and 3.3.4).</summary>
        public BlackHoleSystem(GameState state, HairWorld hair, Loadout loadout, StatSheet stats, EconomySystem economy, IGameEvents events, Func<bool> isPaused, BossHair? bossHair = null, FindSystem? finds = null)
        {
            _bossHair = bossHair;
            _finds = finds;
            _state = state;
            _hair = hair;
            _loadout = loadout;
            _stats = stats;
            _economy = economy;
            _events = events;
            _isPaused = isPaused;
        }

        /// <summary>Every body, flying or active, in throw order.</summary>
        public IReadOnlyList<BlackHole> Bodies => _bodies;

        /// <summary>Bodies flying plus bodies active.</summary>
        public int ActiveCount => _bodies.Count;

        /// <summary>Seconds until the next throw.</summary>
        public double CooldownRemainingSeconds { get; private set; }

        /// <summary>Each body's hair per second, after stats; 0 when no thrower is equipped.</summary>
        public double EffectiveRatePerSecond => Thrower(out var tool) ? _stats.Effective(StatId.COLLECTION_RATE, tool.BaseRatePerSecond) : 0;

        /// <summary>The farthest throw, after stats; 0 when no thrower is equipped.</summary>
        public double EffectiveRangeMeters => Thrower(out var tool) ? _stats.Effective(StatId.COLLECTION_RANGE, tool.BaseRangeMeters) : 0;

        /// <summary>Each body's pull radius, after stats; 0 when no thrower is equipped.</summary>
        public double EffectiveRadiusMeters => Thrower(out var tool) ? _stats.Effective(StatId.COLLECTION_RADIUS, tool.BaseRadiusMeters) : 0;

        /// <summary>Throws a body from <paramref name="origin"/> (rule 3.3.3); <paramref name="id"/> is its id on <c>THROWN</c>, else 0.</summary>
        public ThrowOutcome TryThrow(Vector3 origin, out int id)
        {
            id = 0;
            if (_isPaused())
            {
                return ThrowOutcome.PAUSED;
            }

            if (CooldownRemainingSeconds > 0)
            {
                return ThrowOutcome.COOLING_DOWN;
            }

            var equipped = _loadout.Equipped;
            if (Thrower(out var tool) && _bodies.Count >= tool.MaxActive)
            {
                return ThrowOutcome.LIMIT_REACHED;
            }

            if (equipped.Activation != Activation.THROW)
            {
                return ThrowOutcome.NOT_A_THROWER;
            }

            Remember();
            var body = new BlackHole(_nextId++, origin);
            _bodies.Add(body);
            CooldownRemainingSeconds = tool.CooldownSeconds;
            id = body.Id;
            _events.Publish(new ToolActivated(tool.Id));
            _events.Publish(new BlackHoleThrown(id));
            return ThrowOutcome.THROWN;
        }

        /// <summary>Moves a flying body; ignores any other id.</summary>
        public void MoveFlying(int id, Vector3 position)
        {
            var body = Find(id);
            if (body != null && body.State == BlackHoleState.FLYING)
            {
                body.Position = position;
            }
        }

        /// <summary>Lands a flying body at <paramref name="position"/> with its full life (rule 3.3.4); ignores any other id.</summary>
        public void Land(int id, Vector3 position)
        {
            var body = Find(id);
            if (body != null && body.State == BlackHoleState.FLYING)
            {
                body.Position = position;
                LandBody(body);
            }
        }

        /// <summary>Advances every body by <paramref name="deltaSeconds"/> (rule 3.3.5); does nothing while paused.</summary>
        public void Tick(double deltaSeconds)
        {
            if (!(deltaSeconds >= 0) || double.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "must be finite and not negative");
            }

            if (_isPaused())
            {
                return;
            }

            CooldownRemainingSeconds = Math.Max(0, CooldownRemainingSeconds - deltaSeconds);
            var banked = 0.0;
            _collapsed.Clear();
            foreach (var body in _bodies)
            {
                body.AgeSeconds += deltaSeconds;
                body.Touched.Clear();
                if (body.State == BlackHoleState.FLYING)
                {
                    if (body.AgeSeconds >= MaxFlightSeconds)
                    {
                        LandBody(body);
                    }

                    continue;
                }

                banked += Pull(body, deltaSeconds);
                body.LifeRemainingSeconds = Math.Max(0, body.LifeRemainingSeconds - deltaSeconds);
                if (body.LifeRemainingSeconds <= 0)
                {
                    _collapsed.Add(body);
                }
            }

            if (banked > 0)
            {
                _state.Lifetime.HairCollected += banked;
                _economy.Bank(banked);
            }

            foreach (var body in _collapsed)
            {
                _bodies.Remove(body);
                _events.Publish(new BlackHoleCollapsed(body.Id));
            }
        }

        /// <summary>Pulls the body's share from every level zone and boss pile in its radius; returns the level hair, the only hair that banks.</summary>
        private double Pull(BlackHole body, double deltaSeconds)
        {
            _candidates.Clear();
            _hair.ZonesIntersecting(body.Position, LastRadius, _candidates);
            var levelCount = _candidates.Count;
            if (_bossHair != null)
            {
                _bossHair.PilesIntersecting(body.Position, LastRadius, _bossCandidates);
                _candidates.AddRange(_bossCandidates);
            }

            var available = 0.0;
            for (var i = 0; i < _candidates.Count; i++)
            {
                available += i < levelCount ? _hair.Remaining(_candidates[i]) : _bossHair!.Remaining(_candidates[i]);
            }

            if (!(available > 0))
            {
                return 0;
            }

            var actual = Math.Min(LastRate * deltaSeconds, available);
            var removed = 0.0;
            for (var i = 0; i < _candidates.Count; i++)
            {
                var zone = _candidates[i];
                var level = i < levelCount;
                var share = actual * (level ? _hair.Remaining(zone) : _bossHair!.Remaining(zone)) / available;
                if (share > 0)
                {
                    if (level)
                    {
                        var taken = _hair.Remove(zone, share);
                        _finds?.Progress(zone, taken);
                        removed += taken;
                    }
                    else
                    {
                        _bossHair!.Remove(zone, share);
                    }

                    body.Touched.Add(zone);
                }
            }

            return removed;
        }

        private void LandBody(BlackHole body)
        {
            Remember();
            body.State = BlackHoleState.ACTIVE;
            body.LifeRemainingSeconds = _lastLifetime;
            _events.Publish(new BlackHoleLanded(body.Id, body.Position));
        }

        /// <summary>The pull radius: the equipped thrower's, or the last thrower's once the tool changes (rule 3.3.6).</summary>
        private double LastRadius => Thrower(out var tool) ? _stats.Effective(StatId.COLLECTION_RADIUS, tool.BaseRadiusMeters) : _lastRadius;

        /// <summary>The pull rate: the equipped thrower's, or the last thrower's once the tool changes.</summary>
        private double LastRate => Thrower(out var tool) ? _stats.Effective(StatId.COLLECTION_RATE, tool.BaseRatePerSecond) : _lastRate;

        /// <summary>Keeps the equipped thrower's values for bodies that outlive it.</summary>
        private void Remember()
        {
            if (Thrower(out var tool))
            {
                _lastRadius = _stats.Effective(StatId.COLLECTION_RADIUS, tool.BaseRadiusMeters);
                _lastRate = _stats.Effective(StatId.COLLECTION_RATE, tool.BaseRatePerSecond);
                _lastLifetime = tool.LifetimeSeconds;
            }
        }

        private bool Thrower(out EquipmentDefinition tool)
        {
            tool = _loadout.Equipped;
            return tool.Activation == Activation.THROW;
        }

        private BlackHole? Find(int id)
        {
            foreach (var body in _bodies)
            {
                if (body.Id == id)
                {
                    return body;
                }
            }

            return null;
        }
    }
}
