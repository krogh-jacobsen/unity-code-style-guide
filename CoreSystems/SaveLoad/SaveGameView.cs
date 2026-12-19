using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Save dialog for a running game: name the save and store it as new, or overwrite an existing manual save after a
    /// second confirming click. Expects SaveGame.uxml's named elements: saveGameName, saveGameSnapshot, saveGameSubtitle,
    /// saveGameStats, saveGameError, saveGameConfirm, saveGameCancel, saveGameOverwriteList and saveGameOverwriteEmpty.
    /// </summary>
    public sealed class SaveGameView : ToolkitView
    {
        private const float k_rowHeight = 64f;

        private readonly ISaveGameCatalog m_catalog;
        private readonly SaveSlotSummary m_draft;
        private readonly Action<SaveSlotSummary> m_saved;
        private readonly Func<DateTime> m_clock;
        private readonly TextField m_name;
        private readonly ListView m_overwrite;
        private readonly List<SaveSlotSummary> m_manual = new List<SaveSlotSummary>();
        private string m_armedId;

        /// <summary>Shows <paramref name="draft"/>, the running game as the catalog would store it. <paramref name="saved"/>
        /// runs after a successful save; <paramref name="cancelled"/> when the player backs out.</summary>
        public SaveGameView(VisualElement root, ISaveGameCatalog catalog, SaveSlotSummary draft, Action<SaveSlotSummary> saved,
            Action cancelled, Func<DateTime> clock = null) : base(root)
        {
            m_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            m_draft = draft ?? throw new ArgumentNullException(nameof(draft));
            m_saved = saved;
            m_clock = clock ?? (() => DateTime.Now);
            m_name = Root.Q<TextField>("saveGameName");
            m_overwrite = Root.Q<ListView>("saveGameOverwriteList");

            Root.Q<Label>("saveGameSubtitle").text = draft.Subtitle;
            SaveScreens.ApplySnapshot(Root.Q("saveGameSnapshot"), draft.Snapshot);
            VisualElement stats = Root.Q("saveGameStats");
            stats.Clear();
            SaveScreens.AddStats(stats, draft.Stats);
            var played = new Label(SaveSlotText.PlayTime(draft.PlayTime) + " played");
            played.AddToClassList("save-card__meta");
            stats.Add(played);

            m_name.value = draft.DisplayName;
            m_name.textEdition.placeholder = draft.DisplayName;
            m_name.RegisterCallback<KeyDownEvent>(HandleNameKey, TrickleDown.TrickleDown);
            Own(() => m_name.UnregisterCallback<KeyDownEvent>(HandleNameKey, TrickleDown.TrickleDown));
            Click("saveGameConfirm", SaveAsNew);
            Click("saveGameCancel", () => cancelled?.Invoke());

            m_overwrite.fixedItemHeight = k_rowHeight;
            m_overwrite.selectionType = SelectionType.None;
            m_overwrite.makeItem = MakeRow;
            m_overwrite.bindItem = BindRow;
            m_overwrite.itemsSource = m_manual;
            OwnVisualCleanup(() => m_overwrite.itemsSource = null);
            m_catalog.Changed += Refresh;
            Own(() => m_catalog.Changed -= Refresh);
            Refresh();
            m_name.Focus();
            m_name.SelectAll();
        }

        /// <summary>Saves listed for overwriting: manual saves, newest first.</summary>
        public IReadOnlyList<SaveSlotSummary> Overwritable => m_manual;

        /// <summary>Id of the save whose Overwrite awaits its confirming click, or null.</summary>
        public string ArmedId => m_armedId;

        /// <summary>Stores the running game as a new save under the typed name, or the suggested name when blank.</summary>
        public void SaveAsNew()
        {
            Store(null);
        }

        /// <summary>The first call arms <paramref name="slot"/>; a second call on the same save overwrites it.</summary>
        public void Overwrite(SaveSlotSummary slot)
        {
            if (slot == null)
            {
                return;
            }

            if (m_armedId != slot.Id)
            {
                m_armedId = slot.Id;
                m_overwrite.RefreshItems();
                return;
            }

            Store(slot);
        }

        /// <summary>Disarms a pending overwrite. Returns false when none was armed, so the caller can close the dialog.</summary>
        public bool HandleEscape()
        {
            if (m_armedId == null)
            {
                return false;
            }

            m_armedId = null;
            m_overwrite.RefreshItems();
            return true;
        }

        private void Store(SaveSlotSummary overwrite)
        {
            string saveName = string.IsNullOrWhiteSpace(m_name.value) ? m_draft.DisplayName : m_name.value.Trim();
            SaveSlotSummary stored = m_catalog.Save(m_draft.With(displayName: saveName, isAutomatic: false), overwrite);
            if (stored == null)
            {
                return;
            }

            m_armedId = null;
            m_saved?.Invoke(stored);
        }

        private void Refresh()
        {
            SaveScreens.ShowError(Root, "saveGameError", m_catalog);
            m_manual.Clear();
            foreach (SaveSlotSummary slot in m_catalog.Slots)
            {
                if (!slot.IsAutomatic && slot.Condition != SaveSlotCondition.Damaged)
                {
                    m_manual.Add(slot);
                }
            }

            m_manual.Sort((a, b) => b.SavedAt.CompareTo(a.SavedAt));
            if (m_armedId != null && !m_manual.Exists(slot => slot.Id == m_armedId))
            {
                m_armedId = null;
            }

            Root.Q("saveGameOverwriteEmpty").EnableInClassList("hidden", m_manual.Count > 0);
            m_overwrite.EnableInClassList("hidden", m_manual.Count == 0);
            m_overwrite.Rebuild();
        }

        private void HandleNameKey(KeyDownEvent keyEvent)
        {
            if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
            {
                SaveAsNew();
                keyEvent.StopPropagation();
            }
        }

        // Pooled rows keep their callbacks for the list's lifetime; the bound slot is read from userData at click time.
        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("save-row");
            AddPart<VisualElement>(row, "save-row__thumb");
            VisualElement text = AddPart<VisualElement>(row, "save-row__text");
            AddPart<Label>(text, "save-row__name");
            AddPart<Label>(text, "save-row__date");
            AddPart<Label>(row, "save-row__ask").text = "Replace this save?";
            var overwrite = new Button { text = "Overwrite" };
            overwrite.AddToClassList("save-row__overwrite");
            overwrite.RegisterCallback<ClickEvent>(HandleOverwriteClicked);
            row.Add(overwrite);
            var keep = new Button { text = "Keep" };
            keep.AddToClassList("save-row__keep");
            keep.RegisterCallback<ClickEvent>(HandleKeepClicked);
            row.Add(keep);
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            SaveSlotSummary slot = m_manual[index];
            row.userData = slot;
            bool isArmed = slot.Id == m_armedId;
            row.EnableInClassList("save-row--armed", isArmed);
            SaveScreens.ApplySnapshot(row.Q(className: "save-row__thumb"), slot.Snapshot);
            row.Q<Label>(className: "save-row__name").text = slot.DisplayName;
            row.Q<Label>(className: "save-row__date").text = SaveSlotText.Ago(slot.SavedAt, m_clock());
            row.Q(className: "save-row__ask").EnableInClassList("hidden", !isArmed);
            row.Q(className: "save-row__keep").EnableInClassList("hidden", !isArmed);
            Button overwrite = row.Q<Button>(className: "save-row__overwrite");
            overwrite.EnableInClassList("save-row__overwrite--armed", isArmed);
            overwrite.userData = slot;
        }

        private void HandleOverwriteClicked(ClickEvent clickEvent)
        {
            if (clickEvent.currentTarget is VisualElement button && button.userData is SaveSlotSummary slot)
            {
                Overwrite(slot);
            }
        }

        private void HandleKeepClicked(ClickEvent clickEvent)
        {
            HandleEscape();
        }

        private static T AddPart<T>(VisualElement parent, string className) where T : VisualElement, new()
        {
            var part = new T { pickingMode = PickingMode.Ignore };
            part.AddToClassList(className);
            parent.Add(part);
            return part;
        }
    }
}
