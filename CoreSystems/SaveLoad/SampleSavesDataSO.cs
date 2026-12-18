using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Example save cards that seed an in-memory catalog, so the menu and load screen can be designed before real saves
    /// exist. This asset is not save storage; creating a catalog never changes it.
    /// </summary>
    [CreateAssetMenu(fileName = "SampleSaves", menuName = "Core Systems/Save Load/Sample Saves")]
    public sealed class SampleSavesDataSO : ScriptableObject
    {
        [SerializeField] private Entry[] m_entries = Array.Empty<Entry>();

        /// <summary>Number of example saves.</summary>
        public int Count => m_entries?.Length ?? 0;

        /// <summary>Builds a fresh session catalog, dating each save relative to <paramref name="now"/>.</summary>
        public InMemorySaveGameCatalog CreateCatalog(DateTime now)
        {
            var slots = new SaveSlotSummary[Count];
            for (int i = 0; i < slots.Length; i++)
            {
                Entry entry = m_entries[i];
                SaveSlotStat[] stats = entry.Stats != null ? (SaveSlotStat[])entry.Stats.Clone() : null;
                slots[i] = new SaveSlotSummary("sample-" + i, entry.Name, entry.Subtitle, now.AddHours(-entry.SavedHoursAgo),
                    TimeSpan.FromMinutes(entry.PlayMinutes), entry.Automatic, entry.Condition, entry.Snapshot, stats);
            }

            return new InMemorySaveGameCatalog(slots);
        }

        /// <summary>One example save card.</summary>
        [Serializable]
        public struct Entry
        {
            [Tooltip("Player-facing save name.")]
            public string Name;

            [Tooltip("Second card line, such as the chapter or character.")]
            public string Subtitle;

            [Tooltip("How many hours before opening the screen this save was written.")]
            [Min(0f)] public float SavedHoursAgo;

            [Min(0)] public int PlayMinutes;

            public bool Automatic;

            public SaveSlotCondition Condition;

            [Tooltip("Stands in for the screenshot a real save captures.")]
            public Texture2D Snapshot;

            public SaveSlotStat[] Stats;
        }
    }
}
