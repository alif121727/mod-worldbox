using System;
using System.Collections.Generic;
using NeoModLoader.General.UI.Prefabs;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Layout;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalFantasy
{
    /// <summary>
    /// MEDIEVAL FANTASY spawn menu. Lists every entry of <see cref="FantasyContentRegistry"/>:
    /// search box, category icons, item details (icon, name, description, lore), amount, rarity, spawn/clear mode
    /// and a paged result list. "Place" closes the window and arms the <see cref="SpawnTool"/> god power.
    /// </summary>
    public class SpawnMenuWindow : SingleAutoLayoutWindow<SpawnMenuWindow>
    {
        public const string Id = "mfe_spawn_menu";
        private const int PageSize = 10;
        private const float Width = 200f;
        private static readonly int[] Amounts = { 1, 2, 3, 5, 10, 25, 50 };

        private ContentCategory? _category;
        private string _query = string.Empty;
        private int _page;
        private int _amountIndex;
        private int _rarity = RarityTiers.Rare;
        private bool _clear;
        private ContentEntry _selected;
        private List<ContentEntry> _results = new List<ContentEntry>();

        private Text _header, _name, _description, _lore, _pageText, _amountText;
        private Image _bigIcon;
        private SimpleButton _rarityButton, _modeButton, _placeButton;
        private readonly List<SimpleButton> _rows = new List<SimpleButton>();
        private readonly List<Image> _rowIcons = new List<Image>();
        private readonly List<Text> _rowLabels = new List<Text>();
        private readonly Dictionary<SimpleButton, ContentCategory?> _categoryButtons = new Dictionary<SimpleButton, ContentCategory?>();

        public static void Open()
        {
            if (Instance == null) CreateWindow(Id, Id);
            ScrollWindow.showWindow(Id);
        }

        protected override void Init()
        {
            GetLayoutGroup().spacing = 3f;
            _header = UiKit.Label(transform, "MEDIEVAL FANTASY", 10, TextAnchor.MiddleCenter, UiKit.Gold, Width, 14);
            _header.resizeTextForBestFit = true;
            _header.resizeTextMinSize = 6;
            _header.resizeTextMaxSize = 10;
            AddChild(_header.gameObject);

            // search
            TextInput search = TextInput.Instantiate(transform, false, "Search");
            search.Setup(string.Empty, OnSearch, UiKit.Sprite("ui/Icons/iconSearch"), null);
            search.SetSize(new Vector2(Width, 22f));
            if (search.input != null)
            {
                if (search.input.placeholder is Text) ((Text)search.input.placeholder).text = "Search: castle, sword, guild...";
                search.input.onValueChanged.AddListener(OnSearch); // filter while typing, not only on Enter
            }
            AddChild(search.gameObject);

            // categories
            AutoGridLayoutGroup grid = this.BeginGridGroup(6, GridLayoutGroup.Constraint.FixedColumnCount, new Vector2(Width, 60f), new Vector2(28f, 28f), new Vector2(4f, 4f),
                GridLayoutGroup.Axis.Horizontal, GridLayoutGroup.Corner.UpperLeft);
            AddCategoryButton(grid, null, "all", "All content", "Show everything this mod adds.");
            foreach (ContentCategory cat in Enum.GetValues(typeof(ContentCategory)))
                AddCategoryButton(grid, cat, cat.ToString().ToLowerInvariant(), FantasyContentRegistry.CategoryNames[cat],
                    FantasyContentRegistry.Count(cat) + " entries");

            // results
            for (int i = 0; i < PageSize; i++)
            {
                Image icon;
                Text label;
                int index = i;
                SimpleButton row = UiKit.Row(transform, Width, 20f, () => Select(index), out icon, out label);
                AddChild(row.gameObject);
                _rows.Add(row);
                _rowIcons.Add(icon);
                _rowLabels.Add(label);
            }
            AutoHoriLayoutGroup pager = this.BeginHoriGroup(new Vector2(Width, 20f), TextAnchor.MiddleCenter, 4f, new RectOffset(0, 0, 0, 0));
            UiKit.TextButton(pager.transform, "<", 30f, 18f, () => Page(-1), null, null);
            _pageText = UiKit.Label(pager.transform, "1/1", 8, TextAnchor.MiddleCenter, UiKit.Parchment, 110f, 18f);
            UiKit.TextButton(pager.transform, ">", 30f, 18f, () => Page(1), null, null);
            // details of the selected entry
            AutoHoriLayoutGroup info = this.BeginHoriGroup(new Vector2(Width, 40f), TextAnchor.UpperLeft, 4f, new RectOffset(0, 0, 0, 0));
            _bigIcon = UiKit.Icon(info.transform, null, 34f);
            AutoVertLayoutGroup infoText = info.BeginVertGroup(new Vector2(Width - 40f, 40f), TextAnchor.UpperLeft, 0f, new RectOffset(0, 0, 0, 0));
            _name = UiKit.Label(infoText.transform, "Choose something to spawn", 9, TextAnchor.UpperLeft, UiKit.Gold, Width - 40f, 12);
            _description = UiKit.Label(infoText.transform, string.Empty, 6, TextAnchor.UpperLeft, UiKit.Parchment, Width - 40f, 28);
            _lore = UiKit.Label(transform, string.Empty, 6, TextAnchor.UpperLeft, UiKit.Muted, Width, 16);
            _lore.fontStyle = FontStyle.Italic;
            AddChild(_lore.gameObject);

            // amount / rarity / mode / place
            AutoHoriLayoutGroup controls = this.BeginHoriGroup(new Vector2(Width, 22f), TextAnchor.MiddleCenter, 2f, new RectOffset(0, 0, 0, 0));
            UiKit.TextButton(controls.transform, "-", 18f, 20f, () => ChangeAmount(-1), "Amount", "Spawn fewer.");
            _amountText = UiKit.Label(controls.transform, "x1", 9, TextAnchor.MiddleCenter, UiKit.Parchment, 26f, 20f);
            UiKit.TextButton(controls.transform, "+", 18f, 20f, () => ChangeAmount(1), "Amount", "Spawn more. For guilds this is the guild level, for heroes their rank, for goods x10.");
            _rarityButton = UiKit.TextButton(controls.transform, "Rare", 50f, 20f, CycleRarity, "Item rarity", "Rarity of spawned weapons, armor and gear.");
            _modeButton = UiKit.TextButton(controls.transform, "Spawn", 50f, 20f, ToggleMode, "Spawn / Clear", "Clear removes this content near where you click.");
            _placeButton = UiKit.TextButton(transform, "Place on map", Width, 22f, Place, "Spawn Tool", "Close the menu and click on the map to place it.");
            AddChild(_placeButton.gameObject);

            Refresh();
        }

        private void AddCategoryButton(AutoGridLayoutGroup pGrid, ContentCategory? pCategory, string pIcon, string pName, string pDesc)
        {
            SimpleButton button = UiKit.IconButton(pGrid.transform, UiKit.Sprite("MedievalFantasy/Icons/Categories/" + pIcon), 28f,
                () => { _category = pCategory; _page = 0; Refresh(); }, pName, pDesc);
            _categoryButtons[button] = pCategory;
        }

        public override void OnNormalEnable()
        {
            base.OnNormalEnable();
            Refresh();
        }

        private void OnSearch(string pText)
        {
            _query = pText ?? string.Empty;
            _page = 0;
            Refresh();
        }

        private void ChangeAmount(int pDelta)
        {
            _amountIndex = Mfe.Clamp(_amountIndex + pDelta, 0, Amounts.Length - 1);
            _amountText.text = "x" + Amounts[_amountIndex];
        }

        private void CycleRarity()
        {
            _rarity = (_rarity + 1) % RarityTiers.Names.Length;
            _rarityButton.Text.text = RarityTiers.Names[_rarity];
            Color c;
            if (ColorUtility.TryParseHtmlString(RarityTiers.Colors[_rarity], out c)) _rarityButton.Text.color = c;
        }

        private void ToggleMode()
        {
            _clear = !_clear;
            _modeButton.Text.text = _clear ? "Clear" : "Spawn";
            _modeButton.Text.color = _clear ? new Color(1f, 0.55f, 0.5f) : Color.white;
            _placeButton.Text.text = _clear ? "Remove near click" : "Place on map";
        }

        private void Page(int pDelta)
        {
            int pages = Math.Max(1, (_results.Count + PageSize - 1) / PageSize);
            _page = Mfe.Clamp(_page + pDelta, 0, pages - 1);
            ShowPage();
        }

        private void Refresh()
        {
            if (_rows.Count == 0) return;
            _results = FantasyContentRegistry.Search(_query, _category);
            string scope = _category.HasValue ? FantasyContentRegistry.CategoryNames[_category.Value] : "All content";
            _header.text = "MEDIEVAL FANTASY - " + scope.ToUpperInvariant() + " (" + _results.Count + ")";
            foreach (KeyValuePair<SimpleButton, ContentCategory?> pair in _categoryButtons)
                if (pair.Key.Background != null) pair.Key.Background.color = Nullable.Equals(pair.Value, _category) ? UiKit.Gold : Color.white;
            ShowPage();
        }

        private void ShowPage()
        {
            int pages = Math.Max(1, (_results.Count + PageSize - 1) / PageSize);
            _page = Mfe.Clamp(_page, 0, pages - 1);
            for (int i = 0; i < _rows.Count; i++)
            {
                int index = _page * PageSize + i;
                bool visible = index < _results.Count;
                _rows[i].gameObject.SetActive(visible);
                if (!visible) continue;
                ContentEntry entry = _results[index];
                _rowLabels[i].text = entry.Name;
                _rowIcons[i].sprite = entry.Icon;
                _rowIcons[i].enabled = entry.Icon != null;
                UiKit.SetTip(_rows[i], entry.Name, string.IsNullOrEmpty(entry.Tooltip) ? entry.Description : entry.Tooltip);
                if (_rows[i].Background != null) _rows[i].Background.color = entry == _selected ? UiKit.Gold : Color.white;
            }
            _pageText.text = _results.Count == 0 ? "Nothing found" : "Page " + (_page + 1) + " / " + pages;
            UiKit.FitContent(ContentTransform);
        }



        private void Select(int pRow)
        {
            int index = _page * PageSize + pRow;
            if (index < 0 || index >= _results.Count) return;
            _selected = _results[index];
            _name.text = _selected.Name;
            _description.text = _selected.Description;
            _lore.text = string.IsNullOrEmpty(_selected.Lore) ? (_selected.Tooltip ?? string.Empty) : "\"" + _selected.Lore + "\"";
            _description.resizeTextForBestFit = true;
            _description.resizeTextMinSize = 5;
            _description.resizeTextMaxSize = 7;
            _bigIcon.sprite = _selected.Icon;
            _bigIcon.enabled = _selected.Icon != null;
            _rarityButton.gameObject.SetActive(_selected.UsesRarity || _selected.Category == ContentCategory.Units);
            if (_clear && !_selected.CanClear) ToggleMode();
            ShowPage();
        }

        private void Place()
        {
            if (_selected == null)
            {
                _name.text = "Choose something in the list first";
                return;
            }
            SpawnTool.Begin(_selected, Amounts[_amountIndex], _rarity, _clear);
        }
    }
}
