using System;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Dwell, refresh, expansion and dismissal for one help target, with no UI of its own. Times are absolute unscaled
    /// seconds, so help keeps working while the game is paused.
    /// </summary>
    public sealed class TooltipController
    {
        /// <summary>Seconds between content refreshes while a tooltip is visible.</summary>
        public const float RefreshSeconds = 0.25f;

        private object m_target;
        private object m_dismissed;
        private float m_since;
        private float m_nextRefresh;

        /// <summary>The identity being observed, or null.</summary>
        public object Target => m_target;

        /// <summary>The latest content read from the target's provider.</summary>
        public TooltipContent Content { get; private set; }

        /// <summary>Whether the dwell has passed and there is content to show.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>Whether the longer explanation is shown.</summary>
        public bool IsExpanded { get; private set; }

        /// <summary>
        /// Observes <paramref name="target"/> at time <paramref name="now"/>. A new target restarts the dwell; a null
        /// target hides help. The provider is read only once the dwell has passed, then at most every
        /// <see cref="RefreshSeconds"/>.
        /// </summary>
        public void Observe(object target, Func<TooltipContent> provider, float now, float delay)
        {
            if (!ReferenceEquals(target, m_target))
            {
                m_target = target;
                m_since = now;
                m_nextRefresh = now;
                m_dismissed = null;
                Content = null;
                IsVisible = false;
                IsExpanded = false;
            }

            if (target == null || ReferenceEquals(target, m_dismissed) || now - m_since < Math.Max(0f, delay))
            {
                IsVisible = false;
                return;
            }

            if (now >= m_nextRefresh)
            {
                Content = provider?.Invoke();
                m_nextRefresh = now + RefreshSeconds;
            }

            IsVisible = Content != null;
            if (string.IsNullOrEmpty(Content?.Explanation))
            {
                IsExpanded = false;
            }
        }

        /// <summary>Toggles the explanation; true only when one is visible to toggle.</summary>
        public bool ToggleExpanded()
        {
            if (!IsVisible || string.IsNullOrEmpty(Content?.Explanation))
            {
                return false;
            }

            IsExpanded = !IsExpanded;
            return true;
        }

        /// <summary>Hides help until the target changes; true only when a visible tooltip was dismissed.</summary>
        public bool Dismiss()
        {
            bool wasVisible = IsVisible;
            m_dismissed = m_target;
            IsVisible = false;
            IsExpanded = false;
            return wasVisible;
        }

        /// <summary>Forgets the target and content, for navigation, reload or scene unload.</summary>
        public void Clear()
        {
            m_target = null;
            m_dismissed = null;
            Content = null;
            IsVisible = false;
            IsExpanded = false;
        }
    }
}
