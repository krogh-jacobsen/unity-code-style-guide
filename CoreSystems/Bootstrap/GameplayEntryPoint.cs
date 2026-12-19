using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Sample composition root for a gameplay scene. On <see cref="Initialize"/> it registers every <see cref="ISaveable"/>
    /// in the scene with a new <see cref="SaveRegistry"/>, restores a pending save if one was loaded, hands the camera rig
    /// to the camera settings, and wires the pause menu. It is itself a saveable that records play time.
    /// Copy and extend it per game: this is where a scene's own systems are connected.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplayEntryPoint : MonoBehaviour, ISceneEntryPoint, ISaveable
    {
        private const int k_version = 1;

        [Tooltip("Optional pause menu in this scene.")]
        [SerializeField] private PauseMenuController m_pauseMenu;

        [Tooltip("Optional component implementing ICameraProjectionTarget, such as UnityCameraProjectionTarget.")]
        [SerializeField] private MonoBehaviour m_cameraTarget;

        [Tooltip("Second line on save cards made in this scene.")]
        [SerializeField] private string m_saveSubtitle = "Gameplay";

        private readonly List<MonoBehaviour> m_behaviours = new List<MonoBehaviour>();
        private CoreServices m_services;
        private SaveRegistry m_registry;
        private double m_restoredPlaySeconds;
        private float m_sessionStartTime;

        /// <inheritdoc/>
        public string SaveKey => "session";

        /// <inheritdoc/>
        public int SaveVersion => k_version;

        /// <summary>This scene's saveables; null before initialization.</summary>
        public SaveRegistry Registry => m_registry;

        /// <summary>Last restore result, or null when the session started fresh.</summary>
        public SaveRestoreReport LastRestore { get; private set; }

        /// <summary>Total play time including the restored save's.</summary>
        public TimeSpan PlayTime => TimeSpan.FromSeconds(m_restoredPlaySeconds + (Time.unscaledTime - m_sessionStartTime));

        private void OnDestroy()
        {
            if (m_services == null)
            {
                return;
            }

            m_services.EndGameplaySession(m_registry);
            if (m_services.Settings.Camera != null)
            {
                m_services.Settings.Camera.InjectDependencies(null);
            }
        }

        /// <inheritdoc/>
        public void Initialize(CoreServices services)
        {
            m_services = services ?? throw new ArgumentNullException(nameof(services));
            m_sessionStartTime = Time.unscaledTime;
            m_registry = new SaveRegistry();
            RegisterSceneSaveables();
            services.BeginGameplaySession(m_registry);
            RestorePendingSave();

            if (services.Settings.Camera != null)
            {
                services.Settings.Camera.InjectDependencies(m_cameraTarget as ICameraProjectionTarget);
            }

            if (m_pauseMenu != null)
            {
                m_pauseMenu.InjectDependencies(services, DescribeSave);
            }
        }

        /// <summary>The running game as a save card; the catalog assigns its id and time. Extend Stats per game.</summary>
        public SaveSlotSummary DescribeSave()
        {
            string saveName = "Save " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            return new SaveSlotSummary(null, saveName, m_saveSubtitle, DateTime.Now, PlayTime);
        }

        /// <inheritdoc/>
        public string CaptureState()
        {
            return JsonUtility.ToJson(new State { PlaySeconds = PlayTime.TotalSeconds });
        }

        /// <inheritdoc/>
        public void RestoreState(string state, int version)
        {
            if (version == k_version && !string.IsNullOrEmpty(state))
            {
                m_restoredPlaySeconds = Math.Max(0d, JsonUtility.FromJson<State>(state).PlaySeconds);
                m_sessionStartTime = Time.unscaledTime;
            }
        }

        // Scene saveables are found once at load; objects spawned later register through Registry themselves.
        private void RegisterSceneSaveables()
        {
            m_registry.Register(this);
            m_behaviours.Clear();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, m_behaviours);
                foreach (MonoBehaviour behaviour in m_behaviours)
                {
                    if (behaviour is ISaveable saveable && !ReferenceEquals(saveable, this))
                    {
                        m_registry.Register(saveable);
                    }
                }
            }

            m_behaviours.Clear();
        }

        private void RestorePendingSave()
        {
            if (!m_services.Scenes.TryTakePendingLoad(out string payload))
            {
                return;
            }

            // Restoring rebuilds state; one-shot sounds it would trigger stay silent.
            AudioEvents.IsSfxSuppressed = true;
            try
            {
                if (!m_registry.TryRestore(payload, out SaveRestoreReport report))
                {
                    Debug.LogError("[GameplayEntryPoint] The save could not be read; starting fresh.", this);
                    return;
                }

                LastRestore = report;
                if (report.Unknown.Count > 0 || report.Missing.Count > 0)
                {
                    Debug.Log($"[GameplayEntryPoint] Restored {report.Restored.Count} sections; "
                        + $"skipped unknown [{string.Join(", ", report.Unknown)}]; "
                        + $"kept defaults for [{string.Join(", ", report.Missing)}].", this);
                }
            }
            finally
            {
                AudioEvents.IsSfxSuppressed = false;
            }
        }

        [Serializable]
        private struct State
        {
            public double PlaySeconds;
        }
    }
}
