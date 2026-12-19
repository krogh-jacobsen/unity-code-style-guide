using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Audio owner for pooled one-shot sounds and bus volumes, created by the bootstrap and kept across scenes.
    /// Gameplay requests sounds through <see cref="AudioEvents"/>; looping or scene-owned sounds use an
    /// <see cref="AudioEmitter"/>. Bus volumes are applied here and persisted by <see cref="AudioSettingsController"/>.
    /// The pool size is fixed: a one-shot takes an idle voice first, otherwise <see cref="VoiceStealing"/> decides.
    /// An invalid request (null definition, empty clip list or null clip) leaves the pool unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        private const float k_minVolumeDb = -80f;

        [Header("Mixer")]
        [Tooltip("The project's AudioMixer. Its exposed parameters drive the bus volumes.")]
        [SerializeField] private AudioMixer m_mixer;

        [Header("Default Routing (optional)")]
        [Tooltip("Default group for positional one-shots.")]
        [SerializeField] private AudioMixerGroup m_sfxWorldGroup;

        [Tooltip("Default group for 2D/UI one-shots.")]
        [SerializeField] private AudioMixerGroup m_sfxUIGroup;

        [Header("One-shot Pool")]
        [Tooltip("Number of pooled AudioSources for overlapping one-shots.")]
        [SerializeField, Min(1)] private int m_sfxPoolSize = 12;

        private readonly List<AudioSource> m_sfxPool = new List<AudioSource>();
        private readonly List<int> m_voicePriorities = new List<int>();
        private readonly HashSet<AudioBus> m_failedVolumeBuses = new HashSet<AudioBus>();
        private int m_lastStolenVoice = -1;

        /// <summary>The mixer whose exposed parameters receive bus volumes; null disables volume control.</summary>
        public AudioMixer Mixer => m_mixer;

        /// <summary>Number of pooled one-shot voices.</summary>
        public int PoolSize => m_sfxPool.Count;

        private void Awake()
        {
            BuildPool();
        }

        private void OnEnable()
        {
            AudioEvents.SfxRequested += HandleSfxRequested;
            AudioEvents.Sfx2DRequested += HandleSfx2DRequested;
        }

        private void OnDisable()
        {
            AudioEvents.SfxRequested -= HandleSfxRequested;
            AudioEvents.Sfx2DRequested -= HandleSfx2DRequested;
        }

        /// <summary>
        /// Applies a bus volume from a normalized 0..1 value to the mixer, without persisting it. Uses a logarithmic
        /// mapping so the slider feels even. Does nothing without a mixer or for an unknown bus; a runtime mixer failure
        /// warns once per bus until an application succeeds.
        /// </summary>
        public void SetBusVolume(AudioBus bus, float normalized01)
        {
            string parameter = AudioBusInfo.ExposedVolumeParam(bus);
            if (string.IsNullOrEmpty(parameter) || m_mixer == null)
            {
                return;
            }

            float volume = Mathf.Clamp01(normalized01);
            float decibels = volume <= 0.0001f ? k_minVolumeDb : Mathf.Log10(volume) * 20f;
            if (m_mixer.SetFloat(parameter, decibels))
            {
                m_failedVolumeBuses.Remove(bus);
            }
            else if (Application.isPlaying && m_failedVolumeBuses.Add(bus))
            {
                Debug.LogWarning($"[AudioManager] Could not set '{parameter}' on mixer '{m_mixer.name}'. "
                    + "Check that the parameter is exposed. Further failures are suppressed until one succeeds.", this);
            }
        }

        /// <summary>Plays a positional one-shot immediately, bypassing <see cref="AudioEvents"/>. Returns the voice used,
        /// or null when the request was invalid or dropped by a full pool.</summary>
        public AudioSource PlayOneShot(SoundDefinitionDataSO definition, Vector3 position)
        {
            AudioSource source = PrepareVoice(definition, false);
            if (source == null)
            {
                return null;
            }

            source.transform.position = position;
            source.Play();
            return source;
        }

        /// <summary>Plays a 2D one-shot immediately. Returns the voice used, or null when invalid or dropped.</summary>
        public AudioSource PlayOneShot2D(SoundDefinitionDataSO definition)
        {
            AudioSource source = PrepareVoice(definition, true);
            if (source != null)
            {
                source.Play();
            }

            return source;
        }

        private void BuildPool()
        {
            for (int i = 0; i < Mathf.Max(1, m_sfxPoolSize); i++)
            {
                var child = new GameObject("SfxVoice_" + i);
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                m_sfxPool.Add(source);
            }
        }

        // Selects the clip once, then takes an idle or stealable voice; returns null without touching any voice otherwise.
        private AudioSource PrepareVoice(SoundDefinitionDataSO definition, bool is2D)
        {
            if (definition == null)
            {
                return null;
            }

            AudioClip clip = definition.GetClip();
            if (clip == null)
            {
                return null;
            }

            AudioSource source = FindVoice(definition.Priority);
            if (source == null)
            {
                return null;
            }

            definition.ApplyToWithClip(source, clip, is2D ? m_sfxUIGroup : m_sfxWorldGroup);
            source.loop = false;
            if (is2D)
            {
                source.spatialBlend = 0f;
            }

            return source;
        }

        private AudioSource FindVoice(int requestedPriority)
        {
            for (int i = 0; i < m_sfxPool.Count; i++)
            {
                if (!m_sfxPool[i].isPlaying)
                {
                    return m_sfxPool[i];
                }
            }

            m_voicePriorities.Clear();
            for (int i = 0; i < m_sfxPool.Count; i++)
            {
                m_voicePriorities.Add(m_sfxPool[i].priority);
            }

            int stolen = VoiceStealing.Select(m_voicePriorities, requestedPriority, m_lastStolenVoice);
            if (stolen < 0)
            {
                return null;
            }

            m_lastStolenVoice = stolen;
            return m_sfxPool[stolen];
        }

        private void HandleSfxRequested(SoundDefinitionDataSO definition, Vector3 position)
        {
            PlayOneShot(definition, position);
        }

        private void HandleSfx2DRequested(SoundDefinitionDataSO definition)
        {
            PlayOneShot2D(definition);
        }
    }
}
