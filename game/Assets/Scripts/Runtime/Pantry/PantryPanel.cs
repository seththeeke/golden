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
    /// <summary>
    /// The pantry menu (docs/specs/29-pantry-menu.md section 3.2): an upgrade grid of <see cref="MarketSystem.Columns"/> on the left and the
    /// selected cell's detail on the right; buys through <see cref="MarketSystem.Purchase"/> and never equips a utensil.
    /// </summary>
    public sealed class PantryPanel : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How long a bought cell flashes (rule 3.2.7).</summary>
        private const float FlashSeconds = 0.3f;

        /// <summary>A stick or key counts as a direction past this much (rule 3.2.5).</summary>
        private const float NavigateThreshold = 0.5f;

        private const string LabelSeparator = " | ";

        [SerializeField] private UIDocument? document;
        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PantryArtCatalog? art;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<(CatalogItemId Id, int Level), VisualElement> _cells = new Dictionary<(CatalogItemId Id, int Level), VisualElement>();
        private IReadOnlyList<MarketColumn> _columns = Array.Empty<MarketColumn>();
        private GameSession? _session;
        private bool _isOpen;
        private int _openedFrame;
        private int _column;
        private int _row;
        private Vector2Int _heldDirection;
        private string _balanceText = string.Empty;
        private string _failure = string.Empty;
        private (CatalogItemId Id, int Level)? _flash;
        private float _flashRemaining;

        private VisualElement? _root;
        private VisualElement? _panel;
        private VisualElement? _gridColumns;
        private Label? _balance;
        private VisualElement? _detailImage;
        private Label? _detailLetter;
        private Label? _detailName;
        private Label? _detailLevel;
        private Label? _detailDescription;
        private Label? _detailStatus;
        private Label? _detailPrice;
        private Label? _detailFailure;
        private Button? _buy;
        private string[] _detail = Array.Empty<string>();
        private Texture2D? _detailTexture;
        private bool _buyEnabled;

        /// <summary>Raised with true when the menu opens and false when it closes.</summary>
        public event Action<bool>? Toggled;

        /// <summary>The <c>PanelToggled.Panel</c> name this menu publishes (docs/specs/12-audio-feedback.md rule 3.3.3).</summary>
        public const string PanelName = "pantry";

        /// <summary>True while the menu is shown.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>The balance line at the top of the menu.</summary>
        public string BalanceText => _balanceText;

        /// <summary>Each column's title, left to right (rule 3.1.3).</summary>
        public IReadOnlyList<string> ColumnTitles
        {
            get
            {
                var titles = new List<string>(_columns.Count);
                foreach (var column in _columns)
                {
                    titles.Add(column.Title);
                }

                return titles;
            }
        }

        /// <summary>The selected cell; null when the grid is empty.</summary>
        public MarketCell? Selected => _column < _columns.Count && _row < _columns[_column].Cells.Count ? _columns[_column].Cells[_row] : null;

        /// <summary>Every visible detail label joined by <c> | </c>, for tests.</summary>
        public string DetailText => string.Join(LabelSeparator, _detail);

        /// <summary>The image the detail panel shows; null when the offer has none.</summary>
        public Texture? DetailImage => _detailTexture;

        /// <summary>True when the detail panel's Buy button is enabled (rule 3.2.6.6).</summary>
        public bool BuyEnabled => _buyEnabled;

        /// <summary>True while a bought cell shows its flash.</summary>
        internal bool IsFlashing => _flashRemaining > 0f;

        private VisualElement GridColumns => _gridColumns ??= NewContainer("pantry-grid-columns");

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            DisposeSubscriptions();
            _session = session;
            _subscriptions.Add(session.Events.Subscribe<BalanceChanged>(_ => RefreshIfOpen()));
            _subscriptions.Add(session.Events.Subscribe<ItemPurchased>(_ => RefreshIfOpen()));
            Refresh();
        }

        /// <summary>Shows the menu with the first column's next cell selected and hands input to it (rule 3.2.1); does nothing when already open.</summary>
        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            _openedFrame = Time.frameCount;
            _heldDirection = Vector2Int.zero;
            if (input != null)
            {
                input.OpenUi(this);
            }

            Refresh();
            _column = 0;
            _row = 0;
            if (_columns.Count > 0)
            {
                var cells = _columns[0].Cells;
                for (var i = 0; i < cells.Count; i++)
                {
                    if (cells[i].State == MarketCellState.NEXT)
                    {
                        _row = i;
                        break;
                    }
                }
            }

            _failure = string.Empty;
            ApplySelection();
            ApplyVisibility();
            Toggled?.Invoke(true);
            _session?.Events.Publish(new Golden.Core.Shell.PanelToggled(PanelName, true));
        }

        /// <summary>Hides the menu and gives input back (rule 3.2.8); does nothing when already closed.</summary>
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

        /// <summary>The state of offer <paramref name="id"/>'s cell for <paramref name="level"/>; throws <see cref="KeyNotFoundException"/> when the grid has no such cell.</summary>
        public MarketCellState CellState(CatalogItemId id, int level)
        {
            foreach (var column in _columns)
            {
                foreach (var cell in column.Cells)
                {
                    if (cell.OfferId == id && cell.Level == level)
                    {
                        return cell.State;
                    }
                }
            }

            throw new KeyNotFoundException($"The pantry has no cell {id} level {level}.");
        }

        /// <summary>Selects offer <paramref name="id"/>'s cell for <paramref name="level"/> (rule 3.2.5); throws <see cref="KeyNotFoundException"/> when the grid has no such cell.</summary>
        public void Select(CatalogItemId id, int level)
        {
            for (var c = 0; c < _columns.Count; c++)
            {
                var cells = _columns[c].Cells;
                for (var r = 0; r < cells.Count; r++)
                {
                    if (cells[r].OfferId == id && cells[r].Level == level)
                    {
                        SelectAt(c, r);
                        return;
                    }
                }
            }

            throw new KeyNotFoundException($"The pantry has no cell {id} level {level}.");
        }

        /// <summary>Moves the selection <paramref name="columns"/> columns right and <paramref name="rows"/> rows down (rule 3.2.5).</summary>
        public void Navigate(int columns, int rows)
        {
            if (_columns.Count == 0)
            {
                return;
            }

            var column = Mathf.Clamp(_column + Math.Sign(columns), 0, _columns.Count - 1);
            var count = _columns[column].Cells.Count;
            var row = Mathf.Clamp(_row + Math.Sign(rows), 0, Math.Max(0, count - 1));
            SelectAt(column, row);
        }

        /// <summary>Buys the selected cell (rule 3.2.7): success refreshes, flashes the cell and selects the one below; failure shows the reason under Buy.</summary>
        public void ClickBuy()
        {
            var selected = Selected;
            if (_session == null || selected == null || selected.State != MarketCellState.NEXT)
            {
                return;
            }

            var market = _session.Market;
            var result = market.Purchase(selected.OfferId);
            if (result.Outcome == PurchaseOutcome.PURCHASED)
            {
                _flash = (selected.OfferId, selected.Level);
                _flashRemaining = FlashSeconds;
                _failure = string.Empty;
                Refresh();
                if (_row + 1 < _columns[_column].Cells.Count)
                {
                    _row++;
                }

                ApplySelection();
                return;
            }

            var prerequisiteName = result.MissingPrerequisite.HasValue ? market.Describe(result.MissingPrerequisite.Value).DisplayName : string.Empty;
            _failure = GameText.PurchaseFailure(result, prerequisiteName);
            UpdateDetail();
        }

        /// <summary>Selects offer <paramref name="id"/>'s next level, or its last cell when it is maxed, then buys it (for scenarios and tests).</summary>
        public void ClickBuy(CatalogItemId id)
        {
            if (_session == null)
            {
                return;
            }

            var description = _session.Market.Describe(id);
            Select(id, Math.Min(description.Level + 1, description.MaxLevel));
            ClickBuy();
        }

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
                else
                {
                    ReadNavigation(ui.Navigate.ReadValue<Vector2>());
                    if (ui.Submit.WasPressedThisFrame())
                    {
                        ClickBuy();
                    }
                }
            }

            if (_flashRemaining > 0f)
            {
                _flashRemaining -= Time.unscaledDeltaTime;
                if (_flashRemaining <= 0f)
                {
                    _flashRemaining = 0f;
                    _flash = null;
                }

                ApplyFlash();
            }
        }

        /// <summary>One move per new direction: holding a key moves once.</summary>
        private void ReadNavigation(Vector2 value)
        {
            var direction = new Vector2Int(
                Mathf.Abs(value.x) > NavigateThreshold ? Math.Sign(value.x) : 0,
                Mathf.Abs(value.y) > NavigateThreshold ? Math.Sign(value.y) : 0);
            if (direction != _heldDirection && direction != Vector2Int.zero)
            {
                Navigate(direction.x, -direction.y);
            }

            _heldDirection = direction;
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

        private void RefreshIfOpen()
        {
            if (_isOpen)
            {
                Refresh();
            }
        }

        private void SelectAt(int column, int row)
        {
            if (column != _column || row != _row)
            {
                _failure = string.Empty;
            }

            _column = column;
            _row = row;
            ApplySelection();
        }

        /// <summary>Rebuilds the balance and the grid, keeping the selected cell when it still exists.</summary>
        private void Refresh()
        {
            var keep = Selected;
            _cells.Clear();
            GridColumns.Clear();
            if (_session == null)
            {
                _columns = Array.Empty<MarketColumn>();
                return;
            }

            _balanceText = CoinFormat.Format(_session.Economy.BalanceCoins, _session.Definition.Economy.CurrencyName);
            if (_balance != null)
            {
                _balance.text = _balanceText;
            }

            var market = _session.Market;
            _columns = market.Columns();
            for (var c = 0; c < _columns.Count; c++)
            {
                GridColumns.Add(BuildColumn(market, _columns[c], c));
            }

            _column = Math.Min(_column, Math.Max(0, _columns.Count - 1));
            if (keep != null)
            {
                for (var c = 0; c < _columns.Count; c++)
                {
                    for (var r = 0; r < _columns[c].Cells.Count; r++)
                    {
                        var cell = _columns[c].Cells[r];
                        if (cell.OfferId == keep.OfferId && cell.Level == keep.Level)
                        {
                            _column = c;
                            _row = r;
                        }
                    }
                }
            }

            if (_columns.Count > 0)
            {
                _row = Math.Min(_row, Math.Max(0, _columns[_column].Cells.Count - 1));
            }

            ApplySelection();
        }

        private VisualElement BuildColumn(MarketSystem market, MarketColumn column, int index)
        {
            var root = NewContainer("pantry-column");
            var title = new Label(column.Title);
            title.AddToClassList("pantry-text");
            title.AddToClassList("pantry-column-title");
            root.Add(title);
            for (var r = 0; r < column.Cells.Count; r++)
            {
                var cell = column.Cells[r];
                if (r > 0)
                {
                    var connector = NewContainer("pantry-connector");
                    connector.EnableInClassList("pantry-connector--owned", cell.State == MarketCellState.OWNED);
                    root.Add(connector);
                }

                root.Add(BuildSlot(market, cell, index, r));
            }

            return root;
        }

        private VisualElement BuildSlot(MarketSystem market, MarketCell cell, int column, int row)
        {
            var description = market.Describe(cell.OfferId);
            var slot = NewContainer("pantry-slot");
            var box = NewContainer("pantry-cell");
            box.EnableInClassList("pantry-cell--next", cell.State == MarketCellState.NEXT);
            box.EnableInClassList("pantry-cell--locked", cell.State == MarketCellState.LOCKED);
            box.RegisterCallback<ClickEvent>(_ => SelectAt(column, row));
            if (TryImage(cell.OfferId, out var image))
            {
                var picture = NewContainer("pantry-cell-image");
                picture.pickingMode = PickingMode.Ignore;
                picture.style.backgroundImage = new StyleBackground(image);
                box.Add(picture);
            }
            else
            {
                box.Add(NewLabel(FirstLetter(description.DisplayName), "pantry-cell-letter"));
            }

            if (description.MaxLevel > 1)
            {
                box.Add(NewLabel(cell.Level.ToString(System.Globalization.CultureInfo.InvariantCulture), "pantry-cell-level"));
            }

            if (cell.State != MarketCellState.NEXT)
            {
                box.Add(new PantryGlyph(cell.State == MarketCellState.OWNED));
            }

            slot.Add(box);
            if (cell.State == MarketCellState.NEXT && description.NextCostCoins.HasValue)
            {
                var price = NewLabel(GameText.Price(description.NextCostCoins.Value), "pantry-cell-price");
                price.EnableInClassList("pantry-cell-price--short", description.Status == OfferStatus.TOO_EXPENSIVE);
                slot.Add(price);
            }

            _cells[(cell.OfferId, cell.Level)] = box;
            return slot;
        }

        private void ApplySelection()
        {
            var selected = Selected;
            foreach (var pair in _cells)
            {
                pair.Value.EnableInClassList("pantry-cell--selected", selected != null && pair.Key.Id == selected.OfferId && pair.Key.Level == selected.Level);
            }

            ApplyFlash();
            UpdateDetail();
        }

        private void ApplyFlash()
        {
            foreach (var pair in _cells)
            {
                pair.Value.EnableInClassList("pantry-cell--flash", _flash.HasValue && _flashRemaining > 0f && pair.Key == _flash.Value);
            }
        }

        /// <summary>Writes the detail panel for the selected cell (rule 3.2.6).</summary>
        private void UpdateDetail()
        {
            var selected = Selected;
            if (_session == null || selected == null)
            {
                _detail = Array.Empty<string>();
                _detailTexture = null;
                _buyEnabled = false;
                WriteDetail(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
                return;
            }

            var market = _session.Market;
            var offer = market.Describe(selected.OfferId);
            var multi = offer.MaxLevel > 1;
            var name = GameText.CellName(offer.DisplayName, selected.Level, offer.MaxLevel);
            var level = multi ? GameText.LevelLine(selected.Level, offer.MaxLevel) : string.Empty;
            var status = string.Empty;
            var price = string.Empty;
            switch (selected.State)
            {
                case MarketCellState.NEXT:
                    status = GameText.EffectLine(offer.Effect);
                    price = offer.NextCostCoins.HasValue ? GameText.Price(offer.NextCostCoins.Value) : string.Empty;
                    break;
                case MarketCellState.OWNED:
                    status = GameText.Owned;
                    break;
                default:
                    status = LockedLine(market, offer, selected);
                    break;
            }

            _detailTexture = TryImage(selected.OfferId, out var image) ? image : null;
            _buyEnabled = selected.State == MarketCellState.NEXT;
            WriteDetail(name, level, offer.Description, status, price, _failure);
            var parts = new List<string>();
            foreach (var part in new[] { name, level, offer.Description, status, price, _failure })
            {
                if (!string.IsNullOrEmpty(part))
                {
                    parts.Add(part);
                }
            }

            _detail = parts.ToArray();
            if (_detailImage != null)
            {
                _detailImage.style.backgroundImage = _detailTexture != null ? new StyleBackground(_detailTexture) : new StyleBackground(StyleKeyword.None);
            }

            if (_detailLetter != null)
            {
                _detailLetter.text = _detailTexture == null ? FirstLetter(offer.DisplayName) : string.Empty;
            }

            _buy?.SetEnabled(_buyEnabled);
        }

        /// <summary>A locked cell's line (rule 3.2.6.5): the refusal of an unavailable offer, else the cell above, else the missing prerequisite.</summary>
        private string LockedLine(MarketSystem market, OfferDescription offer, MarketCell cell)
        {
            if (offer.Status == OfferStatus.UNAVAILABLE && cell.Level == offer.Level + 1)
            {
                return GameText.Refusal(offer.Refusal);
            }

            if (_row > 0)
            {
                var above = _columns[_column].Cells[_row - 1];
                var aboveOffer = market.Describe(above.OfferId);
                return GameText.Requires(GameText.CellName(aboveOffer.DisplayName, above.Level, aboveOffer.MaxLevel));
            }

            return offer.LockedBy.HasValue ? GameText.Requires(market.Describe(offer.LockedBy.Value).DisplayName) : string.Empty;
        }

        private void WriteDetail(string name, string level, string description, string status, string price, string failure)
        {
            SetText(_detailName, name);
            SetText(_detailLevel, level);
            SetText(_detailDescription, description);
            SetText(_detailStatus, status);
            SetText(_detailPrice, price);
            SetText(_detailFailure, failure);
        }

        private static void SetText(Label? label, string text)
        {
            if (label != null)
            {
                label.text = text;
                label.style.display = string.IsNullOrEmpty(text) && label.name != "detail-failure" ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        private bool TryImage(CatalogItemId id, out Texture2D image)
        {
            if (art != null && art.TryGet(id, out image))
            {
                return true;
            }

            image = null!;
            return false;
        }

        private static string FirstLetter(string name) => string.IsNullOrEmpty(name) ? string.Empty : name.Substring(0, 1);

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
            _detailImage = root.Q<VisualElement>("detail-image");
            _detailLetter = root.Q<Label>("detail-letter");
            _detailName = root.Q<Label>("detail-name");
            _detailLevel = root.Q<Label>("detail-level");
            _detailDescription = root.Q<Label>("detail-description");
            _detailStatus = root.Q<Label>("detail-status");
            _detailPrice = root.Q<Label>("detail-price");
            _detailFailure = root.Q<Label>("detail-failure");
            _buy = root.Q<Button>("buy");
            if (_buy != null)
            {
                _buy.text = GameText.Buy;
                _buy.clicked += ClickBuy;
            }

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

            root.Q<ScrollView>("grid")?.Add(GridColumns);
            UpdateDetail();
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

        private static Label NewLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("pantry-text");
            label.AddToClassList(className);
            return label;
        }
    }
}
