using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Persistence;
using Golden.Core.Session;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// The end of the game (docs/specs/27-final-boss.md rules 3.9.2 to 3.9.6): on <see cref="BossVictory"/> the screen fades to white,
    /// the view cuts to the level's final shot, the title card fades in and out, the credits roll and end with the campaign's stats,
    /// Esc skips them from 3 s in, and the end screen offers New Game and Quit. A save whose campaign is complete opens on the end screen.
    /// </summary>
    public sealed class EndSequence : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The fade to white (rule 3.9.2).</summary>
        public const float WhiteFadeSeconds = 2f;

        /// <summary>The wait on the final shot before the title card (rule 3.9.3).</summary>
        public const float TitleDelaySeconds = 3f;

        /// <summary>The title card's time on screen, its fades included (rule 3.9.3).</summary>
        public const float TitleSeconds = 4f;

        /// <summary>The credits' roll (rule 3.9.3).</summary>
        public const float CreditsSeconds = 30f;

        /// <summary>Esc skips the credits from this far in (rule 3.9.4).</summary>
        public const float SkipAfterSeconds = 3f;

        /// <summary>The white clears off the final shot over this long.</summary>
        private const float RevealSeconds = 1f;

        /// <summary>The title card's fade in and its fade out, each.</summary>
        private const float TitleFadeSeconds = 1f;

        /// <summary>The credits start below the screen and end with their stats this far from the top, in percent of the screen.</summary>
        private const float CreditsEndTopPercent = 20f;

        private const float CreditsStartTopPercent = 100f;

        [SerializeField] private UIDocument? document;
        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private ScreenFader? fader;
        [SerializeField] private Camera? finalCamera;

        private readonly List<string> _statLines = new List<string>();
        private IDisposable? _victory;
        private GameSession? _session;
        private EndStage _stage = EndStage.NONE;
        private float _stageSeconds;
        private bool _ownsInput;
        private bool _leaving;

        private VisualElement? _root;
        private VisualElement? _screen;
        private Label? _title;
        private VisualElement? _credits;
        private VisualElement? _creditStats;
        private Label? _skip;
        private VisualElement? _endScreen;
        private VisualElement? _endStats;

        /// <summary>Where the end stands.</summary>
        public EndStage Stage => _stage;

        /// <summary>True once the view shows the level's final shot.</summary>
        public bool FinalShotActive => finalCamera != null && finalCamera.enabled;

        /// <summary>The title card's opacity, 0 to 1.</summary>
        public float TitleOpacity { get; private set; }

        /// <summary>True while the credits roll.</summary>
        public bool CreditsShowing => _stage == EndStage.CREDITS;

        /// <summary>True while the credits show <c>Esc  Skip</c> and Esc skips them.</summary>
        public bool SkipPromptShowing => _stage == EndStage.CREDITS && _stageSeconds >= SkipAfterSeconds;

        /// <summary>True while the end screen shows.</summary>
        public bool EndScreenShowing => _stage == EndStage.END_SCREEN;

        /// <summary>The three stat lines: campaign time, hair collected and final battle attempts.</summary>
        public IReadOnlyList<string> StatLines => _statLines;

        /// <summary>What New Game calls after starting over: reloads the active scene, which loads a new game.</summary>
        internal Action ReloadHook { get; set; } = ReloadScene;

        /// <summary>What Quit calls after saving; tests replace it so they stay in Play Mode.</summary>
        internal Action QuitHook { get; set; } = QuitApplication;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _victory?.Dispose();
            _session = session;
            _victory = session.Events.Subscribe<BossVictory>(victory => Begin(victory.CampaignSeconds));
            if (session.State.Boss.CampaignComplete)
            {
                FillStats(session.State.ActivePlaytimeSeconds);
                TakeInput();
                ShowFinalShot();
                if (fader != null)
                {
                    fader.Set(Color.white, 0f);
                }

                Enter(EndStage.END_SCREEN);
            }
        }

        /// <summary>Skips the credits to the end screen; does nothing before 3 s into them.</summary>
        public void Skip()
        {
            if (SkipPromptShowing)
            {
                Enter(EndStage.END_SCREEN);
            }
        }

        /// <summary>The New Game button (rule 3.9.5): deletes the save, stops further saves and reloads the scene into a new game; a second call does nothing.</summary>
        public void NewGame()
        {
            if (!EndScreenShowing || _leaving || _session == null)
            {
                return;
            }

            _leaving = true;
            _session.Saves.StartOver();
            ReleaseInput();
            ReloadHook();
        }

        /// <summary>The Quit button (rule 3.9.5): saves, then quits; a second call does nothing.</summary>
        public void Quit()
        {
            if (!EndScreenShowing || _leaving || _session == null)
            {
                return;
            }

            _leaving = true;
            _session.Saves.SaveNow(SaveTrigger.QUIT);
            QuitHook();
        }

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(UIDocument? overlay, PlayerInputReader? reader, PlayerLook? playerLook, ScreenFader? screenFader, Camera? shot)
        {
            document = overlay;
            input = reader;
            look = playerLook;
            fader = screenFader;
            finalCamera = shot;
        }

        private void Begin(double campaignSeconds)
        {
            if (_stage != EndStage.NONE)
            {
                return;
            }

            FillStats(campaignSeconds);
            TakeInput();
            Enter(EndStage.FADING);
            if (fader != null)
            {
                fader.FadeTo(Color.white, WhiteFadeSeconds, OnWhite);
            }
            else
            {
                OnWhite();
            }
        }

        private void OnWhite()
        {
            if (_stage != EndStage.FADING)
            {
                return;
            }

            ShowFinalShot();
            if (fader != null)
            {
                fader.FadeIn(RevealSeconds);
            }

            Enter(EndStage.FINAL_SHOT);
        }

        private void FillStats(double campaignSeconds)
        {
            var state = _session!.State;
            _statLines.Clear();
            _statLines.Add(GameText.CampaignTime(campaignSeconds));
            _statLines.Add(GameText.HairCollected(state.Lifetime.HairCollected + state.Lifetime.BossHairCollected));
            _statLines.Add(GameText.FinalBattleAttempts(state.Boss.Attempts));
        }

        private void TakeInput()
        {
            if (input != null && !_ownsInput)
            {
                _ownsInput = true;
                input.OpenUi(this);
            }
        }

        private void ReleaseInput()
        {
            if (input != null && _ownsInput)
            {
                _ownsInput = false;
                input.CloseUi(this);
            }
        }

        /// <summary>Moves the fixed camera to the level's final shot and shows it in place of the player's view (rule 3.9.2).</summary>
        private void ShowFinalShot()
        {
            var boss = _session?.Definition.Level.Boss;
            if (finalCamera == null || boss == null)
            {
                return;
            }

            var position = boss.FinalShotPosition;
            var euler = boss.FinalShotEulerDegrees;
            finalCamera.transform.SetPositionAndRotation(new Vector3(position.X, position.Y, position.Z), Quaternion.Euler(euler.X, euler.Y, euler.Z));
            finalCamera.enabled = true;
            if (look != null && look.ViewCamera != null)
            {
                look.ViewCamera.enabled = false;
            }
        }

        private void Enter(EndStage stage)
        {
            _stage = stage;
            _stageSeconds = 0f;
            TitleOpacity = 0f;
            ApplyAll();
        }

        private void Update()
        {
            ResolveElements();
            if (_stage == EndStage.NONE || _stage == EndStage.FADING || _stage == EndStage.END_SCREEN)
            {
                return;
            }

            _stageSeconds += Time.deltaTime;
            switch (_stage)
            {
                case EndStage.FINAL_SHOT:
                    if (_stageSeconds >= TitleDelaySeconds)
                    {
                        Enter(EndStage.TITLE);
                    }

                    break;
                case EndStage.TITLE:
                    if (_stageSeconds >= TitleSeconds)
                    {
                        Enter(EndStage.CREDITS);
                        return;
                    }

                    TitleOpacity = Mathf.Clamp01(Mathf.Min(_stageSeconds, TitleSeconds - _stageSeconds) / TitleFadeSeconds);
                    ApplyTitle();
                    break;
                case EndStage.CREDITS:
                    if (_stageSeconds >= CreditsSeconds)
                    {
                        Enter(EndStage.END_SCREEN);
                        return;
                    }

                    if (SkipPromptShowing && input != null && input.Input.UI.Cancel.WasPressedThisFrame())
                    {
                        Skip();
                        return;
                    }

                    ApplyCredits();
                    break;
            }
        }

        private void OnDestroy()
        {
            _victory?.Dispose();
            ReleaseInput();
        }

        private static void ReloadScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        private static void QuitApplication()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        /// <summary>UIDocument rebuilds its tree in its own OnEnable, which can run after Bind, so the screens are built whenever the root changes.</summary>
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
            _screen = Fill(new VisualElement { name = "end-sequence", pickingMode = PickingMode.Ignore });
            root.Add(_screen);

            _title = Text(GameText.TitleCard, 56);
            _title.name = "end-title-card";
            _title.style.position = Position.Absolute;
            _title.style.left = 0f;
            _title.style.right = 0f;
            _title.style.top = Length.Percent(40f);
            _screen.Add(_title);

            _credits = new VisualElement { name = "end-credits", pickingMode = PickingMode.Ignore };
            _credits.style.position = Position.Absolute;
            _credits.style.left = 0f;
            _credits.style.right = 0f;
            _credits.style.alignItems = Align.Center;
            foreach (var line in GameText.CreditsLines)
            {
                _credits.Add(Text(line, 32));
            }

            _creditStats = new VisualElement { pickingMode = PickingMode.Ignore };
            _creditStats.style.marginTop = 48f;
            _creditStats.style.alignItems = Align.Center;
            _credits.Add(_creditStats);
            _screen.Add(_credits);

            _skip = Text(GameText.EscSkip, 22);
            _skip.name = "end-skip";
            _skip.style.position = Position.Absolute;
            _skip.style.right = 24f;
            _skip.style.bottom = 24f;
            _skip.style.unityTextAlign = TextAnchor.MiddleRight;
            _screen.Add(_skip);

            _endScreen = Fill(new VisualElement { name = "end-screen" });
            _endScreen.style.alignItems = Align.Center;
            _endScreen.style.justifyContent = Justify.Center;
            _endScreen.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            _endScreen.Add(Text(GameText.EndTitle, 72));
            _endStats = new VisualElement();
            _endStats.style.marginTop = 24f;
            _endStats.style.marginBottom = 24f;
            _endStats.style.alignItems = Align.Center;
            _endScreen.Add(_endStats);
            _endScreen.Add(EndButton("end-new-game", GameText.NewGame, NewGame));
            _endScreen.Add(EndButton("end-quit", GameText.Quit, Quit));
            _screen.Add(_endScreen);
            ApplyAll();
        }

        private void ApplyAll()
        {
            if (_screen == null)
            {
                return;
            }

            FillStatLabels(_creditStats);
            FillStatLabels(_endStats);
            ApplyTitle();
            ApplyCredits();
            SetShown(_endScreen, EndScreenShowing);
            _screen.pickingMode = EndScreenShowing ? PickingMode.Position : PickingMode.Ignore;
        }

        private void ApplyTitle()
        {
            if (_title != null)
            {
                _title.style.opacity = TitleOpacity;
                SetShown(_title, _stage == EndStage.TITLE);
            }
        }

        private void ApplyCredits()
        {
            SetShown(_credits, CreditsShowing);
            SetShown(_skip, SkipPromptShowing);
            if (_credits != null && CreditsShowing)
            {
                var progress = Mathf.Clamp01(_stageSeconds / CreditsSeconds);
                _credits.style.top = Length.Percent(Mathf.Lerp(CreditsStartTopPercent, CreditsEndTopPercent, progress));
            }
        }

        private void FillStatLabels(VisualElement? parent)
        {
            if (parent == null)
            {
                return;
            }

            parent.Clear();
            foreach (var line in _statLines)
            {
                parent.Add(Text(line, 28));
            }
        }

        private static VisualElement Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;
            return element;
        }

        private static Label Text(string text, float size)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = Color.white;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityTextOutlineWidth = 0.15f;
            label.style.unityTextOutlineColor = Color.black;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        private static Button EndButton(string name, string text, Action onClick)
        {
            var button = new Button(onClick) { name = name, text = text };
            button.style.fontSize = 28;
            button.style.width = 320f;
            button.style.marginTop = 8f;
            return button;
        }

        private static void SetShown(VisualElement? element, bool shown)
        {
            if (element != null)
            {
                element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
