using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>What happened when a payload was restored.</summary>
    public sealed class SaveRestoreReport
    {
        /// <summary>Creates a report.</summary>
        public SaveRestoreReport(IReadOnlyList<string> restored, IReadOnlyList<string> unknown, IReadOnlyList<string> missing)
        {
            Restored = restored;
            Unknown = unknown;
            Missing = missing;
        }

        /// <summary>Keys whose state was restored.</summary>
        public IReadOnlyList<string> Restored { get; }

        /// <summary>Keys in the payload with no registered saveable; their state was skipped, for example a removed object.</summary>
        public IReadOnlyList<string> Unknown { get; }

        /// <summary>Registered keys the payload has no state for; they keep their scene defaults, for example a new object.</summary>
        public IReadOnlyList<string> Missing { get; }
    }

    /// <summary>
    /// Collects the <see cref="ISaveable"/> objects of one gameplay session and turns them into one save payload and back.
    /// The payload is JSON: a list of sections, each with the saveable's key, version and captured state. Plug
    /// <see cref="Capture"/> into <see cref="FileSaveGameCatalog"/>'s capture callback and call <see cref="TryRestore"/>
    /// after the gameplay scene has loaded.
    /// </summary>
    public sealed class SaveRegistry
    {
        private readonly List<ISaveable> m_saveables = new List<ISaveable>();
        private readonly Dictionary<string, ISaveable> m_byKey = new Dictionary<string, ISaveable>(StringComparer.Ordinal);

        /// <summary>Number of registered saveables.</summary>
        public int Count => m_saveables.Count;

        /// <summary>Adds a saveable. Throws when its key is empty or already registered, because a duplicate would make
        /// restore ambiguous.</summary>
        public void Register(ISaveable saveable)
        {
            if (saveable == null)
            {
                throw new ArgumentNullException(nameof(saveable));
            }

            string key = saveable.SaveKey;
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A saveable needs a non-empty SaveKey.", nameof(saveable));
            }

            if (m_byKey.ContainsKey(key))
            {
                throw new InvalidOperationException($"SaveKey '{key}' is already registered.");
            }

            m_byKey.Add(key, saveable);
            m_saveables.Add(saveable);
        }

        /// <summary>Removes a saveable; returns false when it was not registered.</summary>
        public bool Unregister(ISaveable saveable)
        {
            if (saveable == null || !m_byKey.TryGetValue(saveable.SaveKey ?? string.Empty, out ISaveable registered)
                || !ReferenceEquals(registered, saveable))
            {
                return false;
            }

            m_byKey.Remove(saveable.SaveKey);
            m_saveables.Remove(saveable);
            return true;
        }

        /// <summary>Whether a saveable is registered under <paramref name="key"/>.</summary>
        public bool Contains(string key) => key != null && m_byKey.ContainsKey(key);

        /// <summary>Captures every registered saveable, in registration order, as one JSON payload.</summary>
        public string Capture()
        {
            var payload = new Payload { Sections = new Section[m_saveables.Count] };
            for (int i = 0; i < m_saveables.Count; i++)
            {
                ISaveable saveable = m_saveables[i];
                payload.Sections[i] = new Section
                {
                    Key = saveable.SaveKey,
                    Version = saveable.SaveVersion,
                    State = saveable.CaptureState() ?? string.Empty
                };
            }

            return JsonUtility.ToJson(payload);
        }

        /// <summary>
        /// Restores each payload section into the saveable registered under its key. Unknown sections are skipped and
        /// registered saveables without a section keep their state; both are listed in <paramref name="report"/>.
        /// Returns false, restoring nothing, when <paramref name="payload"/> is not a readable payload.
        /// </summary>
        public bool TryRestore(string payload, out SaveRestoreReport report)
        {
            report = null;
            Payload parsed;
            try
            {
                parsed = string.IsNullOrWhiteSpace(payload) ? null : JsonUtility.FromJson<Payload>(payload);
            }
            catch (ArgumentException)
            {
                parsed = null;
            }

            if (parsed == null)
            {
                return false;
            }

            var restored = new List<string>();
            var unknown = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Section section in parsed.Sections ?? Array.Empty<Section>())
            {
                if (section == null || string.IsNullOrEmpty(section.Key) || !seen.Add(section.Key))
                {
                    continue;
                }

                if (m_byKey.TryGetValue(section.Key, out ISaveable saveable))
                {
                    saveable.RestoreState(section.State, section.Version);
                    restored.Add(section.Key);
                }
                else
                {
                    unknown.Add(section.Key);
                }
            }

            var missing = new List<string>();
            foreach (ISaveable saveable in m_saveables)
            {
                if (!seen.Contains(saveable.SaveKey))
                {
                    missing.Add(saveable.SaveKey);
                }
            }

            report = new SaveRestoreReport(restored, unknown, missing);
            return true;
        }

        [Serializable]
        private sealed class Payload
        {
            public Section[] Sections;
        }

        [Serializable]
        private sealed class Section
        {
            public string Key;
            public int Version;
            public string State;
        }
    }
}
