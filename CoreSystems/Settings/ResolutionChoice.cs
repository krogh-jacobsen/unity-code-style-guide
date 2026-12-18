using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Pure rules for choosing a display mode from a list. A mode's identity is its width, height and refresh ratio,
    /// never its list index, because the list order can change between runs.
    /// </summary>
    public static class ResolutionChoice
    {
        /// <summary>Dropdown label, for example "1920 x 1080 @ 60Hz".</summary>
        public static string Label(Resolution mode)
            => $"{mode.width} x {mode.height} @ {Mathf.RoundToInt((float)mode.refreshRateRatio.value)}Hz";

        /// <summary>Whether the mode has a positive size and a valid refresh ratio, so its identity can be persisted.</summary>
        public static bool HasIdentity(Resolution mode)
            => mode.width > 0 && mode.height > 0 && mode.refreshRateRatio.denominator != 0;

        /// <summary>Index of the mode with the same size and an equivalent refresh ratio (60/1 equals 120/2), or -1.</summary>
        public static int Find(Resolution[] options, Resolution preferred)
        {
            for (int i = 0; i < options.Length; i++)
            {
                Resolution candidate = options[i];
                bool isSameSize = candidate.width == preferred.width && candidate.height == preferred.height;
                if (isSameSize && candidate.refreshRateRatio.denominator != 0
                    && CompareRefresh(candidate.refreshRateRatio, preferred.refreshRateRatio) == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Deterministic default independent of list order: the current size at its highest refresh, otherwise the
        /// largest area (then width, height and refresh). Returns 0 for an empty or null list.
        /// </summary>
        public static int Fallback(Resolution[] options, Resolution current)
        {
            if (options == null || options.Length == 0)
            {
                return 0;
            }

            int best = -1;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].width != current.width || options[i].height != current.height)
                {
                    continue;
                }

                if (best < 0 || CompareRefresh(options[i].refreshRateRatio, options[best].refreshRateRatio) > 0)
                {
                    best = i;
                }
            }

            if (best >= 0)
            {
                return best;
            }

            best = 0;
            for (int i = 1; i < options.Length; i++)
            {
                if (IsLarger(options[i], options[best]))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Compares refresh ratios exactly by cross-multiplication; an invalid ratio sorts lowest.</summary>
        public static int CompareRefresh(RefreshRate first, RefreshRate second)
        {
            if (first.denominator == 0)
            {
                return second.denominator == 0 ? 0 : -1;
            }

            if (second.denominator == 0)
            {
                return 1;
            }

            ulong left = (ulong)first.numerator * second.denominator;
            ulong right = (ulong)second.numerator * first.denominator;
            return left.CompareTo(right);
        }

        private static bool IsLarger(Resolution candidate, Resolution chosen)
        {
            long area = (long)candidate.width * candidate.height;
            long chosenArea = (long)chosen.width * chosen.height;
            if (area != chosenArea)
            {
                return area > chosenArea;
            }

            if (candidate.width != chosen.width)
            {
                return candidate.width > chosen.width;
            }

            if (candidate.height != chosen.height)
            {
                return candidate.height > chosen.height;
            }

            return CompareRefresh(candidate.refreshRateRatio, chosen.refreshRateRatio) > 0;
        }
    }
}
