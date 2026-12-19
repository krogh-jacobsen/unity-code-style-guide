using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Hover and keyboard-focus help for one panel, and optionally for the world behind it. UI help comes from a
    /// <see cref="TooltipBinding"/> or an element's <c>tooltip</c> attribute; world help comes from an
    /// <see cref="IWorldTooltipAdapter"/>. While a modal is open only its own elements get help. Call <see cref="Tick"/>
    /// once per frame after the camera moves.
    /// </summary>
    public sealed class TooltipSession : IDisposable
    {
        private const float k_defaultDelay = 0.5f;

        private readonly VisualElement m_root;
        private readonly ITooltipPreferences m_preferences;
        private readonly InputGate m_gate;
        private readonly WorldPointerQuery m_pointer;
        private readonly IWorldTooltipAdapter m_world;
        private readonly Func<Camera> m_camera;
        private readonly TooltipView m_view;
        private readonly Func<TooltipContent> m_readUI;
        private readonly Func<TooltipContent> m_readWorld;
        private VisualElement m_uiTarget;
        private object m_worldTarget;
        private Camera m_lastCamera;
        private Vector2 m_lastPointer;
        private bool m_isPointerKnown;
        private bool m_isKeyboardMode;
        private bool m_isDisposed;
        private int m_escapeFrame = -1;
        private int m_helpKeyFrame = -1;

        /// <summary>
        /// Creates the session and its card under <paramref name="root"/>. Every other argument is optional:
        /// without <paramref name="preferences"/> help is on with a half-second delay; without <paramref name="gate"/>
        /// there are no modals and no world help; world help also needs <paramref name="world"/> and
        /// <paramref name="camera"/>.
        /// </summary>
        public TooltipSession(VisualElement root, ITooltipPreferences preferences = null, InputGate gate = null,
            IWorldTooltipAdapter world = null, Func<Camera> camera = null)
        {
            m_root = root ?? throw new ArgumentNullException(nameof(root));
            m_preferences = preferences;
            m_gate = gate;
            m_pointer = gate != null ? new WorldPointerQuery(gate) : null;
            m_world = world;
            m_camera = camera;
            m_view = new TooltipView(root);
            m_readUI = ReadUI;
            m_readWorld = ReadWorld;
            root.RegisterCallback<FocusInEvent>(HandleFocusIn, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(HandlePointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(HandleKeyDown, TrickleDown.TrickleDown);
            if (preferences != null)
            {
                preferences.SettingsChanged += HandlePreferencesChanged;
            }
        }

        /// <summary>Dwell and dismissal state, exposed for tests and custom hosts.</summary>
        public TooltipController Controller { get; } = new TooltipController();

        /// <summary>The tooltip card.</summary>
        public TooltipView View => m_view;

        /// <summary>The world object whose help is visible, or null.</summary>
        public object VisibleWorldTarget => Controller.IsVisible ? m_worldTarget : null;

        /// <summary>
        /// The element that gets help for <paramref name="element"/>: itself or its nearest ancestor with a binding or a
        /// <c>tooltip</c> attribute, stopping at <paramref name="root"/>. With a <paramref name="modal"/>, only elements
        /// inside it qualify.
        /// </summary>
        public static VisualElement ResolveUI(VisualElement element, VisualElement root, VisualElement modal = null)
        {
            if (modal != null && element != modal && (element == null || !modal.Contains(element)))
            {
                return null;
            }

            while (element != null && element != root)
            {
                if (TooltipBinding.TryGet(element, out _) || !string.IsNullOrWhiteSpace(element.tooltip))
                {
                    return element;
                }

                if (element == modal)
                {
                    break;
                }

                element = element.parent;
            }

            return null;
        }

        /// <summary>Handles Escape (dismiss) and F1 (more information) once per frame. True when help used the key,
        /// so a host checks this before its own Escape handling.</summary>
        public bool HandleKey(KeyCode key, int frame)
        {
            if (key == KeyCode.Escape)
            {
                if (m_escapeFrame == frame)
                {
                    return true;
                }

                if (!Controller.Dismiss())
                {
                    return false;
                }

                m_escapeFrame = frame;
                m_view.Hide();
                return true;
            }

            if (key == KeyCode.F1)
            {
                if (m_helpKeyFrame == frame)
                {
                    return true;
                }

                if (!Controller.ToggleExpanded())
                {
                    return false;
                }

                m_helpKeyFrame = frame;
                return true;
            }

            return false;
        }

        /// <summary>Finds the current target, advances the dwell and shows or hides the card.</summary>
        public void Tick()
        {
            if (m_isDisposed)
            {
                return;
            }

            IPanel panel = m_root.panel;
            Mouse mouse = Mouse.current;
            Camera camera = m_camera?.Invoke();
            if (camera != m_lastCamera)
            {
                Clear();
                m_lastCamera = camera;
            }

            bool isDisabled = m_preferences != null && !m_preferences.TooltipsEnabled;
            if (panel == null || !Application.isFocused || InputGate.IsPointerCaptured(panel) || isDisabled)
            {
                Clear();
                return;
            }

            VisualElement modal = m_gate?.OpenModal;
            Vector2 position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            if (mouse != null && (!m_isPointerKnown || position != m_lastPointer))
            {
                m_isKeyboardMode = false;
            }

            m_lastPointer = position;
            m_isPointerKnown = mouse != null;
            VisualElement picked = null;
            // An Editor panel's pointer cannot be converted, so help there follows keyboard focus only.
            if (mouse != null && InputGate.TryScreenToPanel(panel, position, out Vector2 panelPosition))
            {
                picked = panel.Pick(panelPosition);
            }

            var focused = panel.focusController?.focusedElement as VisualElement;
            m_uiTarget = ResolveUI(m_isKeyboardMode ? focused : picked, m_root, modal);
            m_worldTarget = null;
            Rect anchor = default;
            object identity = m_uiTarget;
            Func<TooltipContent> provider = m_readUI;
            if (m_uiTarget != null)
            {
                // A rebound, recycled row is a new identity, so its dwell restarts and old content clears.
                if (TooltipBinding.TryGet(m_uiTarget, out TooltipBinding binding))
                {
                    identity = binding;
                }

                anchor = m_uiTarget.worldBound;
            }
            else if (!m_isKeyboardMode && modal == null && m_world != null && camera != null)
            {
                m_worldTarget = ResolveWorld(panel, camera, out anchor);
                identity = m_worldTarget;
                provider = m_readWorld;
            }

            float delay = m_preferences != null ? m_preferences.DelaySeconds : k_defaultDelay;
            Controller.Observe(identity, provider, Time.unscaledTime, delay);
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            {
                HandleKey(KeyCode.F1, Time.frameCount);
            }

            // Polled as well as handled as a UI event: hovering the world leaves no panel element focused, so no
            // KeyDownEvent arrives to dismiss a world tooltip. The per-frame guard in HandleKey prevents a double toggle.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleKey(KeyCode.Escape, Time.frameCount);
            }

            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                Dismiss();
            }

            if (Controller.IsVisible)
            {
                m_view.Render(Controller.Content, Controller.IsExpanded, anchor);
            }
            else
            {
                m_view.Hide();
            }
        }

        /// <summary>Hides help until the target changes.</summary>
        public void Dismiss()
        {
            Controller.Dismiss();
            m_view.Hide();
        }

        /// <summary>Forgets the current target, for navigation or loss of input context.</summary>
        public void Clear()
        {
            Controller.Clear();
            m_uiTarget = null;
            m_worldTarget = null;
            m_view.Hide();
        }

        /// <summary>Detaches every callback and removes the card; repeated calls do nothing.</summary>
        public void Dispose()
        {
            if (m_isDisposed)
            {
                return;
            }

            m_isDisposed = true;
            Clear();
            m_root.UnregisterCallback<FocusInEvent>(HandleFocusIn, TrickleDown.TrickleDown);
            m_root.UnregisterCallback<PointerDownEvent>(HandlePointerDown, TrickleDown.TrickleDown);
            m_root.UnregisterCallback<KeyDownEvent>(HandleKeyDown, TrickleDown.TrickleDown);
            if (m_preferences != null)
            {
                m_preferences.SettingsChanged -= HandlePreferencesChanged;
            }

            m_view.Dispose();
        }

        private object ResolveWorld(IPanel panel, Camera camera, out Rect anchor)
        {
            anchor = default;
            object target = m_world.Resolve(m_pointer.Hit(camera));
            if (target == null)
            {
                return null;
            }

            Vector3 worldAnchor = m_world.Anchor(target);
            Vector3 viewport = camera.WorldToViewportPoint(worldAnchor);
            if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
            {
                return null;
            }

            anchor = new Rect(RuntimePanelUtils.CameraTransformWorldToPanel(panel, worldAnchor, camera), Vector2.zero);
            return target;
        }

        private TooltipContent ReadUI()
        {
            if (m_uiTarget == null || m_uiTarget.panel != m_root.panel)
            {
                return null;
            }

            if (TooltipBinding.TryGet(m_uiTarget, out TooltipBinding binding))
            {
                return binding.Read();
            }

            if (string.IsNullOrWhiteSpace(m_uiTarget.tooltip))
            {
                return null;
            }

            string title = m_uiTarget is TextElement text ? text.text : "Help";
            return new TooltipContent(title, m_uiTarget.tooltip);
        }

        private TooltipContent ReadWorld() => m_world?.Read(m_worldTarget);

        private void HandleFocusIn(FocusInEvent evt)
        {
            m_isKeyboardMode = true;
        }

        private void HandlePointerDown(PointerDownEvent evt)
        {
            m_isKeyboardMode = false;
            Dismiss();
        }

        private void HandleKeyDown(KeyDownEvent evt)
        {
            KeyCode key = evt.keyCode;
            bool isNavigation = key == KeyCode.Tab || key == KeyCode.UpArrow || key == KeyCode.DownArrow
                || key == KeyCode.LeftArrow || key == KeyCode.RightArrow;
            if (isNavigation)
            {
                m_isKeyboardMode = true;
            }

            if (key == KeyCode.Return || key == KeyCode.Space)
            {
                Dismiss();
            }

            if (HandleKey(key, Time.frameCount))
            {
                evt.StopImmediatePropagation();
            }
        }

        private void HandlePreferencesChanged()
        {
            if (m_preferences != null && !m_preferences.TooltipsEnabled)
            {
                Clear();
            }
        }
    }
}
