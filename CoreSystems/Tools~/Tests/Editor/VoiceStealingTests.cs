using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class VoiceStealingTests
    {
        [Test]
        public void Select_StealsTheLeastImportantVoice()
        {
            // Lower numbers are more important, matching AudioSource.priority.
            int index = VoiceStealing.Select(new[] { 10, 200, 50 }, 100, -1);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void Select_DropsRequestWhenEveryVoiceIsMoreImportant()
        {
            int index = VoiceStealing.Select(new[] { 10, 20, 30 }, 100, -1);

            Assert.That(index, Is.EqualTo(-1));
        }

        [Test]
        public void Select_RotatesThroughEqualPriorityVoices()
        {
            int[] priorities = { 128, 128, 128 };

            int first = VoiceStealing.Select(priorities, 128, -1);
            int second = VoiceStealing.Select(priorities, 128, first);
            int third = VoiceStealing.Select(priorities, 128, second);

            Assert.That(new[] { first, second, third }, Is.EqualTo(new[] { 0, 1, 2 }));
        }
    }
}
