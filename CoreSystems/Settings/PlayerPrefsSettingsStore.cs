using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>Settings persisted in <see cref="PlayerPrefs"/>, shared by every controller in the player profile.</summary>
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        /// <inheritdoc/>
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);

        /// <inheritdoc/>
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);

        /// <inheritdoc/>
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);

        /// <inheritdoc/>
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);

        /// <inheritdoc/>
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);

        /// <inheritdoc/>
        public string GetString(string key, string fallback) => PlayerPrefs.GetString(key, fallback);

        /// <inheritdoc/>
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);

        /// <inheritdoc/>
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);

        /// <inheritdoc/>
        public void Save() => PlayerPrefs.Save();
    }
}
