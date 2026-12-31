using System;
using Golden.Core.Persistence;
using Golden.Core.Session;
using Golden.Runtime.Hud;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Persistence
{
    /// <summary>Writes pending saves once a frame and saves on pause, focus loss and quit; shows the load and failure messages (docs/specs/09-persistence.md rules 3.7.1 to 3.7.3).</summary>
    public sealed class SaveLifecycle : MonoBehaviour, IGameRootConsumer
    {
        private const float FailureMessageSeconds = 60f;

        [SerializeField] private PauseController? pause;
        [SerializeField] private HudController? hud;

        private GameSession? _session;
        private IDisposable? _failed;
        private IDisposable? _loaded;
        private float _lastFailureShown = float.NegativeInfinity;

        /// <summary>The load and failure messages shown since binding; for tests.</summary>
        public int MessagesShown { get; private set; }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _failed = session.Events.Subscribe<SaveFailed>(OnSaveFailed);
            _loaded = session.Events.Subscribe<GameLoaded>(OnGameLoaded);
            if (pause != null)
            {
                pause.Paused += OnPaused;
                pause.Exiting += OnExiting;
            }
        }

        /// <summary>Sets the serialized references; for tests and the builders.</summary>
        internal void Configure(PauseController? pauseController, HudController? hudController)
        {
            pause = pauseController;
            hud = hudController;
        }

        private void LateUpdate() => _session?.Saves.Flush();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                _session?.Saves.SaveNow(SaveTrigger.FOCUS_LOST);
            }
        }

        private void OnApplicationQuit() => _session?.Saves.SaveNow(SaveTrigger.QUIT);

        private void OnPaused() => _session?.Saves.RequestSave(SaveTrigger.PAUSE);

        private void OnExiting() => _session?.Saves.SaveNow(SaveTrigger.QUIT);

        private void OnGameLoaded(GameLoaded loaded)
        {
            switch (loaded.Outcome)
            {
                case LoadOutcome.RESTORED_BACKUP:
                    Show(GameText.SaveRestored);
                    break;
                case LoadOutcome.NEW_AFTER_CORRUPTION:
                    Show(GameText.SaveReset);
                    break;
            }
        }

        private void OnSaveFailed(SaveFailed failed)
        {
            if (Time.unscaledTime - _lastFailureShown < FailureMessageSeconds)
            {
                return;
            }

            _lastFailureShown = Time.unscaledTime;
            Show(GameText.SaveFailed);
        }

        private void Show(string text)
        {
            MessagesShown++;
            if (hud != null)
            {
                hud.ShowMessage(text);
            }
        }

        private void Unbind()
        {
            _failed?.Dispose();
            _loaded?.Dispose();
            if (pause != null)
            {
                pause.Paused -= OnPaused;
                pause.Exiting -= OnExiting;
            }
        }

        private void OnDestroy()
        {
            // A last write when the scene unloads, so a reload or Play Mode stop keeps the latest state.
            _session?.Saves.Flush();
            Unbind();
        }
    }
}
