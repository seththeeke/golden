using Golden.Core.Definitions;
using Golden.Core.Services;
using Golden.Core.State;

namespace Golden.Core.Persistence
{
    /// <summary>Reads the level's save slot into a state, falling back to the backup or a new game (docs/specs/09-persistence.md rule 3.5).</summary>
    public static class SaveLoader
    {
        private const string Category = "Save";

        /// <summary>Loads the slot <c>definition.Level.SaveSlot</c>; quarantines every damaged file and never throws for damaged text.</summary>
        public static LoadResult Load(GameDefinition definition, ISaveStorage storage, IClock clock, IRandom random, IGameLog log)
        {
            var slot = definition.Level.SaveSlot;
            var main = storage.Read(slot);
            if (main == null)
            {
                return new LoadResult(LoadOutcome.NEW_GAME, GameState.CreateNew(definition, clock, random));
            }

            var loaded = TryRead(main, "Main save", definition, log);
            if (loaded != null)
            {
                return new LoadResult(LoadOutcome.LOADED, loaded);
            }

            storage.Quarantine(slot, SaveFileKind.MAIN, clock.UtcNow);
            var backup = storage.ReadBackup(slot);
            if (backup != null)
            {
                var restored = TryRead(backup, "Backup save", definition, log);
                if (restored != null)
                {
                    return new LoadResult(LoadOutcome.RESTORED_BACKUP, restored);
                }

                storage.Quarantine(slot, SaveFileKind.BACKUP, clock.UtcNow);
            }

            return new LoadResult(LoadOutcome.NEW_AFTER_CORRUPTION, GameState.CreateNew(definition, clock, random));
        }

        private static GameState? TryRead(string text, string fileKind, GameDefinition definition, IGameLog log)
        {
            SaveData data;
            try
            {
                data = SaveJson.ToSaveData(SaveMigrations.Migrate(SaveJson.Parse(text)));
            }
            catch (SaveFormatException e)
            {
                log.Error(Category, $"{fileKind} rejected: {e.Message}");
                return null;
            }

            var validation = SaveValidator.Validate(data, definition);
            if (!validation.IsValid)
            {
                log.Error(Category, $"{fileKind} rejected: {string.Join("; ", validation.Problems)}");
                return null;
            }

            foreach (var line in validation.FixLog)
            {
                log.Warn(Category, line);
            }

            return SaveMapper.ToState(validation.Fixed, definition);
        }
    }
}
