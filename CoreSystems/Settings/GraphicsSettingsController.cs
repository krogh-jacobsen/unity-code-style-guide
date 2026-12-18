using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Applies and persists the Graphics_* preferences. A named quality preset owns VSync, texture quality, anisotropic
    /// filtering, render scale and HDR: selecting one (or resetting) takes that level's authored values, and changing any
    /// of them afterwards reports the preset as Custom. Render scale and HDR edit an owned runtime URP copy
    /// (<see cref="RuntimeUrpOverride"/>), restored on disable. Window mode, resolution, frame-rate limit and the FPS
    /// counter are independent of presets.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GraphicsSettingsController : SettingsControllerBase
    {
        /// <summary>Smallest render scale the player can choose.</summary>
        public const float MinRenderScale = 0.5f;

        /// <summary>Largest render scale the player can choose.</summary>
        public const float MaxRenderScale = 2f;

        private const float k_defaultRenderScale = 1f;
        private static readonly int[] s_frameRateValues = { -1, 30, 60, 120, 144 };
        private static readonly string[] s_windowModeOptions = { "Fullscreen", "Borderless", "Windowed" };
        private static readonly string[] s_textureQualityOptions = { "Low", "Medium", "High" };
        private static readonly string[] s_anisotropicOptions = { "Disable", "Enable", "Force Enable" };
        private static readonly string[] s_resolutionKeys =
        {
            "ResolutionWidth", "ResolutionHeight", "ResolutionRefreshNumerator", "ResolutionRefreshDenominator"
        };

        private readonly RuntimeUrpOverride m_urp = new RuntimeUrpOverride();
        private Resolution[] m_resolutions;
        private string[] m_resolutionOptions;
        private string[] m_frameRateOptions;
        private string[] m_qualityPresetOptions;
        private WindowMode m_windowMode;
        private int m_resolutionIndex;
        private int m_qualityLevel;
        private bool m_isCustomPreset;
        private bool m_isVSyncOn;
        private int m_frameRateIndex;
        private TextureQuality m_textureQuality;
        private AnisotropicMode m_anisotropic;
        private float m_renderScale = k_defaultRenderScale;
        private bool m_isHdrOn;
        private bool m_isFpsCounterOn;
        private bool m_isLoaded;

        /// <inheritdoc/>
        public override string Category => "Graphics";

        /// <summary>Labels for <see cref="WindowModeIndex"/>.</summary>
        public string[] WindowModeOptions => s_windowModeOptions;

        /// <summary>Labels for <see cref="ResolutionIndex"/>, from the modes captured at initialization.</summary>
        public string[] ResolutionOptions => m_resolutionOptions;

        /// <summary>Labels for <see cref="QualityPresetIndex"/>: the project's quality levels, then "Custom".</summary>
        public string[] QualityPresetOptions => m_qualityPresetOptions;

        /// <summary>Labels for <see cref="FrameRateLimitIndex"/>.</summary>
        public string[] FrameRateOptions => m_frameRateOptions;

        /// <summary>Labels for <see cref="TextureQualityIndex"/>.</summary>
        public string[] TextureQualityOptions => s_textureQualityOptions;

        /// <summary>Labels for <see cref="AnisotropicIndex"/>.</summary>
        public string[] AnisotropicOptions => s_anisotropicOptions;

        /// <summary>Index of the synthetic "Custom" entry in <see cref="QualityPresetOptions"/>.</summary>
        public int CustomPresetIndex => m_qualityPresetOptions != null ? m_qualityPresetOptions.Length - 1 : 0;

        /// <summary>Index into <see cref="WindowModeOptions"/>.</summary>
        public int WindowModeIndex
        {
            get => (int)m_windowMode;
            set
            {
                m_windowMode = (WindowMode)EnumIndex<WindowMode>(value);
                ApplyWindowModeAndResolution();
                SetInt("WindowMode", (int)m_windowMode);
                Commit();
            }
        }

        /// <summary>Index into <see cref="ResolutionOptions"/>. Persists the mode's identity, not the index.</summary>
        public int ResolutionIndex
        {
            get => m_resolutionIndex;
            set
            {
                m_resolutionIndex = ClampIndex(value, m_resolutions != null ? m_resolutions.Length : 1);
                ApplyWindowModeAndResolution();
                PersistResolution();
                Commit();
            }
        }

        /// <summary>
        /// Index into <see cref="QualityPresetOptions"/>. Selecting a named level takes its authored values; selecting
        /// Custom only flags Custom. Reports <see cref="CustomPresetIndex"/> once a preset value has changed.
        /// </summary>
        public int QualityPresetIndex
        {
            get => m_isCustomPreset ? CustomPresetIndex : m_qualityLevel;
            set
            {
                if (value >= CustomPresetIndex)
                {
                    m_isCustomPreset = true;
                    SetBool("IsCustomPreset", true);
                }
                else
                {
                    ApplyNamedPreset(ClampIndex(value, QualitySettings.names.Length));
                    PersistPreset();
                }

                Commit();
            }
        }

        /// <summary>Whether VSync is on; a preset value.</summary>
        public bool VSync
        {
            get => m_isVSyncOn;
            set
            {
                m_isVSyncOn = value;
                QualitySettings.vSyncCount = value ? 1 : 0;
                SetBool("VSync", value);
                Commit(isPresetValue: true);
            }
        }

        /// <summary>Index into <see cref="TextureQualityOptions"/>; a preset value.</summary>
        public int TextureQualityIndex
        {
            get => (int)m_textureQuality;
            set
            {
                m_textureQuality = (TextureQuality)EnumIndex<TextureQuality>(value);
                QualitySettings.globalTextureMipmapLimit = MipLimit(m_textureQuality);
                SetInt("TextureQuality", (int)m_textureQuality);
                Commit(isPresetValue: true);
            }
        }

        /// <summary>Index into <see cref="AnisotropicOptions"/>; a preset value.</summary>
        public int AnisotropicIndex
        {
            get => (int)m_anisotropic;
            set
            {
                m_anisotropic = (AnisotropicMode)EnumIndex<AnisotropicMode>(value);
                QualitySettings.anisotropicFiltering = (AnisotropicFiltering)(int)m_anisotropic;
                SetInt("Anisotropic", (int)m_anisotropic);
                Commit(isPresetValue: true);
            }
        }

        /// <summary>Render resolution multiplier in [<see cref="MinRenderScale"/>, <see cref="MaxRenderScale"/>];
        /// a preset value.</summary>
        public float RenderScale
        {
            get => m_renderScale;
            set
            {
                m_renderScale = Mathf.Clamp(value, MinRenderScale, MaxRenderScale);
                ApplyRenderPipelineValues();
                SetFloat("RenderScale", m_renderScale);
                Commit(isPresetValue: true);
            }
        }

        /// <summary>Whether HDR rendering is on; a preset value.</summary>
        public bool Hdr
        {
            get => m_isHdrOn;
            set
            {
                m_isHdrOn = value;
                ApplyRenderPipelineValues();
                SetBool("Hdr", value);
                Commit(isPresetValue: true);
            }
        }

        /// <summary>Index into <see cref="FrameRateOptions"/>.</summary>
        public int FrameRateLimitIndex
        {
            get => m_frameRateIndex;
            set
            {
                m_frameRateIndex = ClampIndex(value, s_frameRateValues.Length);
                Application.targetFrameRate = s_frameRateValues[m_frameRateIndex];
                SetInt("FrameRateIndex", m_frameRateIndex);
                Commit();
            }
        }

        /// <summary>Whether an FPS counter should be shown. Nothing is drawn here; the project's HUD reads it.</summary>
        public bool FpsCounter
        {
            get => m_isFpsCounterOn;
            set
            {
                m_isFpsCounterOn = value;
                SetBool("FpsCounter", value);
                Commit();
            }
        }

        private void Awake()
        {
            BuildOptionLists();
        }

        private void OnEnable()
        {
            if (m_isLoaded)
            {
                ApplyAll();
            }
        }

        private void OnDisable()
        {
            m_urp.Dispose();
        }

        /// <inheritdoc/>
        public override void LoadSettings()
        {
            if (m_resolutions == null)
            {
                BuildOptionLists();
            }

            // Each preference defaults to the current Unity/URP state on first run.
            int windowDefault = (int)ToWindowMode(Screen.fullScreenMode);
            m_windowMode = (WindowMode)EnumIndex<WindowMode>(GetInt("WindowMode", windowDefault));
            m_resolutionIndex = LoadResolutionIndex();
            m_qualityLevel = ClampIndex(GetInt("QualityLevel", QualitySettings.GetQualityLevel()), QualitySettings.names.Length);
            m_isCustomPreset = GetBool("IsCustomPreset", false);
            SelectQualityLevel();
            m_isVSyncOn = GetBool("VSync", QualitySettings.vSyncCount > 0);
            int frameRateDefault = FrameRateIndex(Application.targetFrameRate);
            m_frameRateIndex = ClampIndex(GetInt("FrameRateIndex", frameRateDefault), s_frameRateValues.Length);
            int textureDefault = (int)ToTextureQuality(QualitySettings.globalTextureMipmapLimit);
            m_textureQuality = (TextureQuality)EnumIndex<TextureQuality>(GetInt("TextureQuality", textureDefault));
            int anisotropicDefault = (int)QualitySettings.anisotropicFiltering;
            m_anisotropic = (AnisotropicMode)EnumIndex<AnisotropicMode>(GetInt("Anisotropic", anisotropicDefault));
            var urp = RuntimeUrpOverride.Active;
            float scaleDefault = urp != null ? urp.renderScale : k_defaultRenderScale;
            m_renderScale = Mathf.Clamp(GetFloat("RenderScale", scaleDefault), MinRenderScale, MaxRenderScale);
            m_isHdrOn = GetBool("Hdr", urp != null && urp.supportsHDR);
            m_isFpsCounterOn = GetBool("FpsCounter", false);

            m_isLoaded = true;
            ApplyAll();
            RaiseChanged();
        }

        /// <summary>Restores the current screen size, the top quality level's authored values, an unlimited frame rate
        /// and no FPS counter; applies, persists and raises SettingsChanged.</summary>
        public override void ResetToDefaults()
        {
            m_windowMode = ToWindowMode(Screen.fullScreenMode);
            m_resolutionIndex = ResolutionChoice.Fallback(m_resolutions, Screen.currentResolution);
            m_frameRateIndex = 0;
            m_isFpsCounterOn = false;
            ApplyNamedPreset(QualitySettings.names.Length - 1);
            ApplyAll();
            ClearResolutionPreference();
            PersistAll();
            Commit();
        }

        private void BuildOptionLists()
        {
            m_resolutions = Screen.resolutions;
            m_resolutionOptions = new string[m_resolutions.Length];
            for (int i = 0; i < m_resolutions.Length; i++)
            {
                m_resolutionOptions[i] = ResolutionChoice.Label(m_resolutions[i]);
            }

            m_frameRateOptions = new string[s_frameRateValues.Length];
            for (int i = 0; i < s_frameRateValues.Length; i++)
            {
                m_frameRateOptions[i] = s_frameRateValues[i] < 0 ? "Unlimited" : s_frameRateValues[i].ToString();
            }

            string[] names = QualitySettings.names;
            m_qualityPresetOptions = new string[names.Length + 1];
            names.CopyTo(m_qualityPresetOptions, 0);
            m_qualityPresetOptions[names.Length] = "Custom";
        }

        // Quality level first: it selects the URP asset that render scale and HDR are applied to.
        private void ApplyAll()
        {
            SelectQualityLevel();
            ApplyWindowModeAndResolution();
            QualitySettings.vSyncCount = m_isVSyncOn ? 1 : 0;
            Application.targetFrameRate = s_frameRateValues[ClampIndex(m_frameRateIndex, s_frameRateValues.Length)];
            QualitySettings.globalTextureMipmapLimit = MipLimit(m_textureQuality);
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)(int)m_anisotropic;
            ApplyRenderPipelineValues();
        }

        // Selects a named level and takes its authored values from QualitySettings and its URP asset.
        private void ApplyNamedPreset(int level)
        {
            m_qualityLevel = Mathf.Max(0, level);
            m_isCustomPreset = false;
            SelectQualityLevel();
            m_isVSyncOn = QualitySettings.vSyncCount > 0;
            m_textureQuality = ToTextureQuality(QualitySettings.globalTextureMipmapLimit);
            m_anisotropic = (AnisotropicMode)(int)QualitySettings.anisotropicFiltering;
            var urp = RuntimeUrpOverride.Active;
            m_renderScale = urp != null ? Mathf.Clamp(urp.renderScale, MinRenderScale, MaxRenderScale) : k_defaultRenderScale;
            m_isHdrOn = urp != null && urp.supportsHDR;
        }

        private void SelectQualityLevel()
        {
            m_urp.Restore();
            QualitySettings.SetQualityLevel(m_qualityLevel, true);
        }

        private void ApplyWindowModeAndResolution()
        {
            FullScreenMode mode = ToFullScreenMode(m_windowMode);
            if (m_resolutions != null && m_resolutions.Length > 0)
            {
                Resolution resolution = m_resolutions[ClampIndex(m_resolutionIndex, m_resolutions.Length)];
                Screen.SetResolution(resolution.width, resolution.height, mode, resolution.refreshRateRatio);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }
        }

        private void ApplyRenderPipelineValues()
        {
            var urp = m_urp.Acquire();
            if (urp == null)
            {
                return;
            }

            urp.renderScale = m_renderScale;
            urp.supportsHDR = m_isHdrOn;
        }

        // Flushes a setter's change and notifies; preset values also report Custom once settings have loaded.
        private void Commit(bool isPresetValue = false)
        {
            if (isPresetValue && m_isLoaded && !m_isCustomPreset)
            {
                m_isCustomPreset = true;
                SetBool("IsCustomPreset", true);
            }

            Save();
            RaiseChanged();
        }

        private void PersistPreset()
        {
            SetInt("QualityLevel", m_qualityLevel);
            SetBool("IsCustomPreset", m_isCustomPreset);
            SetBool("VSync", m_isVSyncOn);
            SetInt("TextureQuality", (int)m_textureQuality);
            SetInt("Anisotropic", (int)m_anisotropic);
            SetFloat("RenderScale", m_renderScale);
            SetBool("Hdr", m_isHdrOn);
        }

        private void PersistAll()
        {
            SetInt("WindowMode", (int)m_windowMode);
            PersistResolution();
            PersistPreset();
            SetInt("FrameRateIndex", m_frameRateIndex);
            SetBool("FpsCounter", m_isFpsCounterOn);
        }

        // An unavailable saved mode falls back to the current size without replacing the preference.
        private int LoadResolutionIndex()
        {
            if (m_resolutions == null || m_resolutions.Length == 0)
            {
                return 0;
            }

            int match = TryReadResolution(out Resolution preferred) ? ResolutionChoice.Find(m_resolutions, preferred) : -1;
            return match >= 0 ? match : ResolutionChoice.Fallback(m_resolutions, Screen.currentResolution);
        }

        private bool TryReadResolution(out Resolution resolution)
        {
            resolution = new Resolution
            {
                width = GetInt(s_resolutionKeys[0], 0),
                height = GetInt(s_resolutionKeys[1], 0),
                refreshRateRatio = new RefreshRate
                {
                    numerator = unchecked((uint)GetInt(s_resolutionKeys[2], 0)),
                    denominator = unchecked((uint)GetInt(s_resolutionKeys[3], 0))
                }
            };
            return ResolutionChoice.HasIdentity(resolution);
        }

        // An invalid mode has no stable identity, so selecting it clears the preference rather than keep an older one.
        private void PersistResolution()
        {
            if (m_resolutions == null || m_resolutions.Length == 0)
            {
                return;
            }

            Resolution resolution = m_resolutions[ClampIndex(m_resolutionIndex, m_resolutions.Length)];
            if (!ResolutionChoice.HasIdentity(resolution))
            {
                ClearResolutionPreference();
                return;
            }

            SetInt(s_resolutionKeys[0], resolution.width);
            SetInt(s_resolutionKeys[1], resolution.height);
            SetInt(s_resolutionKeys[2], unchecked((int)resolution.refreshRateRatio.numerator));
            SetInt(s_resolutionKeys[3], unchecked((int)resolution.refreshRateRatio.denominator));
        }

        private void ClearResolutionPreference()
        {
            foreach (string key in s_resolutionKeys)
            {
                DeleteKey(key);
            }
        }

        private static int EnumIndex<T>(int value) where T : Enum => Mathf.Clamp(value, 0, Enum.GetValues(typeof(T)).Length - 1);

        private static int ClampIndex(int index, int count) => Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));

        private static int FrameRateIndex(int targetFrameRate)
        {
            int index = Array.IndexOf(s_frameRateValues, targetFrameRate);
            return index >= 0 ? index : 0;
        }

        private static int MipLimit(TextureQuality quality) => quality switch
        {
            TextureQuality.Low => 2,
            TextureQuality.Medium => 1,
            _ => 0
        };

        private static TextureQuality ToTextureQuality(int mipLimit) => mipLimit switch
        {
            >= 2 => TextureQuality.Low,
            1 => TextureQuality.Medium,
            _ => TextureQuality.High
        };

        private static WindowMode ToWindowMode(FullScreenMode mode) => mode switch
        {
            FullScreenMode.ExclusiveFullScreen => WindowMode.Fullscreen,
            FullScreenMode.FullScreenWindow => WindowMode.Borderless,
            _ => WindowMode.Windowed
        };

        private static FullScreenMode ToFullScreenMode(WindowMode mode) => mode switch
        {
            WindowMode.Fullscreen => FullScreenMode.ExclusiveFullScreen,
            WindowMode.Borderless => FullScreenMode.FullScreenWindow,
            _ => FullScreenMode.Windowed
        };
    }
}
