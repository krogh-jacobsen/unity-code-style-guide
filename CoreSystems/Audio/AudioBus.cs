namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Player-adjustable volume buses. Each has an exposed volume parameter on the mixer, named by
    /// <see cref="AudioBusInfo.ExposedVolumeParam"/> and driven through <see cref="AudioManager.SetBusVolume"/>.
    /// Which group a sound plays through is set on its <see cref="SoundDefinitionDataSO"/>, not by this enum.
    /// </summary>
    public enum AudioBus
    {
        Master,
        Music,
        Sfx,
        Ambience,
        Voice
    }

    /// <summary>Maps an <see cref="AudioBus"/> to the volume parameter exposed on the mixer.</summary>
    public static class AudioBusInfo
    {
        /// <summary>The exposed mixer parameter for a bus, or null for a value outside <see cref="AudioBus"/>.</summary>
        public static string ExposedVolumeParam(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Master:
                    return "MasterVolume";
                case AudioBus.Music:
                    return "MusicVolume";
                case AudioBus.Sfx:
                    return "SFXVolume";
                case AudioBus.Ambience:
                    return "AmbienceVolume";
                case AudioBus.Voice:
                    return "VoiceVolume";
                default:
                    return null;
            }
        }
    }
}
