using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Persisted help preferences: tooltips on or off, their delay, first-time tips, and which tips the player has seen.
    /// Contains no UI; a tooltip system reads it through <see cref="ITooltipPreferences"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TooltipSettingsController : SettingsControllerBase, ITooltipPreferences
    {
        private const int k_defaultDelayIndex = 1;
        private static readonly string[] s_delayOptions = { "Fast", "Normal", "Slow" };
        private static readonly float[] s_delaySeconds = { 0.25f, 0.5f, 0.9f };

        private readonly HashSet<string> m_seenTips = new HashSet<string>();
        private bool m_isEnabled = true;
        private bool m_isShowingTips = true;
        private int m_delayIndex = k_defaultDelayIndex;

        /// <inheritdoc/>
        public override string Category => "Tooltips";

        /// <summary>Whether passive help is shown.</summary>
        public bool TooltipsEnabled
        {
            get => m_isEnabled;
            set
            {
                if (m_isEnabled == value)
                {
                    return;
                }

                m_isEnabled = value;
                SetBool("Enabled", value);
                Commit();
            }
        }

        /// <summary>Whether first-time tips may open. Seen tips stay seen while this is off.</summary>
        public bool ShowTips
        {
            get => m_isShowingTips;
            set
            {
                if (m_isShowingTips == value)
                {
                    return;
                }

                m_isShowingTips = value;
                SetBool("ShowTips", value);
                Commit();
            }
        }

        /// <summary>Delay labels in index order. Treat as read-only.</summary>
        public string[] DelayOptions => s_delayOptions;

        /// <summary>Selected delay index in [0,2].</summary>
        public int DelayIndex
        {
            get => m_delayIndex;
            set
            {
                if (value < 0 || value >= s_delaySeconds.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                if (value == m_delayIndex)
                {
                    return;
                }

                m_delayIndex = value;
                SetInt("Delay", value);
                Commit();
            }
        }

        /// <summary>Unscaled delay in seconds: 0.25, 0.5 or 0.9.</summary>
        public float DelaySeconds => s_delaySeconds[m_delayIndex];

        /// <summary>Number of tips this player profile has already seen.</summary>
        public int SeenTipCount => m_seenTips.Count;

        /// <summary>Whether the tip with stable <paramref name="id"/> was already shown.</summary>
        public bool HasSeenTip(string id) => !string.IsNullOrEmpty(id) && m_seenTips.Contains(id);

        /// <summary>Records a shown tip. Ids must not contain commas; empty ids and repeats are ignored.</summary>
        public void MarkTipSeen(string id)
        {
            if (string.IsNullOrEmpty(id) || id.IndexOf(',') >= 0 || !m_seenTips.Add(id))
            {
                return;
            }

            SetString("SeenTips", string.Join(",", m_seenTips));
            Commit();
        }

        /// <summary>Forgets every seen tip so each shows again.</summary>
        public void ResetSeenTips()
        {
            if (m_seenTips.Count == 0)
            {
                return;
            }

            m_seenTips.Clear();
            SetString("SeenTips", string.Empty);
            Commit();
        }

        /// <inheritdoc/>
        public override void LoadSettings()
        {
            m_isEnabled = GetBool("Enabled", true);
            m_isShowingTips = GetBool("ShowTips", true);
            int delay = GetInt("Delay", k_defaultDelayIndex);
            m_delayIndex = delay >= 0 && delay < s_delaySeconds.Length ? delay : k_defaultDelayIndex;
            m_seenTips.Clear();
            foreach (string id in GetString("SeenTips", string.Empty).Split(','))
            {
                if (id.Length > 0)
                {
                    m_seenTips.Add(id);
                }
            }

            RaiseChanged();
        }

        /// <inheritdoc/>
        public override void ResetToDefaults()
        {
            m_isEnabled = true;
            m_isShowingTips = true;
            m_delayIndex = k_defaultDelayIndex;
            m_seenTips.Clear();
            SetBool("Enabled", true);
            SetBool("ShowTips", true);
            SetInt("Delay", k_defaultDelayIndex);
            SetString("SeenTips", string.Empty);
            Commit();
        }

        private void Commit()
        {
            Save();
            RaiseChanged();
        }
    }
}
