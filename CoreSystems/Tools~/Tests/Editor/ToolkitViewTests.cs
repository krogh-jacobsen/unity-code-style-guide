using System;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class ToolkitViewTests
    {
        [Test]
        public void Dispose_RunsEveryOwnedCleanupOnce()
        {
            var view = new ProbeView(new VisualElement());

            view.Dispose();
            view.Dispose();

            Assert.That(view.CleanupCount, Is.EqualTo(1));
        }

        [Test]
        public void Click_ThrowsWhenTheButtonIsMissing()
        {
            Assert.Throws<InvalidOperationException>(() => new ProbeView(new VisualElement(), "missingButton"));
        }

        [Test]
        public void Click_BindsAPresentButtonAndOwnsItsCleanup()
        {
            var root = new VisualElement();
            root.Add(new Button { name = "goButton" });
            var view = new ProbeView(root, "goButton");

            Assert.DoesNotThrow(view.Dispose);
            Assert.That(view.CleanupCount, Is.EqualTo(1));
        }

        private sealed class ProbeView : ToolkitView
        {
            public ProbeView(VisualElement root, string buttonName = null) : base(root)
            {
                Own(CountCleanup);
                if (buttonName != null)
                {
                    Click(buttonName, CountCleanup);
                }
            }

            public int CleanupCount { get; private set; }

            private void CountCleanup()
            {
                CleanupCount++;
            }
        }
    }
}
