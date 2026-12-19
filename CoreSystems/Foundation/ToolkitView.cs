using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Base for one UI Toolkit screen. Every callback and scheduled item the screen binds through these helpers is
    /// owned by the view, and <see cref="Dispose"/> detaches all of them, so a rebuilt or reloaded screen never leaks
    /// handlers. Clicks, value changes and scheduled ticks are wrapped in profiler markers named after the view.
    /// </summary>
    public abstract class ToolkitView : IDisposable
    {
        private static readonly Dictionary<string, ProfilerMarker> s_markers = new Dictionary<string, ProfilerMarker>();

        private readonly List<Action> m_cleanup = new List<Action>();

        /// <summary>Creates a view over <paramref name="root"/>; derived constructors bind through the helpers.</summary>
        protected ToolkitView(VisualElement root)
        {
            Root = root ?? throw new ArgumentNullException(nameof(root));
        }

        /// <summary>Recurring items created through <see cref="Schedule"/> whose owning view is not disposed yet.
        /// Diagnostic only: a value that grows across screen switches indicates leaked scheduled work.</summary>
        public static int LiveScheduledItems { get; private set; }

        /// <summary>Whether the host currently presents this view; standalone views start presented.</summary>
        public bool IsPresented { get; private set; } = true;

        /// <summary>The screen's root element; named-element helpers query beneath it.</summary>
        protected VisualElement Root { get; }

        /// <summary>Marks a retained view hidden or presented. Returning refreshes live data.</summary>
        public virtual void SetPresented(bool isPresented)
        {
            if (IsPresented == isPresented)
            {
                return;
            }

            IsPresented = isPresented;
            if (isPresented)
            {
                RefreshOnShow();
            }
        }

        /// <summary>Refreshes live data after a retained view returns. Does not recreate controls or callbacks.</summary>
        public virtual void RefreshOnShow()
        {
        }

        /// <summary>Runs every owned cleanup once, in registration order, then logs each failure without stopping.
        /// Repeated or re-entrant calls do nothing.</summary>
        public virtual void Dispose()
        {
            if (m_cleanup.Count == 0)
            {
                return;
            }

            Action[] cleanups = m_cleanup.ToArray();
            m_cleanup.Clear();
            List<Exception> failures = null;
            foreach (Action cleanup in cleanups)
            {
                try
                {
                    cleanup();
                }
                catch (Exception exception)
                {
                    failures ??= new List<Exception>();
                    failures.Add(exception);
                }
            }

            if (failures == null)
            {
                return;
            }

            foreach (Exception failure in failures)
            {
                Debug.LogException(failure);
            }
        }

        /// <summary>Registers <paramref name="cleanup"/> to run once on <see cref="Dispose"/>, even after the visual tree
        /// was released. Use <see cref="OwnVisualCleanup"/> for work that touches elements.</summary>
        protected void Own(Action cleanup)
        {
            m_cleanup.Add(cleanup);
        }

        /// <summary>Owns cleanup that touches elements; it is skipped when the tree was already released.</summary>
        protected void OwnVisualCleanup(Action cleanup)
        {
            Own(() =>
            {
                if (!Root.resourcesReleased)
                {
                    cleanup();
                }
            });
        }

        /// <summary>Schedules recurring work on <paramref name="element"/> under the profiler marker
        /// <paramref name="markerName"/>. An interval of 0 runs every panel update. Disposal pauses the item.</summary>
        protected IVisualElementScheduledItem Schedule(VisualElement element, string markerName, Action tick, long intervalMs)
        {
            ProfilerMarker marker = Marker(markerName);
            IVisualElementScheduledItem item = element.schedule.Execute(() =>
            {
                using (marker.Auto())
                {
                    tick();
                }
            }).Every(intervalMs);

            LiveScheduledItems++;
            bool isReleased = false;
            Own(() =>
            {
                item.Pause();
                if (!isReleased)
                {
                    isReleased = true;
                    LiveScheduledItems--;
                }
            });
            return item;
        }

        /// <summary>Binds a named button's click, profiled as <c>UI.Click.View.name</c>. Throws when the button is missing,
        /// so a renamed UXML element fails loudly instead of leaving a dead button.</summary>
        protected void Click(string buttonName, Action action)
        {
            var button = Root.Q<Button>(buttonName);
            if (button == null)
            {
                throw new InvalidOperationException("Missing UI button: " + buttonName);
            }

            BindClick(button, action);
        }

        /// <summary>Binds a button's click when it exists; returns false for an optional button that is absent.</summary>
        protected bool ClickIfPresent(string buttonName, Action action)
        {
            var button = Root.Q<Button>(buttonName);
            if (button == null)
            {
                return false;
            }

            BindClick(button, action);
            return true;
        }

        /// <summary>Creates and binds a button under <paramref name="parent"/>.</summary>
        protected Button AddButton(VisualElement parent, string buttonName, string text, Action action)
        {
            var button = new Button { name = buttonName, text = text };
            parent.Add(button);
            BindClick(button, action);
            return button;
        }

        /// <summary>Binds a value-change callback, profiled as <c>UI.Change.View.field</c>.</summary>
        protected void Change<T>(BaseField<T> field, Action<T> action)
        {
            string fieldName = string.IsNullOrEmpty(field.name) ? typeof(T).Name : field.name;
            ProfilerMarker marker = Marker("UI.Change." + GetType().Name + "." + fieldName);
            EventCallback<ChangeEvent<T>> callback = changeEvent =>
            {
                using (marker.Auto())
                {
                    action(changeEvent.newValue);
                }
            };
            field.RegisterValueChangedCallback(callback);
            Own(() => field.UnregisterValueChangedCallback(callback));
        }

        private void BindClick(Button button, Action action)
        {
            ProfilerMarker marker = Marker("UI.Click." + GetType().Name + "." + button.name);
            Action profiled = () =>
            {
                using (marker.Auto())
                {
                    action();
                }
            };
            button.clicked += profiled;
            Own(() => button.clicked -= profiled);
        }

        private static ProfilerMarker Marker(string markerName)
        {
            if (!s_markers.TryGetValue(markerName, out ProfilerMarker marker))
            {
                marker = new ProfilerMarker(markerName);
                s_markers.Add(markerName, marker);
            }

            return marker;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_markers.Clear();
            LiveScheduledItems = 0;
        }
    }
}
