using UnityEngine;
using UnityEngine.Audio;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// One logical sound (a clip or random variations) with its playback settings: mixer routing, looping, volume,
    /// pitch range, priority and spatial behaviour. Gameplay requests it through <see cref="AudioEvents"/> or plays it
    /// from an <see cref="AudioEmitter"/>; both configure an <see cref="AudioSource"/> with <see cref="ApplyTo"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SD_NewSound", menuName = "Core Systems/Audio/Sound Definition", order = 0)]
    public sealed class SoundDefinitionDataSO : ScriptableObject
    {
        [Header("Clips")]
        [Tooltip("One or more clips. When several are provided, a random one plays each time.")]
        [SerializeField] private AudioClip[] m_clips;

        [Header("Routing")]
        [Tooltip("Mixer group this sound outputs to. Empty uses the AudioManager's default for the playback type.")]
        [SerializeField] private AudioMixerGroup m_outputGroup;

        [Header("Playback")]
        [Tooltip("Loop the clip, for example music or a machine hum.")]
        [SerializeField] private bool m_isLooping;

        [Tooltip("Linear volume scalar applied to the AudioSource (0..1).")]
        [Range(0f, 1f)]
        [SerializeField] private float m_volume = 1f;

        [Tooltip("Random pitch range (min, max). Set both to 1 for no variation.")]
        [SerializeField] private Vector2 m_pitchRange = new Vector2(1f, 1f);

        [Tooltip("AudioSource priority (0 = highest, 256 = lowest). Also decides which pooled voice a full pool replaces.")]
        [Range(0, 256)]
        [SerializeField] private int m_priority = 128;

        [Header("Spatialization")]
        [Tooltip("0 = pure 2D (constant volume), 1 = fully 3D (positioned with falloff).")]
        [Range(0f, 1f)]
        [SerializeField] private float m_spatialBlend;

        [Tooltip("Distance below which the sound is at full volume (3D only).")]
        [SerializeField] private float m_minDistance = 1f;

        [Tooltip("Distance beyond which the sound no longer attenuates (3D only).")]
        [SerializeField] private float m_maxDistance = 500f;

        [Tooltip("Volume rolloff between min and max distance (3D only).")]
        [SerializeField] private AudioRolloffMode m_rolloffMode = AudioRolloffMode.Linear;

        [Tooltip("Stereo spread in degrees for 3D sources. Wide values (e.g. 160) feel enveloping.")]
        [Range(0f, 360f)]
        [SerializeField] private float m_spread;

        /// <summary>Authored clip array, which may be null or contain null entries. Treat it as read-only.</summary>
        public AudioClip[] Clips => m_clips;

        /// <summary>Whether playback repeats the selected clip until explicitly stopped.</summary>
        public bool IsLooping => m_isLooping;

        /// <summary>Authored linear source-volume multiplier in [0,1], before mixer gain.</summary>
        public float Volume => m_volume;

        /// <summary>Authored minimum/maximum playback-speed multipliers; 1 preserves the original pitch.</summary>
        public Vector2 PitchRange => m_pitchRange;

        /// <summary>Authored voice priority from 0 (highest) through 256 (lowest).</summary>
        public int Priority => m_priority;

        /// <summary>Authored blend from 0 (constant-volume 2D) to 1 (positioned 3D).</summary>
        public float SpatialBlend => m_spatialBlend;

        /// <summary>Whether the authored array has entries; true does not guarantee those entries are non-null.</summary>
        public bool HasClips => m_clips != null && m_clips.Length > 0;

        private void OnValidate()
        {
            if (m_pitchRange.x > m_pitchRange.y)
            {
                m_pitchRange.x = m_pitchRange.y;
            }

            if (m_minDistance > m_maxDistance)
            {
                m_minDistance = m_maxDistance;
            }
        }

        /// <summary>
        /// Returns null for an empty array; otherwise one authored entry, which may itself be null.
        /// Several entries consume Unity random state; a single entry does not.
        /// </summary>
        public AudioClip GetClip()
        {
            if (!HasClips)
            {
                return null;
            }

            return m_clips.Length == 1 ? m_clips[0] : m_clips[Random.Range(0, m_clips.Length)];
        }

        /// <summary>
        /// Configures <paramref name="source"/> from this definition with a selected clip and randomized pitch.
        /// Does not call Play; the caller decides when to start. A null source is ignored.
        /// </summary>
        /// <param name="source">The source to configure; existing settings are overwritten.</param>
        /// <param name="fallbackGroup">Group used only when this definition has no output group of its own.</param>
        public void ApplyTo(AudioSource source, AudioMixerGroup fallbackGroup = null)
        {
            if (source == null)
            {
                return;
            }

            ApplyToWithClip(source, GetClip(), fallbackGroup);
        }

        /// <summary>Applies this definition with an already selected clip, so a pool can validate the clip before
        /// taking a voice without sampling twice.</summary>
        public void ApplyToWithClip(AudioSource source, AudioClip clip, AudioMixerGroup fallbackGroup = null)
        {
            if (source == null)
            {
                return;
            }

            source.clip = clip;
            source.outputAudioMixerGroup = m_outputGroup != null ? m_outputGroup : fallbackGroup;
            source.loop = m_isLooping;
            source.volume = m_volume;
            source.priority = m_priority;
            source.pitch = Mathf.Approximately(m_pitchRange.x, m_pitchRange.y)
                ? m_pitchRange.x
                : Random.Range(m_pitchRange.x, m_pitchRange.y);
            source.spatialBlend = m_spatialBlend;
            source.minDistance = m_minDistance;
            source.maxDistance = m_maxDistance;
            source.rolloffMode = m_rolloffMode;
            source.spread = m_spread;
        }
    }
}
