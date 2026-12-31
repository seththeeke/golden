using System;
using Golden.Core.Session;
using Golden.Runtime.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Player
{
    /// <summary>Pauses and resumes the game and shows the pause menu and its help page (docs/specs/02-player-controller.md section 3.5).</summary>
    public sealed class PauseController : MonoBehaviour, IGameRootConsumer
    {
        [SerializeField] private UIDocument? document;
        [SerializeField] private PlayerInputReader? input;

        private GameSession? _session;
        private bool _isPaused;
        private bool _helpShowing;
        private bool _exiting;
        private float _timeScaleBeforePause = 1f;
        private int _pausedFrame;
        private Button? _pendingFocus;

        private VisualElement? _root;
        private VisualElement? _screen;
        private VisualElement? _mainPage;
        private VisualElement? _helpPage;
        private Button? _resume;
        private Button? _help;
        private Button? _back;

        /// <summary>Raised when the game pauses.</summary>
        public event Action? Paused;

        /// <summary>Raised when the game resumes.</summary>
        public event Action? Resumed;

        /// <summary>Raised by Save and Exit before the application quits (rule 3.5.5).</summary>
        public event Action? Exiting;

        /// <summary>True while the game is paused and the menu shows.</summary>
        public bool IsPaused => _isPaused;

        /// <summary>True while the help page replaces the menu's buttons.</summary>
        public bool HelpShowing => _helpShowing;

        /// <summary>What Save and Exit calls after raising <see cref="Exiting"/>; tests replace it so they stay in Play Mode.</summary>
        internal Action QuitHook { get; set; } = QuitApplication;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
        }

        /// <summary>Pauses the session and time, hands input to the menu and shows it with Resume focused (rules 3.5.1 and 3.5.6); does nothing when already paused.</summary>
        public void Pause()
        {
            if (_isPaused)
            {
                return;
            }

            _isPaused = true;
            _helpShowing = false;
            _pausedFrame = Time.frameCount;
            _timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
            if (_session != null)
            {
                _session.Paused = true;
            }

            if (input != null)
            {
                input.OpenUi(this);
            }

            ResolveElements();
            ApplyVisibility();
            _pendingFocus = _resume;
            Paused?.Invoke();
        }

        /// <summary>Hides the menu, restores time and the session and gives input back (rule 3.5.3); does nothing when not paused.</summary>
        public void Resume()
        {
            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;
            _helpShowing = false;
            _pendingFocus = null;
            ReleaseFocus();
            Time.timeScale = _timeScaleBeforePause;
            if (_session != null)
            {
                _session.Paused = false;
            }

            if (input != null)
            {
                input.CloseUi(this);
            }

            ApplyVisibility();
            Resumed?.Invoke();
        }

        /// <summary>Replaces the buttons with the help page and focuses Back (rule 3.5.4); does nothing when not paused.</summary>
        public void ShowHelp()
        {
            if (!_isPaused)
            {
                return;
            }

            _helpShowing = true;
            ApplyVisibility();
            _pendingFocus = _back;
        }

        /// <summary>Returns from the help page to the buttons and focuses Help (rule 3.5.4); does nothing when not paused.</summary>
        public void ShowMain()
        {
            if (!_isPaused)
            {
                return;
            }

            _helpShowing = false;
            ApplyVisibility();
            _pendingFocus = _help;
        }

        /// <summary>Raises <see cref="Exiting"/>, then quits (rule 3.5.5); a second call does nothing.</summary>
        public void SaveAndExit()
        {
            if (_exiting)
            {
                return;
            }

            _exiting = true;
            Exiting?.Invoke();
            QuitHook();
        }

        /// <summary>Pauses when the window loses focus and the game is not already paused (rule 3.5.7).</summary>
        internal void OnFocusChanged(bool hasFocus)
        {
            if (!hasFocus && !_isPaused)
            {
                Pause();
            }
        }

        private void Update()
        {
            ResolveElements();
            if (input != null)
            {
                if (!_isPaused)
                {
                    if (input.Input.Gameplay.Pause.WasPressedThisFrame())
                    {
                        Pause();
                    }
                }
                else if (Time.frameCount > _pausedFrame && input.Input.UI.Cancel.WasPressedThisFrame())
                {
                    if (_helpShowing)
                    {
                        ShowMain();
                    }
                    else
                    {
                        Resume();
                    }
                }
            }

            TryFocus();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Batch-mode test runs have no window focus to lose; a pause there would stall every other test.
            if (!Application.isBatchMode)
            {
                OnFocusChanged(hasFocus);
            }
        }

        private void OnDestroy()
        {
            if (!_isPaused)
            {
                return;
            }

            Time.timeScale = _timeScaleBeforePause;
            if (input != null)
            {
                input.CloseUi(this);
            }
        }

        private static void QuitApplication()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        /// <summary>Focuses the pending button once the panel has laid it out and shows it.</summary>
        private void TryFocus()
        {
            if (_pendingFocus == null || _pendingFocus.focusController == null)
            {
                return;
            }

            _pendingFocus.Focus();
            if (_pendingFocus.focusController.focusedElement == _pendingFocus)
            {
                _pendingFocus = null;
            }
        }

        /// <summary>Blurs the focused element when it belongs to this menu, so Enter cannot press a hidden button.</summary>
        private void ReleaseFocus()
        {
            if (_screen?.focusController?.focusedElement is VisualElement focused && _screen.Contains(focused))
            {
                focused.Blur();
            }
        }

        /// <summary>UIDocument rebuilds its tree in its own OnEnable, which can run after Bind, so the elements are looked up whenever the root changes.</summary>
        private void ResolveElements()
        {
            if (document == null)
            {
                return;
            }

            var root = document.rootVisualElement;
            if (root == null || root == _root)
            {
                return;
            }

            _root = root;
            _screen = root.Q<VisualElement>("pause-screen");
            _mainPage = root.Q<VisualElement>("pause-main");
            _helpPage = root.Q<VisualElement>("pause-help");
            SetText(root.Q<Label>("title"), GameText.PauseTitle);
            SetText(root.Q<Label>("help-title"), GameText.HelpTitle);
            _resume = WireButton(root.Q<Button>("resume"), GameText.PauseResume, Resume);
            _help = WireButton(root.Q<Button>("help"), GameText.PauseHelp, ShowHelp);
            WireButton(root.Q<Button>("save-and-exit"), GameText.PauseSaveAndExit, SaveAndExit);
            _back = WireButton(root.Q<Button>("back"), GameText.HelpBack, ShowMain);

            var lines = root.Q<VisualElement>("help-lines");
            if (lines != null)
            {
                lines.Clear();
                foreach (var line in GameText.HelpLines)
                {
                    var label = new Label(line);
                    label.AddToClassList("pause-text");
                    label.AddToClassList("pause-help-line");
                    lines.Add(label);
                }
            }

            if (_isPaused)
            {
                _pendingFocus = _helpShowing ? _back : _resume;
            }

            ApplyVisibility();
        }

        private static void SetText(Label? label, string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }

        private static Button? WireButton(Button? button, string text, Action onClick)
        {
            if (button != null)
            {
                button.text = text;
                button.clicked += onClick;
            }

            return button;
        }

        private void ApplyVisibility()
        {
            SetDisplay(_screen, _isPaused);
            SetDisplay(_mainPage, !_helpShowing);
            SetDisplay(_helpPage, _helpShowing);
        }

        private static void SetDisplay(VisualElement? element, bool shown)
        {
            if (element != null)
            {
                element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
