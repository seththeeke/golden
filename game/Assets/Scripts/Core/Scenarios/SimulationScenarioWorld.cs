using System;
using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Persistence;
using Golden.Core.Session;
using Golden.Core.Testing;

namespace Golden.Core.Scenarios
{
    /// <summary>Runs scenario steps straight against a <see cref="GameSession"/> in EditMode (docs/specs/11-playground.md rule 3.3.2). Walking passes at once and stations have no position.</summary>
    public sealed class SimulationScenarioWorld : IScenarioWorld
    {
        /// <summary>The station whose action deposits the container.</summary>
        public const string GarbageBinStationId = "garbage-bin";

        /// <summary>The station whose action opens the market; in the simulation it does nothing.</summary>
        public const string PantryStationId = "pantry";

        private const double HitDistanceMeters = 1.0;

        private readonly GameDefinition _definition;
        private readonly GameServices _services;
        private ZoneId? _target;
        private double _frameSeconds;

        /// <summary>Builds a session for <paramref name="definition"/> with one set of <see cref="TestDefinitions.Services"/>, whose save storage every reload reuses.</summary>
        public SimulationScenarioWorld(GameDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _services = TestDefinitions.Services();
            Session = TestDefinitions.Session(definition, _services);
        }

        /// <inheritdoc/>
        public GameSession Session { get; private set; }

        /// <inheritdoc/>
        public Vector3 PlayerPosition { get; private set; }

        /// <summary>Ticks the session by <paramref name="deltaSeconds"/>, which later hold frames of this update use.</summary>
        public void Advance(double deltaSeconds)
        {
            _frameSeconds = deltaSeconds;
            Session.Tick(deltaSeconds);
        }

        /// <summary>Deletes the level's save and builds a session with a new state; the player returns to the origin with no target.</summary>
        public StepStatus NewGame()
        {
            _services.SaveStorage.Delete(_definition.Level.SaveSlot);
            Session = TestDefinitions.Session(_definition, _services);
            _target = null;
            PlayerPosition = Vector3.Zero;
            return StepStatus.PASSED;
        }

        /// <summary>Places the player at <paramref name="destination"/>.</summary>
        public StepStatus WalkTo(Vector3 destination)
        {
            PlayerPosition = destination;
            return StepStatus.PASSED;
        }

        /// <summary>Aims later requests at <paramref name="zone"/>; throws for a zone the level does not hold.</summary>
        public void SetTarget(ZoneId zone)
        {
            if (!_definition.Level.Zones.Contains(zone))
            {
                throw new ArgumentException($"The level has no zone {zone}.", nameof(zone));
            }

            _target = zone;
        }

        /// <summary><c>Collect(USE)</c> at the target: <see cref="StepStatus.PASSED"/> when it collected, <see cref="StepStatus.RUNNING"/> while cooling down, <see cref="StepStatus.FAILED"/> otherwise or with no target.</summary>
        public StepStatus Use()
        {
            if (_target == null)
            {
                return StepStatus.FAILED;
            }

            return Session.Collection.Collect(Request(RequestKind.USE, 0)).Outcome switch
            {
                CollectionOutcome.COLLECTED => StepStatus.PASSED,
                CollectionOutcome.COOLING_DOWN => StepStatus.RUNNING,
                _ => StepStatus.FAILED,
            };
        }

        /// <summary><c>Collect(HOLD_FRAME)</c> at the target for this update's seconds: <see cref="StepStatus.PASSED"/> when it collected or the container is full. Not held ends the hold and passes.</summary>
        public StepStatus HoldFrame(bool held)
        {
            if (!held)
            {
                Session.Collection.EndHold();
                return StepStatus.PASSED;
            }

            if (_target == null)
            {
                return StepStatus.FAILED;
            }

            var outcome = Session.Collection.Collect(Request(RequestKind.HOLD_FRAME, _frameSeconds)).Outcome;
            return outcome == CollectionOutcome.COLLECTED || outcome == CollectionOutcome.CONTAINER_FULL ? StepStatus.PASSED : StepStatus.FAILED;
        }

        /// <summary><c>garbage-bin</c> deposits; <c>pantry</c> does nothing; any other station fails.</summary>
        public StepStatus Interact(string stationId)
        {
            switch (stationId)
            {
                case GarbageBinStationId:
                    Session.Economy.Deposit();
                    return StepStatus.PASSED;
                case PantryStationId:
                    return StepStatus.PASSED;
                default:
                    return StepStatus.FAILED;
            }
        }

        /// <summary>Passes when <c>Purchase</c> returned <see cref="PurchaseOutcome.PURCHASED"/>.</summary>
        public StepStatus Buy(CatalogItemId item) =>
            Session.Market.Purchase(item).Outcome == PurchaseOutcome.PURCHASED ? StepStatus.PASSED : StepStatus.FAILED;

        /// <summary>Passes when the tool is owned and now equipped.</summary>
        public StepStatus Equip(EquipmentId equipment) =>
            Session.Loadout.Equip(equipment) == EquipResult.NOT_OWNED ? StepStatus.FAILED : StepStatus.PASSED;

        /// <summary>Saves now and builds a new session from <see cref="SaveLoader.Load"/> on the same storage; fails unless the save was loaded.</summary>
        public StepStatus SaveAndReload()
        {
            Session.Saves.SaveNow(SaveTrigger.MANUAL);
            var loaded = SaveLoader.Load(_definition, _services.SaveStorage, _services.Clock, _services.Random, _services.Log);
            if (loaded.Outcome != LoadOutcome.LOADED)
            {
                return StepStatus.FAILED;
            }

            Session = new GameSession(_definition, loaded.State, _services);
            return StepStatus.PASSED;
        }

        /// <summary>Passes when <see cref="Hair.HairWorld.IsBlocking"/> equals <paramref name="blocked"/>.</summary>
        public StepStatus CheckBlocked(ZoneId zone, bool blocked, out string detail)
        {
            var actual = Session.Hair.IsBlocking(zone);
            detail = actual == blocked ? string.Empty : $"{zone} {(actual ? "blocks" : "does not block")} the player";
            return actual == blocked ? StepStatus.PASSED : StepStatus.FAILED;
        }

        /// <summary>The origin for <c>garbage-bin</c> and <c>pantry</c>: the simulation has no station positions. Throws for any other station.</summary>
        public Vector3 StationPosition(string stationId)
        {
            if (stationId != GarbageBinStationId && stationId != PantryStationId)
            {
                throw new ArgumentException($"There is no station {stationId}.", nameof(stationId));
            }

            return Vector3.Zero;
        }

        private CollectionRequest Request(RequestKind kind, double deltaSeconds)
        {
            var center = _definition.Level.Zones[_target!.Value].Center;
            return new CollectionRequest(kind, deltaSeconds, _target, HitDistanceMeters, center);
        }
    }
}
