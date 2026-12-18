using System;
using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class SaveSlotTextTests
    {
        private static readonly DateTime s_now = new DateTime(2026, 10, 10, 13, 5, 0);

        [Test]
        public void PlayTime_UsesHoursOnlyFromOneHour()
        {
            Assert.That(SaveSlotText.PlayTime(TimeSpan.FromMinutes(12)), Is.EqualTo("12 m"));
            Assert.That(SaveSlotText.PlayTime(new TimeSpan(6, 41, 0)), Is.EqualTo("6 h 41 m"));
        }

        [TestCase(0, "Just now")]
        [TestCase(4, "4 min ago")]
        [TestCase(125, "2 h ago")]
        public void Ago_DescribesRecentSaves(int minutesAgo, string expected)
        {
            Assert.That(SaveSlotText.Ago(s_now.AddMinutes(-minutesAgo), s_now), Is.EqualTo(expected));
        }

        [Test]
        public void Ago_FallsBackToDaysThenTheDate()
        {
            Assert.That(SaveSlotText.Ago(s_now.AddDays(-1), s_now), Is.EqualTo("Yesterday"));
            Assert.That(SaveSlotText.Ago(s_now.AddDays(-3), s_now), Is.EqualTo("3 days ago"));
            Assert.That(SaveSlotText.Ago(s_now.AddDays(-30), s_now), Is.EqualTo("10 Sep 2026"));
        }

        [Test]
        public void Bucket_GroupsByAge()
        {
            Assert.That(SaveSlotText.Bucket(s_now, s_now), Is.EqualTo("Today"));
            Assert.That(SaveSlotText.Bucket(s_now.AddDays(-2), s_now), Is.EqualTo("This week"));
            Assert.That(SaveSlotText.Bucket(s_now.AddDays(-8), s_now), Is.EqualTo("Earlier"));
        }
    }
}
