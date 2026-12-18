using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// The tooltip card: one non-pickable element added to a panel root, placed beside its anchor and kept on screen.
    /// Styled by the <c>runtime-tooltip</c> classes in the theme.
    /// </summary>
    public sealed class TooltipView : IDisposable
    {
        private const float k_gap = 12f;
        private const float k_margin = 8f;
        private const float k_maxWidth = 380f;

        private readonly VisualElement m_root;
        private readonly VisualElement m_card;
        private readonly Label m_title;
        private readonly Label m_summary;
        private readonly Label m_facts;
        private readonly Label m_restriction;
        private readonly Label m_action;
        private readonly Label m_explanation;
        private readonly Label m_hint;
        private TooltipContent m_content;
        private bool m_isExpanded;
        private Rect m_anchor;

        /// <summary>Adds a hidden card to <paramref name="root"/>, which should fill the screen.</summary>
        public TooltipView(VisualElement root)
        {
            m_root = root ?? throw new ArgumentNullException(nameof(root));
            m_card = new VisualElement { name = "runtimeTooltip", pickingMode = PickingMode.Ignore };
            m_card.AddToClassList("runtime-tooltip");
            m_card.AddToClassList(InputGate.HiddenClass);
            m_title = AddLabel("tooltipTitle", "runtime-tooltip__title");
            m_summary = AddLabel("tooltipSummary", "runtime-tooltip__summary");
            m_facts = AddLabel("tooltipFacts", "runtime-tooltip__facts");
            m_restriction = AddLabel("tooltipRestriction", "runtime-tooltip__restriction");
            m_action = AddLabel("tooltipAction", "muted");
            m_explanation = AddLabel("tooltipExplanation", "runtime-tooltip__explanation");
            m_hint = AddLabel("tooltipHint", "muted");
            root.Add(m_card);
            m_card.RegisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
            m_root.RegisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
        }

        /// <summary>The card element.</summary>
        public VisualElement Card => m_card;

        /// <summary>Whether the card is shown.</summary>
        public bool IsShown => !m_card.ClassListContains(InputGate.HiddenClass);

        /// <summary>Shows <paramref name="content"/> beside <paramref name="anchor"/>, a panel-space rectangle.</summary>
        public void Render(TooltipContent content, bool isExpanded, Rect anchor)
        {
            if (content == null)
            {
                Hide();
                return;
            }

            if (!ReferenceEquals(content, m_content) || isExpanded != m_isExpanded)
            {
                m_content = content;
                m_isExpanded = isExpanded;
                m_summary.EnableInClassList("runtime-tooltip__summary--positive", content.Tone == TooltipTone.Positive);
                m_summary.EnableInClassList("runtime-tooltip__summary--caution", content.Tone == TooltipTone.Caution);
                m_summary.EnableInClassList("runtime-tooltip__summary--danger", content.Tone == TooltipTone.Danger);
                SetText(m_title, content.Title);
                SetText(m_summary, content.Summary);
                SetText(m_facts, string.Join("\n", content.Facts));
                SetText(m_restriction, content.Restriction);
                SetText(m_action, content.ActionHint);
                SetText(m_explanation, isExpanded ? content.Explanation : string.Empty);
                string hint = isExpanded ? "F1: Less information" : "F1: More information";
                SetText(m_hint, content.Explanation.Length == 0 ? string.Empty : hint);
            }

            m_anchor = anchor;
            m_card.RemoveFromClassList(InputGate.HiddenClass);
            m_card.BringToFront();
            Place();
        }

        /// <summary>Hides the card without touching focus or pointer capture.</summary>
        public void Hide()
        {
            if (!m_card.resourcesReleased)
            {
                m_card.AddToClassList(InputGate.HiddenClass);
            }
        }

        /// <summary>Removes the card and drops the content it held.</summary>
        public void Dispose()
        {
            m_root.UnregisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
            m_card.UnregisterCallback<GeometryChangedEvent>(HandleGeometryChanged);
            m_content = null;
            if (!m_card.resourcesReleased)
            {
                m_card.RemoveFromHierarchy();
            }
        }

        private Label AddLabel(string elementName, string className)
        {
            var label = new Label { name = elementName, pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList("wrap");
            label.AddToClassList(className);
            m_card.Add(label);
            return label;
        }

        private void HandleGeometryChanged(GeometryChangedEvent evt)
        {
            if (IsShown)
            {
                Place();
            }
        }

        // Right of the anchor when it fits, otherwise left; then clamped inside the root with a small margin.
        private void Place()
        {
            float viewportWidth = Finite(m_root.resolvedStyle.width);
            float viewportHeight = Finite(m_root.resolvedStyle.height);
            m_card.style.maxWidth = Mathf.Max(0f, Mathf.Min(k_maxWidth, viewportWidth - 2f * k_margin));
            m_card.style.maxHeight = Mathf.Max(0f, viewportHeight - 2f * k_margin);
            float width = Finite(m_card.resolvedStyle.width);
            float height = Finite(m_card.resolvedStyle.height);
            Vector2 local = m_root.WorldToLocal(m_anchor.position);

            float right = local.x + m_anchor.width + k_gap;
            float left = right > viewportWidth - width - k_margin ? local.x - width - k_gap : right;
            float top = local.y + height > viewportHeight - k_margin ? local.y - height - k_gap : local.y;
            m_card.style.left = Mathf.Clamp(left, k_margin, Mathf.Max(k_margin, viewportWidth - width - k_margin));
            m_card.style.top = Mathf.Clamp(top, k_margin, Mathf.Max(k_margin, viewportHeight - height - k_margin));
        }

        private static void SetText(Label label, string text)
        {
            label.text = text;
            label.EnableInClassList(InputGate.HiddenClass, string.IsNullOrEmpty(text));
        }

        private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
    }
}
