namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// One object whose state goes into a saved game. Each saveable owns one section of the save payload and versions
    /// it independently, so a change to one system's data never invalidates the rest of the save.
    /// </summary>
    public interface ISaveable
    {
        /// <summary>Stable, unique key within the scene, such as "player" or a GUID. Never derive it from a display
        /// name or hierarchy path: renaming the object would orphan its saved state.</summary>
        string SaveKey { get; }

        /// <summary>Current version of this section's format. Increase it when <see cref="CaptureState"/> changes shape.</summary>
        int SaveVersion { get; }

        /// <summary>Returns this object's state as text, typically <c>JsonUtility.ToJson</c> of a small serializable struct.</summary>
        string CaptureState();

        /// <summary>Restores state captured by <see cref="CaptureState"/>. <paramref name="version"/> is the
        /// <see cref="SaveVersion"/> it was written with; migrate older versions here.</summary>
        void RestoreState(string state, int version);
    }
}
