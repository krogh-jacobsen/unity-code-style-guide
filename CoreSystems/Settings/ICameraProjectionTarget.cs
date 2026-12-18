namespace UnityStarter.CoreSystems
{
    /// <summary>How a gameplay camera projects the world.</summary>
    public enum CameraProjection
    {
        Perspective,
        Orthographic
    }

    /// <summary>
    /// A camera rig that <see cref="CameraSettingsController"/> drives. Implement it on the project's own camera
    /// controller; <see cref="UnityCameraProjectionTarget"/> covers a plain <see cref="UnityEngine.Camera"/>.
    /// </summary>
    public interface ICameraProjectionTarget
    {
        /// <summary>Switches the rig's projection immediately.</summary>
        void SetProjection(CameraProjection projection);
    }
}
