using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Saves kept on disk in one folder. Each save is a small header, "&lt;id&gt;.save.json", that the screens list, and
    /// an immutable payload, "&lt;id&gt;.&lt;unique&gt;.data.json", that the header names. Writes are crash-safe: the
    /// payload is written first, then the header is swapped in atomically, and that swap is the only commit point, so an
    /// interrupted save always leaves the previous save complete. A header from another format version lists as
    /// <see cref="SaveSlotCondition.OtherVersion"/>; an unreadable header or a missing payload lists as
    /// <see cref="SaveSlotCondition.Damaged"/>. The game supplies capture and load; without a load callback
    /// <see cref="CanLoad"/> is false.
    /// </summary>
    public sealed class FileSaveGameCatalog : ISaveGameCatalog
    {
        /// <summary>File suffix of a save's header.</summary>
        public const string HeaderSuffix = ".save.json";

        /// <summary>File suffix of a save's payload.</summary>
        public const string PayloadSuffix = ".data.json";

        private static readonly char[] s_pathSeparators = { '/', '\\', ':' };

        private readonly string m_directory;
        private readonly int m_formatVersion;
        private readonly Func<string> m_capturePayload;
        private readonly Action<SaveSlotSummary> m_load;
        private readonly Func<DateTime> m_clock;
        private readonly Action<string, string> m_writeAtomic;
        private readonly List<SaveSlotSummary> m_slots = new List<SaveSlotSummary>();
        private readonly IReadOnlyList<SaveSlotSummary> m_readOnlySlots;
        private readonly Dictionary<string, Header> m_headers = new Dictionary<string, Header>();

        /// <summary>
        /// Lists the saves already in <paramref name="directory"/>, which is created on the first save.
        /// </summary>
        /// <param name="directory">Folder for this catalog's files, for example under Application.persistentDataPath.</param>
        /// <param name="formatVersion">Current save format; positive. Saves with another version are listed but not loaded.</param>
        /// <param name="capturePayload">Returns the payload text for a new save; null writes an empty JSON object.</param>
        /// <param name="load">Opens a <see cref="SaveSlotCondition.Ready"/> save; null leaves loading unavailable.</param>
        /// <param name="clock">Supplies save times; defaults to <see cref="DateTime.Now"/>.</param>
        /// <param name="writeAtomic">Replaces the atomic file writer, for storage-failure tests. It must leave the target
        /// unchanged when it throws. Null uses the flushed sibling-file replacement.</param>
        public FileSaveGameCatalog(string directory, int formatVersion, Func<string> capturePayload = null,
            Action<SaveSlotSummary> load = null, Func<DateTime> clock = null, Action<string, string> writeAtomic = null)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("A save folder is required.", nameof(directory));
            }

            if (formatVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(formatVersion), "The format version must be positive.");
            }

            m_directory = directory;
            m_formatVersion = formatVersion;
            m_capturePayload = capturePayload;
            m_load = load;
            m_clock = clock ?? (() => DateTime.Now);
            m_writeAtomic = writeAtomic ?? WriteAtomic;
            m_readOnlySlots = m_slots.AsReadOnly();
            Refresh();
        }

        /// <inheritdoc/>
        public event Action Changed;

        /// <summary>Folder the saves live in.</summary>
        public string Directory => m_directory;

        /// <inheritdoc/>
        public IReadOnlyList<SaveSlotSummary> Slots => m_readOnlySlots;

        /// <inheritdoc/>
        public string LastError { get; private set; }

        /// <inheritdoc/>
        public bool CanLoad => m_load != null;

        /// <inheritdoc/>
        public string LoadUnavailableReason => "Loading saved games isn't available yet. Your saves are kept.";

        /// <inheritdoc/>
        public void Load(SaveSlotSummary slot)
        {
            int index = IndexOf(slot);
            if (m_load == null || index < 0 || m_slots[index].Condition != SaveSlotCondition.Ready)
            {
                return;
            }

            SetError(null);
            try
            {
                m_load(m_slots[index]);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not load the save: " + exception.Message);
            }
        }

        /// <summary>Reports a game-side payload or scene validation failure through <see cref="LastError"/>.</summary>
        public void ReportLoadFailure(string reason)
        {
            SetError("Could not load the save: " + reason);
        }

        /// <summary>Reads the payload of a listed save; false for an unknown slot or a missing or unreadable file.</summary>
        public bool TryReadPayload(SaveSlotSummary slot, out string payload)
        {
            payload = null;
            if (slot == null || IndexOf(slot) < 0 || !m_headers.TryGetValue(slot.Id, out Header header))
            {
                return false;
            }

            try
            {
                payload = File.ReadAllText(PayloadPath(header));
                SetError(null);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                ReportLoadFailure(exception.Message);
                return false;
            }
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            string[] paths;
            try
            {
                paths = System.IO.Directory.GetFiles(m_directory, "*" + HeaderSuffix);
            }
            catch (DirectoryNotFoundException)
            {
                paths = Array.Empty<string>();
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not list saved games: " + exception.Message);
                return;
            }

            m_slots.Clear();
            m_headers.Clear();
            foreach (string path in paths)
            {
                m_slots.Add(Read(path));
            }

            LastError = null;
            Changed?.Invoke();
        }

        /// <inheritdoc/>
        public SaveSlotSummary Save(SaveSlotSummary draft, SaveSlotSummary overwrite = null)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            SaveSlotSummary stored;
            try
            {
                int index = overwrite != null ? IndexOf(overwrite) : -1;
                stored = draft.With(id: index >= 0 ? overwrite.Id : NewId(), savedAt: m_clock());
                WriteSave(stored, m_formatVersion, m_capturePayload?.Invoke() ?? "{}");
                if (index >= 0)
                {
                    m_slots[index] = stored;
                }
                else
                {
                    m_slots.Add(stored);
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not save the game: " + exception.Message);
                return null;
            }

            LastError = null;
            Changed?.Invoke();
            return stored;
        }

        /// <inheritdoc/>
        public bool Rename(SaveSlotSummary slot, string displayName)
        {
            int index = IndexOf(slot);
            if (index < 0 || string.IsNullOrWhiteSpace(displayName) || !m_headers.TryGetValue(slot.Id, out Header header))
            {
                return false;
            }

            // A named autosave becomes a regular save, so the rotation never overwrites it.
            SaveSlotSummary renamed = m_slots[index].With(displayName: displayName.Trim(), isAutomatic: false);
            Header replacement = ToHeader(renamed, header.FormatVersion);
            replacement.PayloadFile = header.PayloadFile;
            try
            {
                WriteHeader(slot.Id, replacement);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not rename the save: " + exception.Message);
                return false;
            }

            m_headers[slot.Id] = replacement;
            m_slots[index] = renamed;
            LastError = null;
            Changed?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public SaveSlotSummary Duplicate(SaveSlotSummary slot)
        {
            int index = IndexOf(slot);
            if (index < 0 || !m_headers.TryGetValue(slot.Id, out Header header))
            {
                return null;
            }

            SaveSlotSummary copy;
            try
            {
                SaveSlotSummary source = m_slots[index];
                copy = source.With(NewId(), source.DisplayName + " (copy)", m_clock(), false);

                // The copy keeps the original's format version, so an older save stays marked older.
                WriteSave(copy, header.FormatVersion, File.ReadAllText(PayloadPath(header)));
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not duplicate the save: " + exception.Message);
                return null;
            }

            m_slots.Add(copy);
            LastError = null;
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

            try
            {
                File.Delete(HeaderPath(slot.Id));
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                SetError("Could not delete the save: " + exception.Message);
                return false;
            }

            // Removing the header commits deletion. A damaged header has no trusted payload name, so remove every
            // payload this id could own.
            DeletePayloads(slot.Id);
            m_headers.Remove(slot.Id);
            m_slots.RemoveAt(index);
            LastError = null;
            Changed?.Invoke();
            return true;
        }

        private SaveSlotSummary Read(string path)
        {
            string fileName = Path.GetFileName(path);
            string id = fileName.Substring(0, fileName.Length - HeaderSuffix.Length);
            try
            {
                var header = JsonUtility.FromJson<Header>(File.ReadAllText(path));
                if (!IsValid(id, header, out DateTime savedAt))
                {
                    return Damaged(id, path);
                }

                m_headers[id] = header;
                SaveSlotCondition condition = !HasReadablePayload(header) ? SaveSlotCondition.Damaged
                    : header.FormatVersion == m_formatVersion ? SaveSlotCondition.Ready
                    : SaveSlotCondition.OtherVersion;
                return new SaveSlotSummary(id, header.DisplayName, header.Subtitle, savedAt,
                    TimeSpan.FromSeconds(header.PlaySeconds), header.Automatic, condition, null, header.Stats);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is OverflowException
                || IsStorageError(exception))
            {
                return Damaged(id, path);
            }
        }

        private static bool IsValid(string id, Header header, out DateTime savedAt)
        {
            savedAt = default;
            if (header == null || header.FormatVersion <= 0)
            {
                return false;
            }

            double seconds = header.PlaySeconds;
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || seconds > TimeSpan.MaxValue.TotalSeconds)
            {
                return false;
            }

            return IsValidPayloadFile(id, header.PayloadFile)
                && DateTime.TryParse(header.SavedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out savedAt);
        }

        private bool HasReadablePayload(Header header)
        {
            try
            {
                using (File.OpenRead(PayloadPath(header)))
                {
                    return true;
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                return false;
            }
        }

        private static SaveSlotSummary Damaged(string id, string path)
        {
            DateTime savedAt = default;
            try
            {
                savedAt = File.GetLastWriteTime(path);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                // The timestamp is cosmetic; a damaged save still lists so the player can delete it.
            }

            return new SaveSlotSummary(id, id, string.Empty, savedAt, TimeSpan.Zero, condition: SaveSlotCondition.Damaged);
        }

        private static Header ToHeader(SaveSlotSummary slot, int formatVersion)
        {
            var stats = new SaveSlotStat[slot.Stats.Count];
            for (int i = 0; i < stats.Length; i++)
            {
                stats[i] = slot.Stats[i];
            }

            return new Header
            {
                FormatVersion = formatVersion,
                DisplayName = slot.DisplayName,
                Subtitle = slot.Subtitle,
                SavedAt = slot.SavedAt.ToString("o", CultureInfo.InvariantCulture),
                PlaySeconds = slot.PlayTime.TotalSeconds,
                Automatic = slot.IsAutomatic,
                Stats = stats
            };
        }

        private void WriteHeader(string id, Header header)
        {
            m_writeAtomic(HeaderPath(id), JsonUtility.ToJson(header, true));
        }

        private void WriteSave(SaveSlotSummary slot, int formatVersion, string payload)
        {
            Header header = ToHeader(slot, formatVersion);
            header.PayloadFile = slot.Id + "." + Guid.NewGuid().ToString("N") + PayloadSuffix;
            string payloadPath = PayloadPath(header);
            m_headers.TryGetValue(slot.Id, out Header previous);
            try
            {
                m_writeAtomic(payloadPath, payload);

                // The only commit point: until this swap, the previous header still selects its complete payload.
                WriteHeader(slot.Id, header);
            }
            catch
            {
                TryDelete(payloadPath);
                throw;
            }

            m_headers[slot.Id] = header;
            if (previous != null)
            {
                TryDelete(PayloadPath(previous));
            }
        }

        // Flushes a unique sibling file to disk before replacing the target; always cleans up the sibling.
        private void WriteAtomic(string path, string text)
        {
            System.IO.Directory.CreateDirectory(m_directory);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
                    {
                        writer.Write(text);
                    }

                    stream.Flush(true);
                }

                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                TryDelete(temporary);
            }
        }

        private string HeaderPath(string id) => Path.Combine(m_directory, id + HeaderSuffix);

        private string PayloadPath(Header header) => Path.Combine(m_directory, header.PayloadFile);

        private void DeletePayloads(string id)
        {
            try
            {
                foreach (string path in System.IO.Directory.GetFiles(m_directory, id + ".*" + PayloadSuffix))
                {
                    TryDelete(path);
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                // Leftover payloads are unreachable without a header; the next delete of this id retries.
            }
        }

        private static bool IsValidPayloadFile(string id, string fileName)
        {
            return !string.IsNullOrEmpty(fileName)
                && fileName.StartsWith(id + ".", StringComparison.Ordinal)
                && fileName.EndsWith(PayloadSuffix, StringComparison.Ordinal)
                && fileName.IndexOfAny(s_pathSeparators) < 0
                && fileName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        private static bool IsStorageError(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException || exception is SecurityException;
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                // Best-effort cleanup of a file nothing references any more.
            }
        }

        private void SetError(string message)
        {
            if (LastError == message)
            {
                return;
            }

            LastError = message;
            Changed?.Invoke();
        }

        private int IndexOf(SaveSlotSummary slot) => slot != null ? IndexOf(slot.Id) : -1;

        private int IndexOf(string id)
        {
            for (int i = 0; i < m_slots.Count; i++)
            {
                if (m_slots[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private string NewId()
        {
            string stem = "save-" + m_clock().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string id = stem;
            for (int suffix = 2; File.Exists(HeaderPath(id)) || IndexOf(id) >= 0; suffix++)
            {
                id = stem + "-" + suffix;
            }

            return id;
        }

        // JsonUtility serializes public fields; this private DTO is the on-disk header shape.
        [Serializable]
        private sealed class Header
        {
            public int FormatVersion;
            public string DisplayName;
            public string Subtitle;
            public string SavedAt;
            public string PayloadFile;
            public double PlaySeconds;
            public bool Automatic;
            public SaveSlotStat[] Stats;
        }
    }
}
