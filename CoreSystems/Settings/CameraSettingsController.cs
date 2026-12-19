using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Persists and immediately applies the camera projection preference. A menu scene has no gameplay camera, so the
    /// target is optional: without one the preference is only stored, and a later scene applies it when it injects its rig.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraSettingsController : SettingsControllerBase
    {
        private static readonly string[] s_projectionOptions = { "Perspective", "Orthographic" };

        private CameraProjection m_projection;
        private ICameraProjectionTarget m_target;

        /// <inheritdoc/>
        public override string Category => "Camera";

        /// <summary>Display labels in <see cref="CameraProjection"/> order. Treat as read-only.</summary>
        public string[] ProjectionOptions => s_projectionOptions;

        /// <summary>Whether a scene-local camera rig is injected.</summary>
        public bool HasTarget => m_target != null;

        /// <summary>Selected projection index; changes apply immediately, persist and notify.</summary>
        public int ProjectionIndex
        {
            get => (int)m_projection;
            set
            {
                if (value < 0 || value >= s_projectionOptions.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                if ((int)m_projection == value)
                {
                    return;
                }

                m_projection = (CameraProjection)value;
                Apply();
                SetInt("Projection", value);
                Save();
                RaiseChanged();
            }
        }

        /// <summary>Supplies the scene's camera rig, or null when the scene has none, and applies the current value.</summary>
        public void InjectDependencies(ICameraProjectionTarget target)
        {
            m_target = target;
            Apply();
        }

        /// <inheritdoc/>
        public override void LoadSettings()
        {
            int stored = GetInt("Projection", 0);
            m_projection = stored == 1 ? CameraProjection.Orthographic : CameraProjection.Perspective;
            Apply();
            RaiseChanged();
        }

        /// <inheritdoc/>
        public override void ResetToDefaults()
        {
            m_projection = CameraProjection.Perspective;
            Apply();
            SetInt("Projection", 0);
            Save();
            RaiseChanged();
        }

        private void Apply()
        {
            m_target?.SetProjection(m_projection);
        }
    }
}
