using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Owns every scene change after the bootstrap: starting a new game, loading a save into the gameplay scene, and
    /// returning to the main menu. One load runs at a time; menus show <see cref="Progress"/> while it does. A save's
    /// payload is held here until the gameplay scene takes it with <see cref="TryTakePendingLoad"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneFlow : MonoBehaviour
    {
        [Tooltip("Main menu scene name. Must be in the build profile's scene list.")]
        [SerializeField] private string m_mainMenuScene = "MainMenu";

        [Tooltip("Gameplay scene a new game or a loaded save opens. Must be in the build profile's scene list.")]
        [SerializeField] private string m_gameplayScene = "Gameplay";

        private string m_pendingPayload;
        private bool m_hasPendingLoad;
        private Coroutine m_loading;

        /// <summary>Raised when a load starts, with the target scene name.</summary>
        public event Action<string> LoadStarted;

        /// <summary>Raised as the load advances, with progress in [0,1].</summary>
        public event Action<float> ProgressChanged;

        /// <summary>Main menu scene name.</summary>
        public string MainMenuScene => m_mainMenuScene;

        /// <summary>Gameplay scene name.</summary>
        public string GameplayScene => m_gameplayScene;

        /// <summary>Whether a scene load is under way; menus ignore input meanwhile.</summary>
        public bool IsLoading => m_loading != null;

        /// <summary>Progress of the current load in [0,1]; 0 when idle.</summary>
        public float Progress { get; private set; }

        private void OnDisable()
        {
            if (m_loading != null)
            {
                StopCoroutine(m_loading);
                m_loading = null;
            }
        }

        /// <summary>Starts a fresh game in the gameplay scene. Returns false while another load runs.</summary>
        public bool StartNewGame()
        {
            // Checked first: clearing the payload of a save that is already loading would start it as a fresh game.
            if (IsLoading)
            {
                return false;
            }

            m_pendingPayload = null;
            m_hasPendingLoad = false;
            return Load(m_gameplayScene);
        }

        /// <summary>Opens the gameplay scene and hands it <paramref name="payload"/> to restore.
        /// Returns false while another load runs.</summary>
        public bool LoadSavedGame(string payload)
        {
            if (IsLoading)
            {
                return false;
            }

            m_pendingPayload = payload;
            m_hasPendingLoad = true;
            if (Load(m_gameplayScene))
            {
                return true;
            }

            // A failed load must not leave the payload for a later, unrelated load of the gameplay scene to consume.
            m_pendingPayload = null;
            m_hasPendingLoad = false;
            return false;
        }

        /// <summary>Returns to the main menu. Returns false while another load runs.</summary>
        public bool ReturnToMainMenu()
        {
            return Load(m_mainMenuScene);
        }

        /// <summary>Hands over a save payload waiting for the gameplay scene, once. False when none is waiting.</summary>
        public bool TryTakePendingLoad(out string payload)
        {
            payload = m_pendingPayload;
            bool hasLoad = m_hasPendingLoad;
            m_pendingPayload = null;
            m_hasPendingLoad = false;
            return hasLoad;
        }

        /// <summary>Loads <paramref name="sceneName"/> in place of the current scene. Logs an error and returns false
        /// when the scene is missing from the build list or another load runs.</summary>
        public bool Load(string sceneName)
        {
            if (IsLoading)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneFlow] Scene '{sceneName}' is not in the build profile's scene list.", this);
                return false;
            }

            m_loading = StartCoroutine(LoadCo(sceneName));
            return true;
        }

        /// <summary>Quits the player, or leaves Play Mode in the Editor.</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Unity reports load progress in 0..0.9 while activation is held, so the menu can show 100% before the switch.
        private IEnumerator LoadCo(string sceneName)
        {
            Time.timeScale = 1f;
            SetProgress(0f);
            CommittedNotification.Invoke(LoadStarted, sceneName);
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f)
            {
                SetProgress(operation.progress / 0.9f);
                yield return null;
            }

            SetProgress(1f);
            yield return null;
            operation.allowSceneActivation = true;
            while (!operation.isDone)
            {
                yield return null;
            }

            m_loading = null;
            Progress = 0f;
        }

        private void SetProgress(float progress)
        {
            Progress = Mathf.Clamp01(progress);
            CommittedNotification.Invoke(ProgressChanged, Progress);
        }
    }
}
