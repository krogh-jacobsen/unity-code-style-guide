using System;
using System.Collections.Generic;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// The saved games the save and load screens list and act on. The screens only talk to this interface:
    /// <see cref="FileSaveGameCatalog"/> keeps saves on disk and <see cref="InMemorySaveGameCatalog"/> keeps them for one
    /// session.
    /// </summary>
    public interface ISaveGameCatalog
    {
        /// <summary>Raised after a change to <see cref="Slots"/> or <see cref="LastError"/>.</summary>
        event Action Changed;

        /// <summary>Every saved game, in no particular order; the screens sort.</summary>
        IReadOnlyList<SaveSlotSummary> Slots { get; }

        /// <summary>Player-facing failure of the last operation, or null after success. A failed write keeps the old save.</summary>
        string LastError { get; }

        /// <summary>Whether <see cref="Load"/> can open saves at all.</summary>
        bool CanLoad { get; }

        /// <summary>Player-facing reason shown while <see cref="CanLoad"/> is false.</summary>
        string LoadUnavailableReason { get; }

        /// <summary>Re-reads the listing; on failure keeps the previous listing and sets <see cref="LastError"/>.</summary>
        void Refresh();

        /// <summary>Opens <paramref name="slot"/>; does nothing while <see cref="CanLoad"/> is false.</summary>
        void Load(SaveSlotSummary slot);

        /// <summary>Stores <paramref name="draft"/> as a new save, or in place of <paramref name="overwrite"/>. The catalog
        /// assigns the id and save time. Returns the stored summary, or null on failure with <see cref="LastError"/>.</summary>
        SaveSlotSummary Save(SaveSlotSummary draft, SaveSlotSummary overwrite = null);

        /// <summary>Renames a save; a blank name, unknown slot or storage failure returns false.</summary>
        bool Rename(SaveSlotSummary slot, string displayName);

        /// <summary>Copies a save as a new manual save named "… (copy)"; returns the copy, or null on failure.</summary>
        SaveSlotSummary Duplicate(SaveSlotSummary slot);

        /// <summary>Removes a save for good; an unknown slot or storage failure returns false.</summary>
        bool Delete(SaveSlotSummary slot);
    }
}
