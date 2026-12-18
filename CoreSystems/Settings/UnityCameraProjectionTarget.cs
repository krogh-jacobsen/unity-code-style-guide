using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>Applies <see cref="CameraProjection"/> to the <see cref="Camera"/> on the same GameObject.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class UnityCameraProjectionTarget : MonoBehaviour, ICameraProjectionTarget
    {
        private Camera m_camera;

        private void Awake()
        {
            m_camera = GetComponent<Camera>();
        }

        /// <inheritdoc/>
        public void SetProjection(CameraProjection projection)
        {
            if (m_camera == null)
            {
                m_camera = GetComponent<Camera>();
            }

            m_camera.orthographic = projection == CameraProjection.Orthographic;
        }
    }
}
