using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Owns the Audio_* preferences. Bus volumes are UI percentages (0..100), persisted as normalized 0..1 floats under
    /// "Audio_" + the bus's exposed mixer parameter, plus the two mute toggles. Volumes apply through the injected
    /// <see cref="AudioManager"/>; without one they stay persisted and cached, and the missing manager is reported once.
    /// Slider drags write on every step, so volume setters skip the disk flush; it happens once in OnDisable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioSettingsController : SettingsControllerBase
    {
        // Indexed by AudioBus: Master, Music, Sfx, Ambience, Voice.
        private static readonly float[] s_defaultVolumes = { 80f, 70f, 85f, 60f, 90f };

        private readonly float[] m_volumes = (float[])s_defaultVolumes.Clone();
        private bool m_isMutedWhenUnfocused;
        private bool m_isMuted;
        private bool m_hasFocus = true;
        private bool m_hasLoggedMissingManager;
        private AudioManager m_audioManager;

        /// <inheritdoc/>
        public override string Category => "Audio";

        /// <summary>Master bus percentage in [0,100].</summary>
        public float MasterVolume
        {
            get => GetVolume(AudioBus.Master);
            set => SetVolume(AudioBus.Master, value);
        }

        /// <summary>Music bus percentage in [0,100].</summary>
        public float MusicVolume
        {
            get => GetVolume(AudioBus.Music);
            set => SetVolume(AudioBus.Music, value);
        }

        /// <summary>Sound-effect bus percentage in [0,100].</summary>
        public float SfxVolume
        {
            get => GetVolume(AudioBus.Sfx);
            set => SetVolume(AudioBus.Sfx, value);
        }

        /// <summary>Ambience bus percentage in [0,100].</summary>
        public float AmbienceVolume
        {
            get => GetVolume(AudioBus.Ambience);
            set => SetVolume(AudioBus.Ambience, value);
        }

        /// <summary>Voice bus percentage in [0,100], for narration and dialogue.</summary>
        public float VoiceVolume
        {
            get => GetVolume(AudioBus.Voice);
            set => SetVolume(AudioBus.Voice, value);
        }

        /// <summary>When on, audio pauses while the application window has lost focus.</summary>
        public bool MuteWhenUnfocused
        {
            get => m_isMutedWhenUnfocused;
            set
            {
                m_isMutedWhenUnfocused = value;
                SetBool("MuteWhenUnfocused", value);
                ApplyFocusMute();
                Save();
                RaiseChanged();
            }
        }

        /// <summary>Master mute that keeps every slider value. Drives <see cref="AudioListener.volume"/>.</summary>
        public bool MuteAll
        {
            get => m_isMuted;
            set
            {
                m_isMuted = value;
                SetBool("MuteAll", value);
                ApplyMuteAll();
                Save();
                RaiseChanged();
            }
        }

        private void Awake()
        {
            m_hasFocus = Application.isFocused;
        }

        private void OnDisable()
        {
            Save();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            SetFocus(hasFocus);
        }

        /// <summary>Supplies the audio owner before loading settings. Null keeps volumes cached and persisted only.</summary>
        public void InjectDependencies(AudioManager audioManager)
        {
            m_audioManager = audioManager;
            m_hasLoggedMissingManager = false;
        }

        /// <summary>Volume percentage of <paramref name="bus"/>; an unknown bus throws.</summary>
        public float GetVolume(AudioBus bus) => m_volumes[BusIndex(bus)];

        /// <summary>Clamps to [0,100], persists, applies to the mixer and notifies.</summary>
        public void SetVolume(AudioBus bus, float percent)
        {
            int index = BusIndex(bus);
            m_volumes[index] = Mathf.Clamp(percent, 0f, 100f);
            SetFloat(AudioBusInfo.ExposedVolumeParam(bus), m_volumes[index] / 100f);
            ApplyVolume(bus);
            RaiseChanged();
        }

        /// <summary>Records focus changes; the engine calls this through OnApplicationFocus, tests call it directly.</summary>
        public void SetFocus(bool hasFocus)
        {
            m_hasFocus = hasFocus;
            ApplyFocusMute();
        }

        /// <inheritdoc/>
        public override void LoadSettings()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                float stored = GetFloat(AudioBusInfo.ExposedVolumeParam(bus), s_defaultVolumes[(int)bus] / 100f);
                m_volumes[(int)bus] = Mathf.Clamp(stored * 100f, 0f, 100f);
            }

            m_isMutedWhenUnfocused = GetBool("MuteWhenUnfocused", false);
            m_isMuted = GetBool("MuteAll", false);
            ApplyAll();
            RaiseChanged();
        }

        /// <inheritdoc/>
        public override void ResetToDefaults()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                m_volumes[(int)bus] = s_defaultVolumes[(int)bus];
                SetFloat(AudioBusInfo.ExposedVolumeParam(bus), s_defaultVolumes[(int)bus] / 100f);
            }

            m_isMutedWhenUnfocused = false;
            m_isMuted = false;
            SetBool("MuteWhenUnfocused", false);
            SetBool("MuteAll", false);
            ApplyAll();
            Save();
            RaiseChanged();
        }

        private void ApplyAll()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                ApplyVolume(bus);
            }

            ApplyMuteAll();
            ApplyFocusMute();
        }

        private void ApplyVolume(AudioBus bus)
        {
            if (m_audioManager != null)
            {
                m_audioManager.SetBusVolume(bus, m_volumes[(int)bus] / 100f);
            }
            else if (!m_hasLoggedMissingManager)
            {
                m_hasLoggedMissingManager = true;
                Debug.LogWarning("[AudioSettingsController] No AudioManager injected; volume settings stay cached.", this);
            }
        }

        private void ApplyMuteAll()
        {
            AudioListener.volume = m_isMuted ? 0f : 1f;
        }

        private void ApplyFocusMute()
        {
            AudioListener.pause = m_isMutedWhenUnfocused && !m_hasFocus;
        }

        private static int BusIndex(AudioBus bus)
        {
            int index = (int)bus;
            if (index < 0 || index >= s_defaultVolumes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(bus));
            }

            return index;
        }
    }
}
