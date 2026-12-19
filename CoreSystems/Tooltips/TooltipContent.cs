using System;
using System.Collections.Generic;

namespace UnityStarter.CoreSystems
{
    /// <summary>Accent for the summary line. Colour supplements the written state; it never replaces it.</summary>
    public enum TooltipTone
    {
        /// <summary>Information without a judgement.</summary>
        Neutral,

        /// <summary>Active or available.</summary>
        Positive,

        /// <summary>Waiting, paused or short of something.</summary>
        Caution,

        /// <summary>Blocked or failing.</summary>
        Danger
    }

    /// <summary>Immutable, plain-text help for one control or world object. Facts are copied on creation.</summary>
    public sealed class TooltipContent
    {
        /// <summary>Copies the text; null strings become empty and null facts become none.</summary>
        public TooltipContent(string title, string summary, IEnumerable<string> facts = null, string restriction = null,
            string actionHint = null, string explanation = null, TooltipTone tone = TooltipTone.Neutral)
        {
            Title = title ?? string.Empty;
            Summary = summary ?? string.Empty;
            Facts = facts == null ? Array.Empty<string>() : Array.AsReadOnly(new List<string>(facts).ToArray());
            Restriction = restriction ?? string.Empty;
            ActionHint = actionHint ?? string.Empty;
            Explanation = explanation ?? string.Empty;
            Tone = tone;
        }

        /// <summary>Short heading naming the control or object.</summary>
        public string Title { get; }

        /// <summary>One line on purpose or current state.</summary>
        public string Summary { get; }

        /// <summary>Live facts, one per line, with units included by the provider.</summary>
        public IReadOnlyList<string> Facts { get; }

        /// <summary>Why an action is unavailable, or empty.</summary>
        public string Restriction { get; }

        /// <summary>A suggested next action; the tooltip never performs it.</summary>
        public string ActionHint { get; }

        /// <summary>Longer help shown when the player presses F1, or empty.</summary>
        public string Explanation { get; }

        /// <summary>Accent for <see cref="Summary"/>.</summary>
        public TooltipTone Tone { get; }
    }
}
