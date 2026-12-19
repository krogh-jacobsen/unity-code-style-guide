using System;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class InputGateTests
    {
        [Test]
        public void OpenModal_IsNullForADetachedOrHiddenModal()
        {
            var gate = new InputGate();
            var modal = new VisualElement();
            gate.RegisterModal(modal);

            // A modal outside any panel is not on screen, whatever its classes.
            Assert.That(gate.OpenModal, Is.Null);
            modal.AddToClassList(InputGate.HiddenClass);
            Assert.That(gate.IsDialogOpen, Is.False);
        }

        [Test]
        public void CameraGesture_BlocksWorldInput()
        {
            var gate = new InputGate { IsCameraGestureActive = true };

            Assert.That(gate.BlocksWorldInput, Is.True);
        }

        [Test]
        public void Register_IgnoresRepeatsAndRejectsNull()
        {
            var gate = new InputGate();
            var root = new VisualElement();

            gate.RegisterPanel(root);
            gate.RegisterPanel(root);

            Assert.That(gate.Roots, Has.Count.EqualTo(1));
            Assert.Throws<ArgumentNullException>(() => gate.RegisterPanel(null));
            Assert.Throws<ArgumentNullException>(() => gate.RegisterModal(null));
        }

        [Test]
        public void Unregister_ReportsWhetherItWasRegistered()
        {
            var gate = new InputGate();
            var root = new VisualElement();
            gate.RegisterPanel(root);

            Assert.That(gate.UnregisterPanel(root), Is.True);
            Assert.That(gate.UnregisterPanel(root), Is.False);
            Assert.That(gate.UnregisterModal(new VisualElement()), Is.False);
        }

        [Test]
        public void PanelQueries_AreFalseWithoutAPanel()
        {
            var root = new VisualElement();

            Assert.That(InputGate.BlocksPanelPosition(root, UnityEngine.Vector2.zero), Is.False);
            Assert.That(InputGate.IsPointerCaptured(null), Is.False);
            Assert.That(InputGate.TryScreenToPanel(null, UnityEngine.Vector2.zero, out _), Is.False);
            Assert.That(new InputGate().BlocksScreenPosition(UnityEngine.Vector2.zero), Is.False);
        }
    }
}
