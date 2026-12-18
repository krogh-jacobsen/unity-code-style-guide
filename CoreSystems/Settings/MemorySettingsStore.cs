using System.Collections.Generic;

namespace UnityStarter.CoreSystems
{
    /// <summary>Settings kept in memory for the lifetime of this object. Use it in tests, so they never touch the
    /// developer's real preferences.</summary>
    public sealed class MemorySettingsStore : ISettingsStore
    {
        private readonly Dictionary<string, object> m_values = new Dictionary<string, object>();

        /// <summary>Number of times <see cref="Save"/> was called; lets tests check flushing.</summary>
        public int SaveCount { get; private set; }

        /// <summary>Number of stored keys.</summary>
        public int Count => m_values.Count;

        /// <inheritdoc/>
        public bool HasKey(string key) => m_values.ContainsKey(key);

        /// <inheritdoc/>
        public int GetInt(string key, int fallback)
        {
            return m_values.TryGetValue(key, out object value) && value is int stored ? stored : fallback;
        }

        /// <inheritdoc/>
        public void SetInt(string key, int value) => m_values[key] = value;

        /// <inheritdoc/>
        public float GetFloat(string key, float fallback)
            => m_values.TryGetValue(key, out object value) && value is float stored ? stored : fallback;

        /// <inheritdoc/>
        public void SetFloat(string key, float value) => m_values[key] = value;

        /// <inheritdoc/>
        public string GetString(string key, string fallback)
            => m_values.TryGetValue(key, out object value) && value is string stored ? stored : fallback;

        /// <inheritdoc/>
        public void SetString(string key, string value) => m_values[key] = value;

        /// <inheritdoc/>
        public void DeleteKey(string key) => m_values.Remove(key);

        /// <inheritdoc/>
        public void Save() => SaveCount++;
    }
}
