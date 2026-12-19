using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>Whether a saved game can be opened as it is.</summary>
    public enum SaveSlotCondition
    {
        /// <summary>Written under the current save format; loads normally.</summary>
        Ready,

        /// <summary>Written under another format version; listed but not loaded, since saves carry no migrations.</summary>
        OtherVersion,

        /// <summary>The file cannot be read; it can only be deleted.</summary>
        Damaged
    }

    /// <summary>One headline figure on a save card, such as level, gold or an in-game date.</summary>
    [Serializable]
    public struct SaveSlotStat
    {
        /// <summary>Row name in the detail table (for example "Level").</summary>
        public string Label;

        /// <summary>Preformatted value (for example "12").</summary>
        public string Value;

        /// <summary>Creates a stat.</summary>
        public SaveSlotStat(string label, string value)
        {
            Label = label;
            Value = value;
        }
    }

    /// <summary>
    /// Everything the save screens show for one saved game, read from the save's header and never from its data.
    /// Instances are immutable; <see cref="With"/> makes a changed copy.
    /// </summary>
    public sealed class SaveSlotSummary
    {
        /// <summary>Creates a summary with its own read-only copy of <paramref name="stats"/>; null means none.</summary>
        public SaveSlotSummary(string id, string displayName, string subtitle, DateTime savedAt, TimeSpan playTime,
            bool isAutomatic = false, SaveSlotCondition condition = SaveSlotCondition.Ready, Texture2D snapshot = null,
            IReadOnlyList<SaveSlotStat> stats = null)
        {
            Id = id;
            DisplayName = displayName ?? string.Empty;
            Subtitle = subtitle ?? string.Empty;
            SavedAt = savedAt;
            PlayTime = playTime;
            IsAutomatic = isAutomatic;
            Condition = condition;
            Snapshot = snapshot;
            Stats = stats == null ? Array.Empty<SaveSlotStat>() : new List<SaveSlotStat>(stats).AsReadOnly();
        }

        /// <summary>Stable identifier the catalog uses for rename, overwrite and delete.</summary>
        public string Id { get; }

        /// <summary>Player-facing save name.</summary>
        public string DisplayName { get; }

        /// <summary>Second line on the card, such as the character, chapter or level name.</summary>
        public string Subtitle { get; }

        /// <summary>Local real-world time the save was written.</summary>
        public DateTime SavedAt { get; }

        /// <summary>Total time played when the game was saved.</summary>
        public TimeSpan PlayTime { get; }

        /// <summary>Written by autosave or quicksave rather than by the player.</summary>
        public bool IsAutomatic { get; }

        /// <summary>Whether the save can be opened.</summary>
        public SaveSlotCondition Condition { get; }

        /// <summary>Screenshot taken when saving; null shows a placeholder. Only the in-memory catalog keeps it.</summary>
        public Texture2D Snapshot { get; }

        /// <summary>Headline figures in display order.</summary>
        public IReadOnlyList<SaveSlotStat> Stats { get; }

        /// <summary>Copy under another id, name, save time or automatic flag; unspecified values are kept.</summary>
        public SaveSlotSummary With(string id = null, string displayName = null, DateTime? savedAt = null, bool? isAutomatic = null)
        {
            return new SaveSlotSummary(id ?? Id, displayName ?? DisplayName, Subtitle, savedAt ?? SavedAt, PlayTime,
                isAutomatic ?? IsAutomatic, Condition, Snapshot, Stats);
        }
    }
}
