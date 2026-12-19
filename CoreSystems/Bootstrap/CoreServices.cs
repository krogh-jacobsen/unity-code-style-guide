using System;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// The long-lived services the bootstrap creates once and hands to every scene through
    /// <see cref="ISceneEntryPoint.Initialize"/>. Scenes receive it; they never look it up globally.
    /// </summary>
    public sealed class CoreServices
    {
        /// <summary>Creates the service set; every argument is required.</summary>
        public CoreServices(AudioManager audio, SettingsManager settings, ISaveGameCatalog saveGames, SceneFlow scenes,
            InputGate input)
        {
            Audio = audio != null ? audio : throw new ArgumentNullException(nameof(audio));
            Settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            SaveGames = saveGames ?? throw new ArgumentNullException(nameof(saveGames));
            Scenes = scenes != null ? scenes : throw new ArgumentNullException(nameof(scenes));
            Input = input ?? throw new ArgumentNullException(nameof(input));
        }

        /// <summary>Pooled one-shot sounds and bus volumes.</summary>
        public AudioManager Audio { get; }

        /// <summary>Initialized settings categories.</summary>
        public SettingsManager Settings { get; }

        /// <summary>Saved games on disk.</summary>
        public ISaveGameCatalog SaveGames { get; }

        /// <summary>Scene loading: new game, load a save, back to the menu.</summary>
        public SceneFlow Scenes { get; }

        /// <summary>Whether pointer and keyboard input belongs to the UI or the world.</summary>
        public InputGate Input { get; }

        /// <summary>The running gameplay session's saveables, or null outside gameplay. Saving captures from it.</summary>
        public SaveRegistry ActiveSaveRegistry { get; private set; }

        /// <summary>Marks <paramref name="registry"/> as the one a save captures; called by the gameplay entry point.</summary>
        public void BeginGameplaySession(SaveRegistry registry)
        {
            ActiveSaveRegistry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>Clears the active registry when its gameplay scene unloads; another session's registry is kept.</summary>
        public void EndGameplaySession(SaveRegistry registry)
        {
            if (ReferenceEquals(ActiveSaveRegistry, registry))
            {
                ActiveSaveRegistry = null;
            }
        }

        /// <summary>Payload for a new save: the active session's capture, or an empty object outside gameplay.</summary>
        public string CaptureActiveSession()
        {
            return ActiveSaveRegistry != null ? ActiveSaveRegistry.Capture() : "{}";
        }
    }
}
