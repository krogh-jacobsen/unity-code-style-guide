using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Static event hub for one-shot sounds. Gameplay raises an intent ("play this sound here") without a reference to
    /// <see cref="AudioManager"/>; the manager subscribes and decides how to play it.
    /// </summary>
    public static class AudioEvents
    {
        /// <summary>Raised for a positional (3D) one-shot at a world position.</summary>
        public static event Action<SoundDefinitionDataSO, Vector3> SfxRequested;

        /// <summary>Raised for a non-positional (2D) one-shot, such as a UI click.</summary>
        public static event Action<SoundDefinitionDataSO> Sfx2DRequested;

        /// <summary>While true, requests are dropped, so a scripted rebuild (such as loading a save) stays silent.
        /// The caller that sets it clears it.</summary>
        public static bool IsSfxSuppressed { get; set; }

        /// <summary>Requests one 3D sound at a world position in metres; null does nothing.</summary>
        public static void RequestSfx(SoundDefinitionDataSO definition, Vector3 position)
        {
            if (definition != null && !IsSfxSuppressed)
            {
                SfxRequested?.Invoke(definition, position);
            }
        }

        /// <summary>Requests one 2D sound, for example a UI click; null does nothing.</summary>
        public static void RequestSfx2D(SoundDefinitionDataSO definition)
        {
            if (definition != null && !IsSfxSuppressed)
            {
                Sfx2DRequested?.Invoke(definition);
            }
        }

        // Domain reload may be disabled, so statics would otherwise outlive a Play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SfxRequested = null;
            Sfx2DRequested = null;
            IsSfxSuppressed = false;
        }
    }
}
