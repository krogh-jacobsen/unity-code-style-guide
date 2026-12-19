using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Owns the runtime URP copies that player graphics settings edit, so authored pipeline assets are never modified
    /// (writing to an authored asset in the Editor would persist into the project). <see cref="Acquire"/> binds a copy of
    /// the active level's pipeline to that level; <see cref="Restore"/> puts the authored pipeline back on every level it
    /// bound, and skips a level whose binding was replaced since. <see cref="Dispose"/> restores, then destroys the copies.
    /// </summary>
    public sealed class RuntimeUrpOverride
    {
        private readonly Dictionary<UniversalRenderPipelineAsset, UniversalRenderPipelineAsset> m_copies =
            new Dictionary<UniversalRenderPipelineAsset, UniversalRenderPipelineAsset>();

        // Recorded once per level, so a copy can never be mistaken for the authored original.
        private readonly Dictionary<int, RenderPipelineAsset> m_authored = new Dictionary<int, RenderPipelineAsset>();

        /// <summary>The URP asset in effect for the current quality level, or null when the pipeline is not URP.</summary>
        public static UniversalRenderPipelineAsset Active => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        /// <summary>Binds and returns an owned copy of the active level's URP asset; null when the pipeline is not URP.</summary>
        public UniversalRenderPipelineAsset Acquire()
        {
            UniversalRenderPipelineAsset active = Active;
            if (active == null || m_copies.ContainsValue(active))
            {
                return active;
            }

            if (!m_copies.TryGetValue(active, out UniversalRenderPipelineAsset copy))
            {
                copy = Object.Instantiate(active);
                copy.name = active.name + " (Player Settings)";
                copy.hideFlags = HideFlags.HideAndDontSave;
                m_copies.Add(active, copy);
            }

            m_authored.TryAdd(QualitySettings.GetQualityLevel(), QualitySettings.renderPipeline);
            QualitySettings.renderPipeline = copy;
            return copy;
        }

        /// <summary>Puts each bound level's authored pipeline back and leaves the current quality level selected.</summary>
        public void Restore()
        {
            if (m_authored.Count == 0)
            {
                return;
            }

            int current = QualitySettings.GetQualityLevel();
            foreach (KeyValuePair<int, RenderPipelineAsset> binding in m_authored)
            {
                if (binding.Key >= QualitySettings.names.Length)
                {
                    continue;
                }

                if (binding.Key != current)
                {
                    QualitySettings.SetQualityLevel(binding.Key, false);
                }

                if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset bound && m_copies.ContainsValue(bound))
                {
                    QualitySettings.renderPipeline = binding.Value;
                }
            }

            if (QualitySettings.GetQualityLevel() != current)
            {
                QualitySettings.SetQualityLevel(current, false);
            }

            m_authored.Clear();
        }

        /// <summary>Restores every bound level, then destroys the owned copies.</summary>
        public void Dispose()
        {
            Restore();
            foreach (UniversalRenderPipelineAsset copy in m_copies.Values)
            {
                if (copy == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Object.Destroy(copy);
                }
                else
                {
                    Object.DestroyImmediate(copy);
                }
            }

            m_copies.Clear();
        }
    }
}
