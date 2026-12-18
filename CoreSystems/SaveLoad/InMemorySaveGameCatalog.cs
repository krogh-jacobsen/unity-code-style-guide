using System;
using System.Collections.Generic;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Session-only catalog: every change lives in memory and is gone when the object is. Used for UI previews, sample
    /// saves and tests. Loading is unavailable.
    /// </summary>
    public sealed class InMemorySaveGameCatalog : ISaveGameCatalog
    {
        private readonly List<SaveSlotSummary> m_slots;
        private readonly IReadOnlyList<SaveSlotSummary> m_readOnlySlots;
        private readonly Func<DateTime> m_clock;
        private int m_nextId;

        /// <summary>Starts with a copy of <paramref name="slots"/>. <paramref name="clock"/> supplies save times; it
        /// defaults to <see cref="DateTime.Now"/>.</summary>
        public InMemorySaveGameCatalog(IEnumerable<SaveSlotSummary> slots = null, Func<DateTime> clock = null)
        {
            m_slots = slots != null ? new List<SaveSlotSummary>(slots) : new List<SaveSlotSummary>();
            m_readOnlySlots = m_slots.AsReadOnly();
            m_clock = clock ?? (() => DateTime.Now);
            m_nextId = m_slots.Count;
        }

        /// <inheritdoc/>
        public event Action Changed;

        /// <inheritdoc/>
        public IReadOnlyList<SaveSlotSummary> Slots => m_readOnlySlots;

        /// <inheritdoc/>
        public string LastError => null;

        /// <inheritdoc/>
        public bool CanLoad => false;

        /// <inheritdoc/>
        public string LoadUnavailableReason => "Loading isn't available here. These saves last until the scene changes.";

        /// <inheritdoc/>
        public void Refresh()
        {
            Changed?.Invoke();
        }

        /// <inheritdoc/>
        public void Load(SaveSlotSummary slot)
        {
        }

        /// <inheritdoc/>
        public SaveSlotSummary Save(SaveSlotSummary draft, SaveSlotSummary overwrite = null)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            int index = overwrite != null ? IndexOf(overwrite) : -1;
            SaveSlotSummary stored = draft.With(id: index >= 0 ? overwrite.Id : NewId(), savedAt: m_clock());
            if (index >= 0)
            {
                m_slots[index] = stored;
            }
            else
            {
                m_slots.Add(stored);
            }

            Changed?.Invoke();
            return stored;
        }

        /// <inheritdoc/>
        public bool Rename(SaveSlotSummary slot, string displayName)
        {
            int index = IndexOf(slot);
            if (index < 0 || string.IsNullOrWhiteSpace(displayName))
            {
                return false;
            }

            // A named autosave becomes a regular save, so the rotation never overwrites it.
            m_slots[index] = m_slots[index].With(displayName: displayName.Trim(), isAutomatic: false);
            Changed?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public SaveSlotSummary Duplicate(SaveSlotSummary slot)
        {
            int index = IndexOf(slot);
            if (index < 0)
            {
                return null;
            }

            SaveSlotSummary source = m_slots[index];
            SaveSlotSummary copy = source.With(NewId(), source.DisplayName + " (copy)", m_clock(), false);
            m_slots.Add(copy);
            Changed?.Invoke();
            return copy;
        }

        /// <inheritdoc/>
        public bool Delete(SaveSlotSummary slot)
        {
            int index = IndexOf(slot);
            if (index < 0)
            {
                return false;
            }

            m_slots.RemoveAt(index);
            Changed?.Invoke();
            return true;
        }

        private int IndexOf(SaveSlotSummary slot)
        {
            if (slot == null)
            {
                return -1;
            }

            for (int i = 0; i < m_slots.Count; i++)
            {
                if (m_slots[i].Id == slot.Id)
                {
                    return i;
                }
            }

            return -1;
        }

        private string NewId()
        {
            string id;
            do
            {
                id = "session-" + m_nextId++;
            }
            while (m_slots.Exists(slot => slot.Id == id));

            return id;
        }
    }
}
