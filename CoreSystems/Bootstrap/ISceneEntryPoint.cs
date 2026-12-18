namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// A scene's composition root. After each scene load, <see cref="CoreBootstrapper"/> finds the components that
    /// implement this on the scene's root objects and calls <see cref="Initialize"/> once, before their first Start.
    /// Put one on a root GameObject per scene; it wires that scene's objects to the shared services.
    /// </summary>
    public interface ISceneEntryPoint
    {
        /// <summary>Receives the long-lived services. Called once per scene load.</summary>
        void Initialize(CoreServices services);
    }
}
