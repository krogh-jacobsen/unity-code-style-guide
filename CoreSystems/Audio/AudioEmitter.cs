using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Configures and plays a <see cref="SoundDefinitionDataSO"/> on an attached <see cref="AudioSource"/>.
    /// Use it for scene-owned playback such as menu music, machinery loops or a crackling campfire.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioEmitter : MonoBehaviour
    {
        [Tooltip("The sound definition to play from this emitter.")]
        [SerializeField] private SoundDefinitionDataSO m_definition;

        [Tooltip("Start playing automatically on Start.")]
        [SerializeField] private bool m_isAutoPlay = true;

        private AudioSource m_source;

        /// <summary>The sound this emitter plays; null until assigned.</summary>
        public SoundDefinitionDataSO Definition
        {
            get => m_definition;
            set => m_definition = value;
        }

        /// <summary>Whether the attached source is currently playing.</summary>
        public bool IsPlaying => m_source != null && m_source.isPlaying;

        private void Awake()
        {
            m_source = GetComponent<AudioSource>();
        }

        private void Start()
        {
            if (m_isAutoPlay)
            {
                Play();
            }
        }

        /// <summary>Configures the source from the definition, including its loop setting, and plays it.</summary>
        public void Play()
        {
            if (m_definition == null || !m_definition.HasClips)
            {
                Debug.LogWarning($"[AudioEmitter] '{name}' has no valid sound definition assigned.", this);
                return;
            }

            m_definition.ApplyTo(m_source);
            m_source.Play();
        }

        /// <summary>Stops playback; does nothing when the source is idle.</summary>
        public void Stop()
        {
            if (m_source != null)
            {
                m_source.Stop();
            }
        }
    }
}
