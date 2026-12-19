using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Base for one settings category owned by <see cref="SettingsManager"/>. UI reads and writes a controller's typed
    /// properties and refreshes on <see cref="SettingsChanged"/>; it never talks to Unity APIs directly. Every property
    /// setter applies its value immediately, persists it under <see cref="KeyPrefix"/> and raises
    /// <see cref="SettingsChanged"/>; there is no staged "Apply" buffer.
    /// </summary>
    public abstract class SettingsControllerBase : MonoBehaviour
    {
        private ISettingsStore m_store;

        /// <summary>Raised after any value changes, including <see cref="ResetToDefaults"/>, so UI can refresh.</summary>
        public event Action SettingsChanged;

        /// <summary>Category name, also the key prefix (for example "Graphics").</summary>
        public abstract string Category { get; }

        /// <summary>Where values persist. Defaults to PlayerPrefs until <see cref="UseStore"/> replaces it.</summary>
        protected ISettingsStore Store => m_store ??= new PlayerPrefsSettingsStore();

        /// <summary>Key prefix for this category, e.g. "Graphics_".</summary>
        protected string KeyPrefix => Category + "_";

        /// <summary>Replaces the persistence store; call before <see cref="LoadSettings"/>. Null restores PlayerPrefs.</summary>
        public void UseStore(ISettingsStore store)
        {
            m_store = store;
        }

        /// <summary>Reads persisted values, seeding first-run defaults from the current Unity state, and applies them.
        /// <see cref="SettingsManager.InitializeSession"/> calls it once per session.</summary>
        public abstract void LoadSettings();

        /// <summary>Restores documented defaults, applies and persists them, and raises <see cref="SettingsChanged"/>.</summary>
        public abstract void ResetToDefaults();

        /// <summary>Invokes <see cref="SettingsChanged"/>. Call after any value changes.</summary>
        protected void RaiseChanged()
        {
            CommittedNotification.Invoke(SettingsChanged);
        }

        protected bool GetBool(string key, bool fallback) => Store.GetInt(KeyPrefix + key, fallback ? 1 : 0) != 0;

        protected void SetBool(string key, bool value) => Store.SetInt(KeyPrefix + key, value ? 1 : 0);

        protected int GetInt(string key, int fallback) => Store.GetInt(KeyPrefix + key, fallback);

        protected void SetInt(string key, int value) => Store.SetInt(KeyPrefix + key, value);

        protected float GetFloat(string key, float fallback) => Store.GetFloat(KeyPrefix + key, fallback);

        protected void SetFloat(string key, float value) => Store.SetFloat(KeyPrefix + key, value);

        protected string GetString(string key, string fallback) => Store.GetString(KeyPrefix + key, fallback);

        protected void SetString(string key, string value) => Store.SetString(KeyPrefix + key, value);

        protected void DeleteKey(string key) => Store.DeleteKey(KeyPrefix + key);

        /// <summary>Flushes the store to disk.</summary>
        protected void Save() => Store.Save();
    }
}
