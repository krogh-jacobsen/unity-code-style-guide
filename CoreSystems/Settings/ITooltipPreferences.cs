using System;

namespace UnityStarter.CoreSystems
{
    /// <summary>The player's tooltip preferences, read by whichever tooltip system the project uses.</summary>
    public interface ITooltipPreferences
    {
        /// <summary>Raised after preferences change; subscribers release their handler on disposal.</summary>
        event Action SettingsChanged;

        /// <summary>Whether passive help may be shown.</summary>
        bool TooltipsEnabled { get; }

        /// <summary>Non-negative hover/focus delay in unscaled seconds.</summary>
        float DelaySeconds { get; }
    }
}
