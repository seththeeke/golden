using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Events;
using Golden.Core.Market;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.State;

namespace Golden.Core.Persistence
{
    /// <summary>Writes the session's state to its save slot after meaningful actions and every autosave interval (docs/specs/09-persistence.md rule 3.6).</summary>
    public sealed class SaveSystem
    {
        private const string Category = "Save";

        private readonly string _slot;
        private readonly double _autosaveIntervalSeconds;
        private readonly GameState _state;
        private readonly ISaveStorage _storage;
        private readonly IClock _clock;
        private readonly IGameLog _log;
        private readonly IGameEvents _events;
        private SaveTrigger? _pending;
        private double _sinceAutosaveSeconds;
        private bool _stopped;

        /// <summary>Subscribes to deposits, purchases and equips, and saves at once on <see cref="BossVictory"/> (docs/specs/27-final-boss.md rule 3.9.1).</summary>
        public SaveSystem(GameDefinition definition, GameState state, GameServices services, IGameEvents events)
        {
            _slot = definition.Level.SaveSlot;
            _autosaveIntervalSeconds = definition.Persistence.AutosaveIntervalSeconds;
            _state = state;
            _storage = services.SaveStorage;
            _clock = services.Clock;
            _log = services.Log;
            _events = events;
            events.Subscribe<HairDeposited>(_ => RequestSave(SaveTrigger.DEPOSIT));
            events.Subscribe<ItemPurchased>(_ => RequestSave(SaveTrigger.PURCHASE));
            events.Subscribe<EquipmentEquipped>(_ => RequestSave(SaveTrigger.EQUIP));
            events.Subscribe<BossVictory>(_ => SaveNow(SaveTrigger.VICTORY));
        }

        /// <summary>True after <see cref="StartOver"/>: the session writes nothing more.</summary>
        public bool IsStopped => _stopped;

        /// <summary>True when a save was requested and not yet written.</summary>
        public bool IsPending => _pending.HasValue;

        /// <summary>Marks a save pending; the first trigger since the last write is kept.</summary>
        public void RequestSave(SaveTrigger trigger)
        {
            _pending ??= trigger;
        }

        /// <summary>Writes once when a save is pending and clears it. The shell calls it once per frame.</summary>
        public void Flush()
        {
            if (_pending is { } trigger)
            {
                _pending = null;
                Write(trigger);
            }
        }

        /// <summary>Writes immediately and clears any pending save.</summary>
        public void SaveNow(SaveTrigger trigger)
        {
            _pending = null;
            Write(trigger);
        }

        /// <summary>Deletes the slot's save and backup and stops every later write of this session, so the reload that follows starts a new game (rule 3.6.6). A failed delete publishes <see cref="SaveFailed"/>; writes stop either way.</summary>
        public void StartOver()
        {
            _stopped = true;
            _pending = null;
            try
            {
                _storage.Delete(_slot);
            }
            catch (SaveStorageException e)
            {
                _events.Publish(new SaveFailed(_slot, e.Message));
                _log.Error(Category, e.Message);
                return;
            }

            _log.Info(Category, $"Deleted the {_slot} save to start over");
            _events.Publish(new SaveDeleted(_slot));
        }

        /// <summary>Advances the autosave timer; at the interval it requests an <see cref="SaveTrigger.AUTOSAVE"/> and restarts.</summary>
        public void Tick(double deltaSeconds)
        {
            _sinceAutosaveSeconds += deltaSeconds;
            if (_sinceAutosaveSeconds >= _autosaveIntervalSeconds)
            {
                _sinceAutosaveSeconds = 0;
                RequestSave(SaveTrigger.AUTOSAVE);
            }
        }

        private void Write(SaveTrigger trigger)
        {
            if (_stopped)
            {
                return;
            }

            var text = SaveJson.Serialize(SaveMapper.ToSave(_state, _clock.UtcNow));
            try
            {
                _storage.WriteAtomic(_slot, text);
            }
            catch (SaveStorageException e)
            {
                _events.Publish(new SaveFailed(_slot, e.Message));
                _log.Error(Category, e.Message);
                return;
            }

            _events.Publish(new GameSaved(_slot, trigger));
        }
    }
}
