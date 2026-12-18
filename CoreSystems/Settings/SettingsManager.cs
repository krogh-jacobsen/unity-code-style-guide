using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Owns the settings categories. The bootstrap injects dependencies, then calls <see cref="InitializeSession"/>
    /// once, which loads and applies every assigned category before any UI binds to it. Every category is optional:
    /// leave a field empty to ship without it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsManager : MonoBehaviour
    {
        [Header("Category Controllers (all optional)")]
        [SerializeField] private GraphicsSettingsController m_graphics;
        [SerializeField] private AudioSettingsController m_audio;
        [SerializeField] private CameraSettingsController m_camera;
        [SerializeField] private TooltipSettingsController m_tooltips;

        /// <summary>Graphics category, or null when absent.</summary>
        public GraphicsSettingsController Graphics => m_graphics;

        /// <summary>Audio category, or null when absent.</summary>
        public AudioSettingsController Audio => m_audio;

        /// <summary>Camera category, or null when absent. Gameplay scenes inject their rig into it.</summary>
        public CameraSettingsController Camera => m_camera;

        /// <summary>Tooltip/help category, or null when absent.</summary>
        public TooltipSettingsController Tooltips => m_tooltips;

        /// <summary>Whether <see cref="InitializeSession"/> has loaded the categories.</summary>
        public bool IsInitialized { get; private set; }

        /// <summary>Supplies the audio owner and an optional persistence store to the categories. Call before
        /// <see cref="InitializeSession"/>; a null store keeps PlayerPrefs.</summary>
        public void InjectDependencies(AudioManager audioManager, ISettingsStore store = null)
        {
            foreach (SettingsControllerBase category in Categories())
            {
                if (category != null)
                {
                    category.UseStore(store);
                }
            }

            if (m_audio != null)
            {
                m_audio.InjectDependencies(audioManager);
            }
        }

        /// <summary>Assigns categories in code, for tests or a bootstrap that builds the object at runtime.
        /// Call before <see cref="InitializeSession"/>.</summary>
        public void Configure(GraphicsSettingsController graphics, AudioSettingsController audio,
            CameraSettingsController cameraSettings, TooltipSettingsController tooltips)
        {
            m_graphics = graphics;
            m_audio = audio;
            m_camera = cameraSettings;
            m_tooltips = tooltips;
        }

        /// <summary>Loads and applies each assigned category's persisted values, once.</summary>
        public void InitializeSession()
        {
            if (IsInitialized)
            {
                return;
            }

            IsInitialized = true;
            foreach (SettingsControllerBase category in Categories())
            {
                if (category != null)
                {
                    category.LoadSettings();
                }
            }
        }

        private SettingsControllerBase[] Categories()
        {
            return new SettingsControllerBase[] { m_graphics, m_audio, m_camera, m_tooltips };
        }
    }
}
