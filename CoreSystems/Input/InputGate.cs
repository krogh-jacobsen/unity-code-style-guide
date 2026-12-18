using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Decides whether pointer and keyboard input belongs to the UI or to the world behind it. Panels register their
    /// root element; modals register the element that is shown while they own the screen. Empty space in a registered
    /// root stays world space; a pickable direct child of a root (a menu, a bar, a dialog) blocks the world beneath it.
    /// </summary>
    /// <remarks>
    /// Full-screen layout containers must use <c>picking-mode="Ignore"</c>, or they block the whole world. Mark a
    /// hoverable overlay that should still let clicks reach the world with <see cref="WorldPointerPassthroughClass"/>.
    /// </remarks>
    public sealed class InputGate
    {
        /// <summary>Marks hoverable overlay elements whose pointer input continues to the world beneath them.</summary>
        public const string WorldPointerPassthroughClass = "world-pointer-passthrough";

        /// <summary>The class that hides an element; a registered modal without it counts as open.</summary>
        public const string HiddenClass = "hidden";

        private const string k_dropdownClass = "unity-base-dropdown__container-outer";

        private readonly List<VisualElement> m_roots = new List<VisualElement>();
        private readonly List<VisualElement> m_modals = new List<VisualElement>();

        /// <summary>Whether a camera controller owns a look or drag gesture; set by that controller.</summary>
        public bool IsCameraGestureActive { get; set; }

        /// <summary>Registered panel roots, in registration order.</summary>
        public IReadOnlyList<VisualElement> Roots => m_roots;

        /// <summary>The first registered modal that is attached to a panel and not hidden, or null.</summary>
        public VisualElement OpenModal
        {
            get
            {
                foreach (VisualElement modal in m_modals)
                {
                    // The class is read rather than the resolved style, so a modal counts as open in the frame it is shown.
                    if (modal.panel != null && !modal.ClassListContains(HiddenClass))
                    {
                        return modal;
                    }
                }

                return null;
            }
        }

        /// <summary>Whether a registered modal currently owns the screen.</summary>
        public bool IsDialogOpen => OpenModal != null;

        /// <summary>Whether a text field in a registered panel has keyboard focus, so key presses belong to it.</summary>
        public bool HasTextFocus
        {
            get
            {
                foreach (VisualElement root in m_roots)
                {
                    var element = root.panel?.focusController?.focusedElement as VisualElement;
                    while (element != null)
                    {
                        if (element is TextField || element.ClassListContains(TextField.ussClassName))
                        {
                            return true;
                        }

                        element = element.parent;
                    }
                }

                return false;
            }
        }

        /// <summary>World clicks, hover and selection: blocked by a camera gesture, an open modal or UI under the mouse.</summary>
        public bool BlocksWorldInput => IsCameraGestureActive || IsDialogOpen || BlocksMousePointer;

        /// <summary>Camera movement: blocked by an open modal or UI under the mouse.</summary>
        public bool BlocksCameraInput => IsDialogOpen || BlocksMousePointer;

        /// <summary>Gameplay keyboard shortcuts: blocked while a text field has focus or a modal is open.</summary>
        public bool BlocksKeyboardInput => HasTextFocus || IsDialogOpen;

        private bool BlocksMousePointer
        {
            get
            {
                if (HasTextFocus)
                {
                    return true;
                }

                Mouse mouse = Mouse.current;
                return mouse != null && BlocksScreenPosition(mouse.position.ReadValue());
            }
        }

        /// <summary>Adds a panel root; repeated registration is ignored.</summary>
        public void RegisterPanel(VisualElement root)
        {
            Add(m_roots, root);
        }

        /// <summary>Removes a panel root; returns false when it was not registered.</summary>
        public bool UnregisterPanel(VisualElement root) => m_roots.Remove(root);

        /// <summary>Adds an element that owns the screen while it lacks <see cref="HiddenClass"/>; repeats are ignored.</summary>
        public void RegisterModal(VisualElement modal)
        {
            Add(m_modals, modal);
        }

        /// <summary>Removes a modal; returns false when it was not registered.</summary>
        public bool UnregisterModal(VisualElement modal) => m_modals.Remove(modal);

        /// <summary>Whether UI covers a bottom-left screen position in pixels, as the Input System reports it.</summary>
        public bool BlocksScreenPosition(Vector2 screenPosition)
        {
            foreach (VisualElement root in m_roots)
            {
                IPanel panel = root.panel;
                if (panel == null)
                {
                    continue;
                }

                // An Editor panel's pointer cannot be converted, so the gate fails closed there.
                if (!TryScreenToPanel(panel, screenPosition, out Vector2 panelPosition) || BlocksPanelPosition(root, panelPosition))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether UI under <paramref name="root"/> covers a panel-space position, or holds pointer capture.</summary>
        public static bool BlocksPanelPosition(VisualElement root, Vector2 panelPosition)
        {
            IPanel panel = root?.panel;
            if (panel == null)
            {
                return false;
            }

            if (IsPointerCaptured(panel))
            {
                return true;
            }

            VisualElement element = panel.Pick(panelPosition);
            while (element != null)
            {
                if (element == root || element.ClassListContains(WorldPointerPassthroughClass))
                {
                    return false;
                }

                if (element.parent == root || element.ClassListContains(k_dropdownClass))
                {
                    return true;
                }

                element = element.parent;
            }

            return false;
        }

        /// <summary>Converts a bottom-left screen position in pixels to <paramref name="panel"/> coordinates. False, with a
        /// zero position, for a null or Editor panel, whose local input runtime conversion cannot accept.</summary>
        public static bool TryScreenToPanel(IPanel panel, Vector2 screenPosition, out Vector2 panelPosition)
        {
            panelPosition = Vector2.zero;
            if (panel == null || panel.contextType != ContextType.Player)
            {
                return false;
            }

            panelPosition = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            return true;
        }

        /// <summary>Whether an element holds mouse pointer capture on <paramref name="panel"/>; false for null.</summary>
        public static bool IsPointerCaptured(IPanel panel) => panel?.GetCapturingElement(PointerId.mousePointerId) != null;

        private static void Add(List<VisualElement> list, VisualElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (!list.Contains(element))
            {
                list.Add(element);
            }
        }
    }
}
