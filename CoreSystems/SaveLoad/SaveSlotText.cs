using System;
using System.Globalization;

namespace UnityStarter.CoreSystems
{
    /// <summary>Player-facing wording for save times and durations, shared by the save screens.</summary>
    public static class SaveSlotText
    {
        /// <summary>Play time as "6 h 41 m", or "12 m" under an hour.</summary>
        public static string PlayTime(TimeSpan time)
        {
            return time.TotalHours >= 1
                ? $"{(int)time.TotalHours} h {time.Minutes:D2} m"
                : $"{Math.Max(0, (int)time.TotalMinutes)} m";
        }

        /// <summary>Save time relative to <paramref name="now"/>: "Just now", "4 min ago", "2 h ago", "Yesterday",
        /// "3 days ago", then the date.</summary>
        public static string Ago(DateTime savedAt, DateTime now)
        {
            TimeSpan age = now - savedAt;
            if (age.TotalMinutes < 1)
            {
                return "Just now";
            }

            if (age.TotalHours < 1)
            {
                return $"{(int)age.TotalMinutes} min ago";
            }

            if (savedAt.Date == now.Date)
            {
                return $"{(int)age.TotalHours} h ago";
            }

            if (savedAt.Date == now.Date.AddDays(-1))
            {
                return "Yesterday";
            }

            if (age.TotalDays < 7)
            {
                return $"{(int)Math.Ceiling((now.Date - savedAt.Date).TotalDays)} days ago";
            }

            return savedAt.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>Full save time as "10 Oct 2026, 13:05".</summary>
        public static string SavedAt(DateTime savedAt)
        {
            return savedAt.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        }

        /// <summary>Grouping for the last-played order: "Today", "This week" or "Earlier".</summary>
        public static string Bucket(DateTime savedAt, DateTime now)
        {
            if (savedAt.Date == now.Date)
            {
                return "Today";
            }

            return (now.Date - savedAt.Date).TotalDays < 7 ? "This week" : "Earlier";
        }
    }
}
