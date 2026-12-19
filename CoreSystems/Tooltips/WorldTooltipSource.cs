using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Authored help for a world object. Put it on the object or a parent of its collider; the default world adapter
    /// finds it under the mouse. Call <see cref="SetContent"/> for text that changes at runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldTooltipSource : MonoBehaviour
    {
        [SerializeField] private string m_title;
        [SerializeField] private string m_summary;

        [Tooltip("Longer help shown with F1. Optional.")]
        [SerializeField, TextArea] private string m_explanation;

        [Tooltip("Tooltip anchor relative to this object's position, in world units.")]
        [SerializeField] private Vector3 m_anchorOffset = new Vector3(0f, 1f, 0f);

        private TooltipContent m_content;

        /// <summary>The help to show; built from the authored fields unless <see cref="SetContent"/> replaced it.</summary>
        public TooltipContent Content => m_content ??= new TooltipContent(m_title, m_summary, explanation: m_explanation);

        /// <summary>World-space point the tooltip is placed beside.</summary>
        public Vector3 AnchorPosition => transform.position + m_anchorOffset;

        /// <summary>Replaces the help; null returns to the authored fields.</summary>
        public void SetContent(TooltipContent content)
        {
            m_content = content;
        }

        private void OnValidate()
        {
            m_content = null;
        }
    }

    /// <summary>The default world adapter: resolves a hit collider to the nearest <see cref="WorldTooltipSource"/>.</summary>
    public sealed class ComponentWorldTooltipAdapter : IWorldTooltipAdapter
    {
        /// <inheritdoc/>
        public object Resolve(Collider hit)
        {
            if (hit == null)
            {
                return null;
            }

            WorldTooltipSource source = hit.GetComponentInParent<WorldTooltipSource>();
            return source != null && source.isActiveAndEnabled ? source : null;
        }

        /// <inheritdoc/>
        public TooltipContent Read(object target)
        {
            var source = target as WorldTooltipSource;
            return source != null ? source.Content : null;
        }

        /// <inheritdoc/>
        public Vector3 Anchor(object target)
        {
            var source = target as WorldTooltipSource;
            return source != null ? source.AnchorPosition : Vector3.zero;
        }
    }
}
