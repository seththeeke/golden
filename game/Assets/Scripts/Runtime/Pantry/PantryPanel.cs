using System;
using System.Collections.Generic;
using Golden.Core.Economy;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Session;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Pantry
{
    /// <summary>The pantry's shopping panel (docs/specs/08-pantry-and-upgrades.md rules 3.3.2 to 3.3.6): reads the market and the economy and buys through <see cref="MarketSystem.Purchase"/>.</summary>
    public sealed class PantryPanel : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How long a bought row flashes (rule 3.3.5).</summary>
        private const float FlashSeconds = 0.3f;

        private const string LabelSeparator = " | ";

        [SerializeField] private UIDocument? document;
        [SerializeField] private PlayerInputReader? input;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<CatalogItemId, PantryRow> _rows = new Dictionary<CatalogItemId, PantryRow>();
        private readonly List<Button> _tabs = new List<Button>();
        private GameSession? _session;
        private bool _isOpen;
        private int _openedFrame;
        private string _selectedCategory = string.Empty;
        private string _balanceText = string.Empty;
        private CatalogItemId? _flashId;
        private float _flashRemaining;

        private VisualElement? _tabList;
        private VisualElement? _rowList;
        private VisualElement? _root;
        private VisualElement? _panel;
        private Label? _balance;

        private static Color FlashColor => new Color32(0x3A, 0x7D, 0x44, 0xFF);

        /// <summary>Raised with true when the panel opens and false when it closes.</summary>
        public event Action<bool>? Toggled;

        /// <summary>The <c>PanelToggled.Panel</c> name this panel publishes (docs/specs/12-audio-feedback.md rule 3.3.3).</summary>
        public const string PanelName = "pantry";

        /// <summary>True while the panel is shown.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>The category whose offers the panel lists; empty before the first open.</summary>
        public string SelectedCategory => _selectedCategory;

        /// <summary>The balance line at the top of the panel.</summary>
        public string BalanceText => _balanceText;

        /// <summary>The tab captions, in <see cref="MarketSystem.Categories"/> order.</summary>
        public IReadOnlyList<string> TabNames
        {
            get
            {
                var names = new List<string>(_tabs.Count);
                foreach (var tab in _tabs)
                {
                    names.Add(tab.text);
                }

                return names;
            }
        }

        /// <summary>True while a bought row shows its flash.</summary>
        internal bool IsFlashing => _flashRemaining > 0f;

        private VisualElement TabList => _tabList ??= NewContainer("pantry-tab-list");

        private VisualElement RowList => _rowList ??= NewContainer("pantry-row-list");

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            DisposeSubscriptions();
            _session = session;
            _subscriptions.Add(session.Events.Subscribe<BalanceChanged>(OnBalanceChanged));
            _subscriptions.Add(session.Events.Subscribe<ItemPurchased>(OnItemPurchased));
            Refresh();
        }

        /// <summary>Shows the panel on its first category tab and hands input to it (rule 3.3.2); does nothing when already open.</summary>
        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            _openedFrame = Time.frameCount;
            if (input != null)
            {
                input.OpenUi(this);
            }

            var categories = _session != null ? _session.Market.Categories() : (IReadOnlyList<string>)Array.Empty<string>();
            SelectCategory(categories.Count > 0 ? categories[0] : string.Empty);
            ApplyVisibility();
            Toggled?.Invoke(true);
            _session?.Events.Publish(new Golden.Core.Shell.PanelToggled(PanelName, true));
        }

        /// <summary>Hides the panel and gives input back (rule 3.3.6); does nothing when already closed.</summary>
        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            if (input != null)
            {
                input.CloseUi(this);
            }

            ApplyVisibility();
            Toggled?.Invoke(false);
            _session?.Events.Publish(new Golden.Core.Shell.PanelToggled(PanelName, false));
        }

        /// <summary>Lists the offers of <paramref name="category"/>.</summary>
        public void SelectCategory(string category)
        {
            _selectedCategory = category ?? string.Empty;
            Refresh();
        }

        /// <summary>The Buy button's handler (rule 3.3.5): success refreshes and flashes the row, failure shows the reason under it.</summary>
        public void ClickBuy(CatalogItemId id)
        {
            if (_session == null)
            {
                return;
            }

            var market = _session.Market;
            var result = market.Purchase(id);
            if (result.Outcome == PurchaseOutcome.PURCHASED)
            {
                _flashId = id;
                _flashRemaining = FlashSeconds;
                Refresh();
                return;
            }

            var prerequisiteName = result.MissingPrerequisite.HasValue ? market.Describe(result.MissingPrerequisite.Value).DisplayName : string.Empty;
            if (_rows.TryGetValue(id, out var row))
            {
                row.ShowFailure(GameText.PurchaseFailure(result, prerequisiteName));
            }
        }

        /// <summary>Every visible label of the offer's row joined by <c> | </c>; empty when the row is not listed.</summary>
        public string RowText(CatalogItemId id) => _rows.TryGetValue(id, out var row) ? row.Text(LabelSeparator) : string.Empty;

        private void Update()
        {
            ResolveElements();
            if (_isOpen && input != null && Time.frameCount > _openedFrame)
            {
                var ui = input.Input.UI;
                if (ui.Cancel.WasPressedThisFrame() || ui.Interact.WasPressedThisFrame())
                {
                    Close();
                }
            }

            if (_flashRemaining > 0f)
            {
                _flashRemaining -= Time.unscaledDeltaTime;
                if (_flashRemaining <= 0f)
                {
                    _flashRemaining = 0f;
                    _flashId = null;
                }

                ApplyFlash();
            }
        }

        private void OnDestroy()
        {
            DisposeSubscriptions();
            if (_isOpen && input != null)
            {
                input.CloseUi(this);
            }
        }

        private void DisposeSubscriptions()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnBalanceChanged(BalanceChanged change) => RefreshIfOpen();

        private void OnItemPurchased(ItemPurchased purchase) => RefreshIfOpen();

        private void RefreshIfOpen()
        {
            if (_isOpen)
            {
                Refresh();
            }
        }

        /// <summary>Rebuilds the balance, the tabs and the rows of the selected category; clears any failure line.</summary>
        private void Refresh()
        {
            _rows.Clear();
            _tabs.Clear();
            TabList.Clear();
            RowList.Clear();
            if (_session == null)
            {
                return;
            }

            _balanceText = CoinFormat.Format(_session.Economy.BalanceCoins, _session.Definition.Economy.CurrencyName);
            if (_balance != null)
            {
                _balance.text = _balanceText;
            }

            var market = _session.Market;
            foreach (var category in market.Categories())
            {
                var tab = new Button(() => SelectCategory(category)) { text = category };
                tab.AddToClassList("pantry-tab");
                tab.EnableInClassList("pantry-tab--selected", string.Equals(category, _selectedCategory, StringComparison.Ordinal));
                TabList.Add(tab);
                _tabs.Add(tab);
            }

            foreach (var offer in market.DescribeAll())
            {
                if (!string.Equals(offer.Category, _selectedCategory, StringComparison.Ordinal))
                {
                    continue;
                }

                var row = new PantryRow(offer, StatusLine(market, offer), PriceLine(offer), () => ClickBuy(offer.Id));
                _rows[offer.Id] = row;
                RowList.Add(row.Root);
            }

            ApplyFlash();
        }

        private static string StatusLine(MarketSystem market, OfferDescription offer)
        {
            if (offer.Status == OfferStatus.LOCKED && offer.LockedBy.HasValue)
            {
                return GameText.Requires(market.Describe(offer.LockedBy.Value).DisplayName);
            }

            return offer.Status == OfferStatus.UNAVAILABLE ? GameText.Refusal(offer.Refusal) : string.Empty;
        }

        private static string PriceLine(OfferDescription offer)
        {
            if (offer.NextCostCoins.HasValue)
            {
                return GameText.Price(offer.NextCostCoins.Value);
            }

            return offer.MaxLevel == 1 ? GameText.Owned : GameText.Maxed;
        }

        private void ApplyFlash()
        {
            foreach (var pair in _rows)
            {
                var flashing = _flashId.HasValue && pair.Key == _flashId.Value && _flashRemaining > 0f;
                pair.Value.Root.style.backgroundColor = flashing ? new StyleColor(FlashColor) : new StyleColor(StyleKeyword.Null);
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
            _panel = root.Q<VisualElement>("pantry");
            _balance = root.Q<Label>("balance");
            var title = root.Q<Label>("title");
            if (title != null)
            {
                title.text = GameText.PantryTitle;
            }

            var footer = root.Q<Label>("footer");
            if (footer != null)
            {
                footer.text = GameText.PantryClose;
            }

            if (_balance != null)
            {
                _balance.text = _balanceText;
            }

            var tabs = root.Q<VisualElement>("tabs");
            if (tabs != null)
            {
                tabs.Add(TabList);
            }

            var rows = root.Q<ScrollView>("rows");
            if (rows != null)
            {
                rows.Add(RowList);
            }

            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (_panel != null)
            {
                _panel.style.display = _isOpen ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static VisualElement NewContainer(string className)
        {
            var container = new VisualElement();
            container.AddToClassList(className);
            return container;
        }

        /// <summary>One offer's row: its labels, its Buy button and the failure line under it.</summary>
        private sealed class PantryRow
        {
            private readonly List<Label> _labels = new List<Label>();
            private readonly Label _failure;

            public PantryRow(OfferDescription offer, string statusLine, string priceLine, Action buy)
            {
                Root = new VisualElement();
                Root.AddToClassList("pantry-row");
                var main = new VisualElement();
                main.AddToClassList("pantry-row-main");
                var info = new VisualElement();
                info.AddToClassList("pantry-row-info");
                var side = new VisualElement();
                side.AddToClassList("pantry-row-side");
                main.Add(info);
                main.Add(side);
                Root.Add(main);

                AddLabel(info, offer.DisplayName, "pantry-row-name");
                AddLabel(info, offer.Description, "pantry-row-description");
                if (offer.MaxLevel > 1)
                {
                    AddLabel(info, GameText.LevelLine(offer.Level, offer.MaxLevel), "pantry-row-detail");
                }

                AddLabel(info, GameText.EffectLine(offer.Effect), "pantry-row-detail");
                AddLabel(info, statusLine, "pantry-row-status");
                AddLabel(side, priceLine, "pantry-row-price");

                var button = new Button(buy) { text = GameText.Buy };
                button.AddToClassList("pantry-buy");
                button.SetEnabled(offer.Status == OfferStatus.AVAILABLE);
                side.Add(button);

                _failure = new Label();
                _failure.AddToClassList("pantry-text");
                _failure.AddToClassList("pantry-row-failure");
                _failure.style.display = DisplayStyle.None;
                Root.Add(_failure);
            }

            public VisualElement Root { get; }

            public void ShowFailure(string text)
            {
                _failure.text = text;
                _failure.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            public string Text(string separator)
            {
                var parts = new List<string>(_labels.Count + 1);
                foreach (var label in _labels)
                {
                    parts.Add(label.text);
                }

                if (!string.IsNullOrEmpty(_failure.text))
                {
                    parts.Add(_failure.text);
                }

                return string.Join(separator, parts);
            }

            private void AddLabel(VisualElement parent, string text, string className)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }

                var label = new Label(text);
                label.AddToClassList("pantry-text");
                label.AddToClassList(className);
                parent.Add(label);
                _labels.Add(label);
            }
        }
    }
}
