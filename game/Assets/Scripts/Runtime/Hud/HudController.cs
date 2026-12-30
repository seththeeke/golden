using System;
using System.Collections.Generic;
using Golden.Config;
using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Session;
using Golden.Core.Ui;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Hud
{
    /// <summary>The placeholder HUD (docs/specs/10-hud-and-devtools.md rule 3.1): reads simulation state and events and never changes them.</summary>
    public sealed class HudController : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>A message fades out linearly over its last half second (rule 3.1.5).</summary>
        private const double FadeSeconds = 0.5;

        [SerializeField] private UIDocument? document;
        [SerializeField] private HudConfig? config;
        [SerializeField] private PlayerInputReader? input;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private GameSession? _session;
        private MessageQueue? _queue;

        private string _coinsText = string.Empty;
        private string _cleanlinessText = string.Empty;
        private float _cleanlinessPercent;
        private string _playtimeText = string.Empty;
        private long _playtimeWholeSeconds = -1;
        private string _containerText = string.Empty;
        private float _containerPercent;
        private Color _containerColor = BarNormal;
        private string _equipmentText = string.Empty;
        private string? _promptText;
        private bool _promptUsable;
        private bool _crosshairFilled;
        private float _crosshairCooldown;
        private bool _visible = true;

        private VisualElement? _root;
        private Label? _coins;
        private Label? _cleanlinessLabel;
        private VisualElement? _cleanlinessFill;
        private Label? _playtime;
        private Label? _containerLabel;
        private VisualElement? _containerFill;
        private Label? _equipment;
        private VisualElement? _crosshair;
        private VisualElement? _crosshairCooldownRing;
        private Label? _prompt;
        private Label[] _messageLabels = Array.Empty<Label>();

        private static Color BarNormal => new Color32(0xDD, 0xDD, 0xDD, 0xFF);
        private static Color BarAmber => new Color32(0xFF, 0xB3, 0x00, 0xFF);
        private static Color BarRed => new Color32(0xE5, 0x39, 0x35, 0xFF);
        private static Color PromptUsableColor => Color.white;
        private static Color PromptUnusableColor => new Color32(0x9E, 0x9E, 0x9E, 0xFF);

        /// <summary>True while the HUD is shown: whenever the input reader has no UI owner.</summary>
        public bool IsVisible => _visible;

        /// <summary>The coins line.</summary>
        public string CoinsText => _coinsText;

        /// <summary>The cleanliness line.</summary>
        public string CleanlinessText => _cleanlinessText;

        /// <summary>The playtime line.</summary>
        public string PlaytimeText => _playtimeText;

        /// <summary>The container line.</summary>
        public string ContainerText => _containerText;

        /// <summary>The equipment line.</summary>
        public string EquipmentText => _equipmentText;

        /// <summary>The prompt under the crosshair; null when hidden.</summary>
        public string? PromptText => _promptText;

        /// <summary>True when the prompt shows a usable action (white), false when it shows a reason (gray).</summary>
        public bool PromptUsable => _promptUsable;

        /// <summary>True when the crosshair is the filled dot, false for the hollow ring.</summary>
        public bool CrosshairFilled => _crosshairFilled;

        /// <summary>The cooldown ring's scale, 0 when hidden.</summary>
        public float CrosshairCooldown => _crosshairCooldown;

        /// <summary>The live messages, oldest first.</summary>
        public IReadOnlyList<QueuedMessage> Messages
        {
            get
            {
                var queue = Queue;
                return queue != null ? queue.Messages : (IReadOnlyList<QueuedMessage>)Array.Empty<QueuedMessage>();
            }
        }

        private MessageQueue? Queue
        {
            get
            {
                if (_queue == null && config != null)
                {
                    _queue = new MessageQueue(config.MaxMessages, config.MessageSeconds);
                }

                return _queue;
            }
        }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            DisposeSubscriptions();
            _session = session;
            _subscriptions.Add(session.Events.Subscribe<BalanceChanged>(OnBalanceChanged));
            _subscriptions.Add(session.Events.Subscribe<OverallCleanlinessChanged>(OnCleanlinessChanged));
            _subscriptions.Add(session.Events.Subscribe<ContainerChanged>(OnContainerChanged));
            _subscriptions.Add(session.Events.Subscribe<EquipmentEquipped>(OnEquipmentEquipped));
            RefreshCoins();
            RefreshCleanliness();
            RefreshPlaytime();
            RefreshContainer();
            RefreshEquipment();
        }

        /// <summary>Shows <paramref name="text"/> under the crosshair, white when <paramref name="usable"/> and gray otherwise; null hides it.</summary>
        public void SetPrompt(string? text, bool usable)
        {
            if (string.Equals(text, _promptText, StringComparison.Ordinal) && usable == _promptUsable)
            {
                return;
            }

            _promptText = text;
            _promptUsable = usable;
            ApplyPrompt();
        }

        /// <summary>Shows the filled dot or the hollow ring, and the cooldown ring scaled by <paramref name="cooldownFraction"/>, hidden at 0.</summary>
        public void SetCrosshair(bool filled, float cooldownFraction)
        {
            var cooldown = Mathf.Clamp01(cooldownFraction);
            if (filled == _crosshairFilled && cooldown == _crosshairCooldown)
            {
                return;
            }

            _crosshairFilled = filled;
            _crosshairCooldown = cooldown;
            ApplyCrosshair();
        }

        /// <summary>Adds <paramref name="text"/> to the message feed, or refreshes it when already shown.</summary>
        public void ShowMessage(string text)
        {
            var queue = Queue;
            if (queue != null)
            {
                queue.Add(text, Time.unscaledTimeAsDouble);
            }
        }

        private void Update()
        {
            ResolveElements();
            var visible = input == null || !input.HasUiOwner;
            if (visible != _visible)
            {
                _visible = visible;
                ApplyVisibility();
            }

            RefreshPlaytime();
            UpdateMessages();
        }

        private void OnDestroy() => DisposeSubscriptions();

        private void DisposeSubscriptions()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnBalanceChanged(BalanceChanged change) => RefreshCoins();

        private void OnCleanlinessChanged(OverallCleanlinessChanged change) => RefreshCleanliness();

        private void OnContainerChanged(ContainerChanged change) => RefreshContainer();

        private void OnEquipmentEquipped(EquipmentEquipped change) => RefreshEquipment();

        private void RefreshCoins()
        {
            if (_session == null)
            {
                return;
            }

            _coinsText = CoinFormat.Format(_session.Economy.BalanceCoins, _session.Definition.Economy.CurrencyName);
            SetLabel(_coins, _coinsText);
        }

        private void RefreshCleanliness()
        {
            if (_session == null)
            {
                return;
            }

            var overall = _session.Hair.OverallCleanliness;
            _cleanlinessText = GameText.Cleanliness(overall);
            _cleanlinessPercent = (float)GameText.WholePercent(overall);
            SetLabel(_cleanlinessLabel, _cleanlinessText);
            SetFill(_cleanlinessFill, _cleanlinessPercent);
        }

        private void RefreshPlaytime()
        {
            if (_session == null)
            {
                return;
            }

            var seconds = _session.State.ActivePlaytimeSeconds;
            var whole = (long)Math.Floor(seconds);
            if (whole == _playtimeWholeSeconds)
            {
                return;
            }

            _playtimeWholeSeconds = whole;
            _playtimeText = PlaytimeFormat.Format(seconds);
            SetLabel(_playtime, _playtimeText);
        }

        private void RefreshContainer()
        {
            if (_session == null)
            {
                return;
            }

            var container = _session.Container;
            var fill = container.FillFraction;
            _containerText = GameText.ContainerLabel(container.Current.DisplayName, container.ContentsHair, container.CapacityHair);
            _containerPercent = (float)(Math.Max(0.0, Math.Min(1.0, fill)) * 100.0);
            _containerColor = BarColor(fill);
            SetLabel(_containerLabel, _containerText);
            ApplyContainerFill();
        }

        private void RefreshEquipment()
        {
            if (_session == null)
            {
                return;
            }

            _equipmentText = GameText.EquipmentLabel(_session.Loadout.Equipped);
            SetLabel(_equipment, _equipmentText);
        }

        private Color BarColor(double fill)
        {
            if (config == null)
            {
                return BarNormal;
            }

            if (fill >= config.ContainerRedAt)
            {
                return BarRed;
            }

            return fill >= config.ContainerAmberAt ? BarAmber : BarNormal;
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
            _coins = root.Q<Label>("coins");
            _cleanlinessLabel = root.Q<Label>("cleanliness-label");
            _cleanlinessFill = root.Q<VisualElement>("cleanliness-fill");
            _playtime = root.Q<Label>("playtime");
            _containerLabel = root.Q<Label>("container-label");
            _containerFill = root.Q<VisualElement>("container-fill");
            _equipment = root.Q<Label>("equipment");
            _crosshair = root.Q<VisualElement>("crosshair");
            _crosshairCooldownRing = root.Q<VisualElement>("crosshair-cooldown");
            _prompt = root.Q<Label>("prompt");
            BuildMessageLabels(root.Q<VisualElement>("messages"));
            ApplyAll();
        }

        private void BuildMessageLabels(VisualElement? messages)
        {
            var queue = Queue;
            if (messages == null || queue == null || config == null)
            {
                _messageLabels = Array.Empty<Label>();
                return;
            }

            messages.Clear();
            _messageLabels = new Label[config.MaxMessages];
            for (var i = 0; i < _messageLabels.Length; i++)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("hud-text");
                label.AddToClassList("hud-message");
                label.style.display = DisplayStyle.None;
                messages.Add(label);
                _messageLabels[i] = label;
            }
        }

        private void ApplyAll()
        {
            SetLabel(_coins, _coinsText);
            SetLabel(_cleanlinessLabel, _cleanlinessText);
            SetFill(_cleanlinessFill, _cleanlinessPercent);
            SetLabel(_playtime, _playtimeText);
            SetLabel(_containerLabel, _containerText);
            ApplyContainerFill();
            SetLabel(_equipment, _equipmentText);
            ApplyCrosshair();
            ApplyPrompt();
            ApplyVisibility();
            UpdateMessages();
        }

        private void ApplyVisibility()
        {
            if (_root != null)
            {
                _root.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void ApplyContainerFill()
        {
            SetFill(_containerFill, _containerPercent);
            if (_containerFill != null)
            {
                _containerFill.style.backgroundColor = _containerColor;
            }
        }

        private void ApplyCrosshair()
        {
            if (_crosshair != null)
            {
                _crosshair.EnableInClassList("crosshair--filled", _crosshairFilled);
                _crosshair.EnableInClassList("crosshair--hollow", !_crosshairFilled);
            }

            if (_crosshairCooldownRing != null)
            {
                _crosshairCooldownRing.style.display = _crosshairCooldown > 0f ? DisplayStyle.Flex : DisplayStyle.None;
                _crosshairCooldownRing.style.scale = new Scale(new Vector2(_crosshairCooldown, _crosshairCooldown));
            }
        }

        private void ApplyPrompt()
        {
            if (_prompt == null)
            {
                return;
            }

            if (_promptText == null)
            {
                _prompt.style.display = DisplayStyle.None;
                return;
            }

            _prompt.text = _promptText;
            _prompt.style.color = _promptUsable ? PromptUsableColor : PromptUnusableColor;
            _prompt.style.display = DisplayStyle.Flex;
        }

        private void UpdateMessages()
        {
            var queue = Queue;
            if (queue == null)
            {
                return;
            }

            var now = Time.unscaledTimeAsDouble;
            queue.Prune(now);
            var messages = queue.Messages;
            for (var i = 0; i < _messageLabels.Length; i++)
            {
                var label = _messageLabels[i];
                if (i < messages.Count)
                {
                    var message = messages[i];
                    label.text = message.Text;
                    label.style.opacity = (float)Math.Min(1.0, Math.Max(0.0, (message.ExpiresAtSeconds - now) / FadeSeconds));
                    label.style.display = DisplayStyle.Flex;
                }
                else
                {
                    label.style.display = DisplayStyle.None;
                }
            }
        }

        private static void SetLabel(Label? label, string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }

        private static void SetFill(VisualElement? fill, float percent)
        {
            if (fill != null)
            {
                fill.style.width = Length.Percent(percent);
            }
        }
    }
}
