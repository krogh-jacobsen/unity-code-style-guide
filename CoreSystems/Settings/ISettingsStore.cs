namespace UnityStarter.CoreSystems
{
    /// <summary>Key-value persistence for settings. <see cref="PlayerPrefsSettingsStore"/> is the default;
    /// <see cref="MemorySettingsStore"/> keeps values in memory, for tests or a platform without PlayerPrefs.</summary>
    public interface ISettingsStore
    {
        /// <summary>Whether a value is stored under <paramref name="key"/>.</summary>
        bool HasKey(string key);

        /// <summary>Stored integer, or <paramref name="fallback"/> when absent.</summary>
        int GetInt(string key, int fallback);

        /// <summary>Stores an integer.</summary>
        void SetInt(string key, int value);

        /// <summary>Stored float, or <paramref name="fallback"/> when absent.</summary>
        float GetFloat(string key, float fallback);

        /// <summary>Stores a float.</summary>
        void SetFloat(string key, float value);

        /// <summary>Stored string, or <paramref name="fallback"/> when absent.</summary>
        string GetString(string key, string fallback);

        /// <summary>Stores a string.</summary>
        void SetString(string key, string value);

        /// <summary>Removes a stored value; an absent key is ignored.</summary>
        void DeleteKey(string key);

        /// <summary>Flushes pending writes to durable storage.</summary>
        void Save();
    }
}
