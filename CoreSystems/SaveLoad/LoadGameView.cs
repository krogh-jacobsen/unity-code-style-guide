using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>The order the save grid is listed in.</summary>
    public enum SaveSlotOrder
    {
        /// <summary>Newest first, grouped under Today / This week / Earlier.</summary>
        LastPlayed,

        /// <summary>Alphabetical by save name.</summary>
        Name
    }

    /// <summary>
    /// Load screen: one card per saved game in a virtualized grid, with search, sort and a detail column for the selected
    /// save, where it can be loaded, renamed, duplicated or deleted. Used by the main menu and the pause menu. Expects
    /// LoadGame.uxml's named elements (saveSearch, sortPlayed, sortName, saveSlotList, saveSlotEmpty and the saveDetail…
    /// controls).
    /// </summary>
    public sealed class LoadGameView : ToolkitView
    {
        /// <summary>Width one card takes in the grid, margins included; the theme's .save-card width must match.</summary>
        public const float CardSlotWidth = 196f;

        private const int k_defaultColumns = 4;

        private readonly ISaveGameCatalog m_catalog;
        private readonly Func<DateTime> m_clock;
        private readonly ListView m_list;
        private readonly TextField m_search;
        private readonly TextField m_renameField;
        private readonly VisualElement m_detail;
        private readonly VisualElement m_facts;
        private readonly VisualElement m_renameRow;
        private readonly VisualElement m_deleteConfirm;
        private readonly VisualElement m_actions;
        private readonly VisualElement m_snapshot;
        private readonly Button m_load;

        // Rows are either a group heading (string) or up to Columns cards (SaveSlotSummary[]).
        private readonly List<object> m_rows = new List<object>();
        private readonly List<SaveSlotSummary> m_shown = new List<SaveSlotSummary>();
        private SaveSlotOrder m_order = SaveSlotOrder.LastPlayed;
        private string m_selectedId;
        private int m_columns = k_defaultColumns;

        /// <summary>Binds <paramref name="catalog"/>. <paramref name="leavingWarning"/>, when set, is shown above the actions,
        /// for example "Unsaved progress will be lost" in a running game. <paramref name="clock"/> supplies "now".</summary>
        public LoadGameView(VisualElement root, ISaveGameCatalog catalog, string leavingWarning = null, Func<DateTime> clock = null)
            : base(root)
        {
            m_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            m_clock = clock ?? (() => DateTime.Now);
            m_list = Root.Q<ListView>("saveSlotList");
            m_search = Root.Q<TextField>("saveSearch");
            m_detail = Root.Q("saveDetail");
            m_snapshot = Root.Q("saveDetailSnapshot");
            m_facts = Root.Q("saveDetailFacts");
            m_renameRow = Root.Q("saveRenameRow");
            m_renameField = Root.Q<TextField>("saveRenameField");
            m_deleteConfirm = Root.Q("saveDeleteConfirm");
            m_actions = Root.Q("saveDetailActions");
            m_load = Root.Q<Button>("loadSlotButton");

            m_list.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            m_list.selectionType = SelectionType.None;
            m_list.makeItem = MakeRow;
            m_list.bindItem = BindRow;
            m_list.itemsSource = m_rows;
            m_list.RegisterCallback<GeometryChangedEvent>(HandleResized);
            Own(() => m_list.UnregisterCallback<GeometryChangedEvent>(HandleResized));
            OwnVisualCleanup(() => m_list.itemsSource = null);

            m_search.textEdition.placeholder = "Search saves";
            Change(m_search, _ => Refresh());
            Click("sortPlayed", () => SetOrder(SaveSlotOrder.LastPlayed));
            Click("sortName", () => SetOrder(SaveSlotOrder.Name));
            Click("loadSlotButton", () => m_catalog.Load(Selected));
            Click("renameSlotButton", BeginRename);
            Click("duplicateSlotButton", DuplicateSelected);
            Click("deleteSlotButton", ArmDelete);
            Click("saveRenameApply", ApplyRename);
            Click("saveRenameCancel", () => ShowInline(null));
            Click("saveDeleteConfirmButton", ConfirmDelete);
            Click("saveDeleteKeep", () => ShowInline(null));
            ClickIfPresent("saveCatalogRetry", m_catalog.Refresh);

            // Escape is left to the host, which calls HandleEscape once; handling it here too would also close the screen.
            m_renameField.RegisterCallback<KeyDownEvent>(HandleRenameKey, TrickleDown.TrickleDown);
            Own(() => m_renameField.UnregisterCallback<KeyDownEvent>(HandleRenameKey, TrickleDown.TrickleDown));

            var unavailable = Root.Q<Label>("loadUnavailableHelp");
            unavailable.text = m_catalog.LoadUnavailableReason;
            unavailable.EnableInClassList("hidden", m_catalog.CanLoad);
            var warning = Root.Q<Label>("saveLeavingBand");
            warning.text = leavingWarning ?? string.Empty;
            warning.EnableInClassList("hidden", string.IsNullOrEmpty(leavingWarning));

            m_catalog.Changed += Refresh;
            Own(() => m_catalog.Changed -= Refresh);
            Refresh();
            m_selectedId = m_shown.Count > 0 ? m_shown[0].Id : null;
            BindDetail();
        }

        /// <summary>The save shown in the detail column, or null.</summary>
        public SaveSlotSummary Selected => Find(m_selectedId);

        /// <summary>Saves that pass the search, in the current order.</summary>
        public IReadOnlyList<SaveSlotSummary> Shown => m_shown;

        /// <summary>Cards per grid row at the current width.</summary>
        public int Columns => m_columns;

        /// <summary>Current order.</summary>
        public SaveSlotOrder Order => m_order;

        private bool IsPromptOpen => !m_renameRow.ClassListContains("hidden") || !m_deleteConfirm.ClassListContains("hidden");

        /// <summary>Cards per row that fit <paramref name="width"/>; at least one.</summary>
        public static int ColumnsFor(float width)
        {
            return float.IsNaN(width) || width <= 0f ? k_defaultColumns : Mathf.Max(1, Mathf.FloorToInt(width / CardSlotWidth));
        }

        /// <summary>Shows <paramref name="slot"/> in the detail column and closes any rename or delete prompt.</summary>
        public void Select(SaveSlotSummary slot)
        {
            m_selectedId = slot?.Id;
            ShowInline(null);
            m_list.RefreshItems();
            BindDetail();
        }

        /// <summary>Shows only saves whose name or subtitle contains <paramref name="query"/>, ignoring case.</summary>
        public void SetSearch(string query)
        {
            m_search.SetValueWithoutNotify(query ?? string.Empty);
            Refresh();
        }

        /// <summary>Lists the saves in <paramref name="order"/>.</summary>
        public void SetOrder(SaveSlotOrder order)
        {
            m_order = order;
            Refresh();
        }

        /// <summary>Closes an open rename or delete prompt. Returns false when none was open, so the host can close the screen.</summary>
        public bool HandleEscape()
        {
            if (!IsPromptOpen)
            {
                return false;
            }

            ShowInline(null);
            return true;
        }

        private void HandleResized(GeometryChangedEvent resizeEvent)
        {
            int columns = ColumnsFor(resizeEvent.newRect.width);
            if (columns != m_columns)
            {
                m_columns = columns;
                Refresh();
            }
        }

        private void HandleRenameKey(KeyDownEvent keyEvent)
        {
            if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
            {
                ApplyRename();
                keyEvent.StopPropagation();
            }
        }

        private void Refresh()
        {
            SaveScreens.ShowError(Root, "saveCatalogError", m_catalog);
            Root.Q("saveCatalogRetry")?.EnableInClassList("hidden", string.IsNullOrEmpty(m_catalog.LastError));
            CollectShown();
            BuildRows();

            string query = m_search.value?.Trim() ?? string.Empty;
            var empty = Root.Q<Label>("saveSlotEmpty");
            empty.text = m_catalog.Slots.Count == 0 ? "No saved games yet." : $"Nothing matches \"{query}\".";
            empty.EnableInClassList("hidden", m_shown.Count > 0);
            m_list.EnableInClassList("hidden", m_shown.Count == 0);
            Root.Q<Button>("sortPlayed").EnableInClassList("selected", m_order == SaveSlotOrder.LastPlayed);
            Root.Q<Button>("sortName").EnableInClassList("selected", m_order == SaveSlotOrder.Name);
            m_list.Rebuild();
            BindDetail();
        }

        private void CollectShown()
        {
            m_shown.Clear();
            string query = m_search.value?.Trim() ?? string.Empty;
            foreach (SaveSlotSummary slot in m_catalog.Slots)
            {
                if (query.Length == 0 || Contains(slot.DisplayName, query) || Contains(slot.Subtitle, query))
                {
                    m_shown.Add(slot);
                }
            }

            if (m_order == SaveSlotOrder.Name)
            {
                m_shown.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                m_shown.Sort((a, b) => b.SavedAt.CompareTo(a.SavedAt));
            }
        }

        private void BuildRows()
        {
            m_rows.Clear();
            DateTime now = m_clock();
            string group = null;
            var pending = new List<SaveSlotSummary>(m_columns);
            foreach (SaveSlotSummary slot in m_shown)
            {
                if (m_order == SaveSlotOrder.LastPlayed)
                {
                    string bucket = SaveSlotText.Bucket(slot.SavedAt, now);
                    if (bucket != group)
                    {
                        FlushRow(pending);
                        group = bucket;
                        m_rows.Add(bucket);
                    }
                }

                pending.Add(slot);
                if (pending.Count == m_columns)
                {
                    FlushRow(pending);
                }
            }

            FlushRow(pending);
        }

        private void FlushRow(List<SaveSlotSummary> pending)
        {
            if (pending.Count > 0)
            {
                m_rows.Add(pending.ToArray());
                pending.Clear();
            }
        }

        // Load, double-click and Enter open only a current-version save, and only while the catalog can load at all.
        private bool CanOpen(SaveSlotSummary slot) => m_catalog.CanLoad && slot.Condition == SaveSlotCondition.Ready;

        private static bool Contains(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private SaveSlotSummary Find(string id)
        {
            if (id == null)
            {
                return null;
            }

            foreach (SaveSlotSummary slot in m_catalog.Slots)
            {
                if (slot.Id == id)
                {
                    return slot;
                }
            }

            return null;
        }

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("save-browser__row");
            var heading = new Label { pickingMode = PickingMode.Ignore };
            heading.AddToClassList("save-browser__group");
            row.Add(heading);
            row.userData = new List<Card>();
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            var heading = row.Q<Label>(className: "save-browser__group");
            var cards = (List<Card>)row.userData;
            object item = m_rows[index];
            heading.EnableInClassList("hidden", !(item is string));
            if (item is string title)
            {
                heading.text = title;
            }

            SaveSlotSummary[] slots = item as SaveSlotSummary[] ?? Array.Empty<SaveSlotSummary>();
            while (cards.Count < slots.Length)
            {
                Card card = MakeCard();
                cards.Add(card);
                row.Add(card.Root);
            }

            DateTime now = m_clock();
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Root.EnableInClassList("hidden", i >= slots.Length);
                if (i < slots.Length)
                {
                    BindCard(cards[i], slots[i], now);
                }
            }
        }

        private Card MakeCard()
        {
            var card = new Card { Root = new VisualElement { focusable = true } };
            card.Root.AddToClassList("save-card");
            card.Root.userData = card;
            card.Snapshot = AddPart<VisualElement>(card.Root, "save-card__snapshot");
            card.Stamp = AddPart<Label>(card.Snapshot, "save-card__stamp");
            card.Name = AddPart<Label>(card.Root, "save-card__name");
            card.Subtitle = AddPart<Label>(card.Root, "save-card__subtitle");
            card.Meta = AddPart<Label>(card.Root, "save-card__meta");
            card.Stats = AddPart<VisualElement>(card.Root, "save-card__stats");

            // Callbacks live as long as the pooled card, which the list owns.
            card.Root.RegisterCallback<ClickEvent>(HandleCardClicked);
            card.Root.RegisterCallback<KeyDownEvent>(HandleCardKey);
            return card;
        }

        private void HandleCardClicked(ClickEvent clickEvent)
        {
            if (!(clickEvent.currentTarget is VisualElement element) || !(element.userData is Card card) || card.Slot == null)
            {
                return;
            }

            Select(card.Slot);
            if (clickEvent.clickCount == 2 && CanOpen(card.Slot))
            {
                m_catalog.Load(card.Slot);
            }
        }

        private void HandleCardKey(KeyDownEvent keyEvent)
        {
            if (!(keyEvent.currentTarget is VisualElement element) || !(element.userData is Card card) || card.Slot == null)
            {
                return;
            }

            if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
            {
                Select(card.Slot);
                if (CanOpen(card.Slot))
                {
                    m_catalog.Load(card.Slot);
                }

                keyEvent.StopPropagation();
            }
            else if (keyEvent.keyCode == KeyCode.Delete || keyEvent.keyCode == KeyCode.Backspace)
            {
                Select(card.Slot);
                ArmDelete();
                keyEvent.StopPropagation();
            }
        }

        private static T AddPart<T>(VisualElement parent, string className) where T : VisualElement, new()
        {
            var part = new T { pickingMode = PickingMode.Ignore };
            part.AddToClassList(className);
            parent.Add(part);
            return part;
        }

        private void BindCard(Card card, SaveSlotSummary slot, DateTime now)
        {
            bool isDamaged = slot.Condition == SaveSlotCondition.Damaged;
            card.Slot = slot;
            card.Root.name = "saveCard-" + slot.Id;
            SaveScreens.ApplySnapshot(card.Snapshot, isDamaged ? null : slot.Snapshot);
            card.Stamp.text = StampText(slot);
            card.Stamp.EnableInClassList("hidden", card.Stamp.text.Length == 0);
            card.Name.text = slot.DisplayName;
            card.Subtitle.text = slot.Subtitle;
            card.Meta.text = isDamaged
                ? "File damaged"
                : $"{SaveSlotText.Ago(slot.SavedAt, now)} · {SaveSlotText.PlayTime(slot.PlayTime)}";
            card.Root.EnableInClassList("save-card--selected", slot.Id == m_selectedId);
            card.Root.EnableInClassList("save-card--auto", slot.IsAutomatic);
            card.Root.EnableInClassList("save-card--older", slot.Condition == SaveSlotCondition.OtherVersion);
            card.Root.EnableInClassList("save-card--damaged", isDamaged);
            card.Stats.Clear();
            if (!isDamaged)
            {
                SaveScreens.AddStats(card.Stats, slot.Stats);
            }
        }

        private static string StampText(SaveSlotSummary slot)
        {
            return slot.Condition switch
            {
                SaveSlotCondition.Damaged => "CAN'T BE READ",
                SaveSlotCondition.OtherVersion => "OTHER VERSION",
                _ => slot.IsAutomatic ? "AUTO" : string.Empty
            };
        }

        private void BindDetail()
        {
            SaveSlotSummary slot = Selected;
            if (slot == null && m_selectedId != null)
            {
                m_selectedId = null;
                ShowInline(null);
            }

            m_detail.EnableInClassList("save-detail--empty", slot == null);
            Root.Q("saveDetailNone").EnableInClassList("hidden", slot != null);
            foreach (VisualElement part in new[] { m_snapshot, m_facts, Root.Q("saveDetailName"), Root.Q("saveDetailSubtitle") })
            {
                part.EnableInClassList("hidden", slot == null);
            }

            var band = Root.Q<Label>("saveDetailBand");
            band.EnableInClassList("hidden", slot == null || slot.Condition == SaveSlotCondition.Ready);
            m_actions.EnableInClassList("hidden", slot == null || IsPromptOpen);
            if (slot == null)
            {
                return;
            }

            bool isReadable = slot.Condition != SaveSlotCondition.Damaged;
            SaveScreens.ApplySnapshot(m_snapshot, isReadable ? slot.Snapshot : null);
            Root.Q<Label>("saveDetailName").text = slot.DisplayName;
            Root.Q<Label>("saveDetailSubtitle").text = slot.IsAutomatic ? slot.Subtitle + " · autosave" : slot.Subtitle;
            band.text = isReadable
                ? "Saved by another version of the game. It can't be opened in this version."
                : "This file can't be read. You can only delete it.";

            m_facts.Clear();
            if (isReadable)
            {
                foreach (SaveSlotStat stat in slot.Stats)
                {
                    SaveScreens.AddFact(m_facts, stat.Label, stat.Value);
                }

                SaveScreens.AddFact(m_facts, "Time played", SaveSlotText.PlayTime(slot.PlayTime));
            }

            string saved = $"{SaveSlotText.Ago(slot.SavedAt, m_clock())} · {SaveSlotText.SavedAt(slot.SavedAt)}";
            SaveScreens.AddFact(m_facts, "Saved", saved);
            m_load.SetEnabled(CanOpen(slot));
            m_load.EnableInClassList("hidden", !isReadable);
            Root.Q("renameSlotButton").EnableInClassList("hidden", !isReadable);
            Root.Q("duplicateSlotButton").EnableInClassList("hidden", !isReadable);
        }

        private void DuplicateSelected()
        {
            SaveSlotSummary copy = m_catalog.Duplicate(Selected);
            if (copy != null)
            {
                Select(copy);
            }
        }

        private void BeginRename()
        {
            if (Selected == null)
            {
                return;
            }

            ShowInline(m_renameRow);
            m_renameField.value = Selected.DisplayName;
            m_renameField.Focus();
            m_renameField.SelectAll();
        }

        private void ApplyRename()
        {
            if (Selected != null && m_catalog.Rename(Selected, m_renameField.value))
            {
                ShowInline(null);
            }
        }

        private void ArmDelete()
        {
            if (Selected == null)
            {
                return;
            }

            Root.Q<Label>("saveDeleteText").text = $"Delete \"{Selected.DisplayName}\"? The save is removed for good.";
            ShowInline(m_deleteConfirm);
            Root.Q<Button>("saveDeleteKeep").Focus();
        }

        private void ConfirmDelete()
        {
            SaveSlotSummary slot = Selected;
            if (slot == null)
            {
                return;
            }

            int index = m_shown.IndexOf(slot);
            if (!m_catalog.Delete(slot))
            {
                return;
            }

            ShowInline(null);

            // Select the neighbour that took the deleted card's place.
            m_selectedId = m_shown.Count > 0 ? m_shown[Mathf.Clamp(index, 0, m_shown.Count - 1)].Id : null;
            m_list.RefreshItems();
            BindDetail();
        }

        // Rename and delete prompts replace the action buttons while open; null shows the actions.
        private void ShowInline(VisualElement prompt)
        {
            m_renameRow.EnableInClassList("hidden", prompt != m_renameRow);
            m_deleteConfirm.EnableInClassList("hidden", prompt != m_deleteConfirm);
            m_actions.EnableInClassList("hidden", prompt != null || Selected == null);
        }

        private sealed class Card
        {
            public VisualElement Root;
            public VisualElement Snapshot;
            public VisualElement Stats;
            public Label Stamp;
            public Label Name;
            public Label Subtitle;
            public Label Meta;
            public SaveSlotSummary Slot;
        }
    }
}
