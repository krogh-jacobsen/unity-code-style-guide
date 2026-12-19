using System.Collections.Generic;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Full-pool arbitration for one-shot voices, kept free of audio hardware so it can be unit tested.
    /// A larger priority number is less important. A request replaces the least important busy voice whose priority is
    /// equal or less important than its own, rotating among ties; it is dropped when every voice is more important.
    /// </summary>
    public static class VoiceStealing
    {
        /// <summary>
        /// Returns the index of the voice to replace, or -1 when the request should be dropped.
        /// </summary>
        /// <param name="voicePriorities">Priority of each busy voice, in pool order.</param>
        /// <param name="requestedPriority">Priority of the incoming sound.</param>
        /// <param name="lastStolen">Index stolen last time, or -1; the search starts after it so ties rotate.</param>
        public static int Select(IReadOnlyList<int> voicePriorities, int requestedPriority, int lastStolen)
        {
            int count = voicePriorities.Count;
            int selected = -1;
            int weakestPriority = requestedPriority;
            for (int offset = 1; offset <= count; offset++)
            {
                int index = (lastStolen + offset + count) % count;
                int priority = voicePriorities[index];
                bool isMoreImportant = priority < weakestPriority;
                bool isLaterTie = selected >= 0 && priority == weakestPriority;
                if (isMoreImportant || isLaterTie)
                {
                    continue;
                }

                selected = index;
                weakestPriority = priority;
            }

            return selected;
        }
    }
}
