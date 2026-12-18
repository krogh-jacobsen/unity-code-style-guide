using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Attaches live help to a visual element, for text that changes or is too rich for the plain <c>tooltip</c>
    /// attribute. Dispose the binding when its view, or a recycled list row, ends.
    /// </summary>
    public sealed class TooltipBinding : IDisposable
    {
        private static ConditionalWeakTable<VisualElement, TooltipBinding> s_bindings =
            new ConditionalWeakTable<VisualElement, TooltipBinding>();

        private VisualElement m_element;
        private Func<TooltipContent> m_provider;

        private TooltipBinding(VisualElement element, Func<TooltipContent> provider)
        {
            m_element = element;
            m_provider = provider;
        }

        /// <summary>Attaches <paramref name="provider"/> to <paramref name="element"/>, replacing an earlier binding.</summary>
        public static TooltipBinding Bind(VisualElement element, Func<TooltipContent> provider)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (s_bindings.TryGetValue(element, out TooltipBinding previous))
            {
                previous.Dispose();
            }

            var binding = new TooltipBinding(element, provider);
            s_bindings.Add(element, binding);
            return binding;
        }

        /// <summary>The live binding on <paramref name="element"/>, if any.</summary>
        public static bool TryGet(VisualElement element, out TooltipBinding binding)
        {
            binding = null;
            return element != null && s_bindings.TryGetValue(element, out binding);
        }

        /// <summary>Reads the current content; null after disposal.</summary>
        public TooltipContent Read() => m_provider?.Invoke();

        /// <summary>Detaches the binding and releases the provider; repeated calls do nothing.</summary>
        public void Dispose()
        {
            if (m_element == null)
            {
                return;
            }

            if (s_bindings.TryGetValue(m_element, out TooltipBinding current) && ReferenceEquals(current, this))
            {
                s_bindings.Remove(m_element);
            }

            m_element = null;
            m_provider = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_bindings = new ConditionalWeakTable<VisualElement, TooltipBinding>();
        }
    }
}
