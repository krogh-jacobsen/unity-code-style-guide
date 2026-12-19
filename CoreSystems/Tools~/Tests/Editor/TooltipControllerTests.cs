using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class TooltipControllerTests
    {
        private readonly object m_target = new object();
        private int m_reads;
        private TooltipContent m_content;

        [SetUp]
        public void SetUp()
        {
            m_reads = 0;
            m_content = new TooltipContent("Title", "Summary", explanation: "More");
        }

        [Test]
        public void Observe_ShowsOnlyAfterTheDelay()
        {
            var controller = new TooltipController();

            controller.Observe(m_target, Read, 0f, 0.5f);
            Assert.That(controller.IsVisible, Is.False);
            Assert.That(m_reads, Is.Zero, "The provider is not read during the dwell");

            controller.Observe(m_target, Read, 0.5f, 0.5f);
            Assert.That(controller.IsVisible, Is.True);
            Assert.That(controller.Content, Is.SameAs(m_content));
        }

        [Test]
        public void Observe_RefreshesAtMostFourTimesASecond()
        {
            var controller = new TooltipController();
            for (int step = 0; step <= 100; step++)
            {
                controller.Observe(m_target, Read, step * 0.01f, 0f);
            }

            // 0.00 to 1.00 s inclusive, every 0.25 s.
            Assert.That(m_reads, Is.EqualTo(5));
        }

        [Test]
        public void Dismiss_HidesUntilTheTargetChanges()
        {
            var controller = new TooltipController();
            controller.Observe(m_target, Read, 0f, 0f);

            Assert.That(controller.Dismiss(), Is.True);
            controller.Observe(m_target, Read, 1f, 0f);
            Assert.That(controller.IsVisible, Is.False);

            var other = new object();
            controller.Observe(other, Read, 2f, 0f);
            Assert.That(controller.IsVisible, Is.True);
        }

        [Test]
        public void ToggleExpanded_NeedsAVisibleExplanation()
        {
            var controller = new TooltipController();
            Assert.That(controller.ToggleExpanded(), Is.False);

            controller.Observe(m_target, Read, 0f, 0f);
            Assert.That(controller.ToggleExpanded(), Is.True);
            Assert.That(controller.IsExpanded, Is.True);

            m_content = new TooltipContent("Title", "No explanation");
            controller.Observe(new object(), Read, 1f, 0f);
            Assert.That(controller.ToggleExpanded(), Is.False);
        }

        [Test]
        public void ObserveNull_ClearsTheTarget()
        {
            var controller = new TooltipController();
            controller.Observe(m_target, Read, 0f, 0f);

            controller.Observe(null, Read, 1f, 0f);

            Assert.That(controller.IsVisible, Is.False);
            Assert.That(controller.Target, Is.Null);
            Assert.That(controller.Content, Is.Null);
        }

        private TooltipContent Read()
        {
            m_reads++;
            return m_content;
        }
    }
}
