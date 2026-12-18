using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class TooltipBindingTests
    {
        [Test]
        public void Bind_ReplacesAnEarlierBindingAndDisposeDetaches()
        {
            var element = new VisualElement();
            TooltipBinding first = TooltipBinding.Bind(element, ReadA);
            TooltipBinding second = TooltipBinding.Bind(element, ReadB);

            Assert.That(first.Read(), Is.Null, "The replaced binding is disposed");
            Assert.That(TooltipBinding.TryGet(element, out TooltipBinding current), Is.True);
            Assert.That(current, Is.SameAs(second));
            Assert.That(current.Read().Title, Is.EqualTo("B"));

            second.Dispose();
            Assert.That(TooltipBinding.TryGet(element, out _), Is.False);
        }

        [Test]
        public void ResolveUI_FindsTheNearestElementWithHelp()
        {
            var root = new VisualElement();
            var button = new Button { tooltip = "Does a thing" };
            var icon = new VisualElement();
            button.Add(icon);
            root.Add(button);

            Assert.That(TooltipSession.ResolveUI(icon, root), Is.SameAs(button));
            Assert.That(TooltipSession.ResolveUI(root, root), Is.Null);
        }

        [Test]
        public void ResolveUI_OnlyMatchesInsideAnOpenModal()
        {
            var root = new VisualElement();
            var outside = new Button { tooltip = "Outside" };
            var modal = new VisualElement();
            var inside = new Button { tooltip = "Inside" };
            modal.Add(inside);
            root.Add(outside);
            root.Add(modal);

            Assert.That(TooltipSession.ResolveUI(outside, root, modal), Is.Null);
            Assert.That(TooltipSession.ResolveUI(inside, root, modal), Is.SameAs(inside));
        }

        [Test]
        public void TooltipContent_CopiesFactsAndReplacesNulls()
        {
            var facts = new System.Collections.Generic.List<string> { "Speed: 4 m/s" };
            var content = new TooltipContent(null, null, facts);
            facts.Clear();

            Assert.That(content.Title, Is.Empty);
            Assert.That(content.Explanation, Is.Empty);
            Assert.That(content.Facts, Is.EqualTo(new[] { "Speed: 4 m/s" }));
        }

        [Test]
        public void ComponentAdapter_ResolvesTheSourceOnAParent()
        {
            var parent = new GameObject("TooltipParent");
            try
            {
                WorldTooltipSource source = parent.AddComponent<WorldTooltipSource>();
                source.SetContent(new TooltipContent("Crate", "Holds things"));
                var child = GameObject.CreatePrimitive(PrimitiveType.Cube);
                child.transform.SetParent(parent.transform);
                var adapter = new ComponentWorldTooltipAdapter();

                object target = adapter.Resolve(child.GetComponent<Collider>());

                // Edit Mode objects are inactive-in-hierarchy only when disabled, so the source counts as enabled.
                Assert.That(target, Is.SameAs(source));
                Assert.That(adapter.Read(target).Title, Is.EqualTo("Crate"));
                Assert.That(adapter.Resolve(null), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        private static TooltipContent ReadA() => new TooltipContent("A", string.Empty);

        private static TooltipContent ReadB() => new TooltipContent("B", string.Empty);
    }
}
