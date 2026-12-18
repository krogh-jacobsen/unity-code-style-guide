using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Raises an event after state has already changed. Each listener runs separately: an exception is logged and the
    /// remaining listeners still run, so one faulty subscriber cannot leave the others out of date.
    /// </summary>
    public static class CommittedNotification
    {
        /// <summary>Invokes every listener of <paramref name="listeners"/>; null does nothing.</summary>
        public static void Invoke(Action listeners)
        {
            if (listeners == null)
            {
                return;
            }

            // A snapshot of the invocation list also lets listeners subscribe or unsubscribe during dispatch.
            foreach (Action listener in listeners.GetInvocationList())
            {
                try
                {
                    listener();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        /// <summary>Invokes every listener of <paramref name="listeners"/> with <paramref name="value"/>; null does nothing.</summary>
        public static void Invoke<T>(Action<T> listeners, T value)
        {
            if (listeners == null)
            {
                return;
            }

            foreach (Action<T> listener in listeners.GetInvocationList())
            {
                try
                {
                    listener(value);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        /// <summary>Invokes every listener of <paramref name="listeners"/> with both values; null does nothing.</summary>
        public static void Invoke<T1, T2>(Action<T1, T2> listeners, T1 first, T2 second)
        {
            if (listeners == null)
            {
                return;
            }

            foreach (Action<T1, T2> listener in listeners.GetInvocationList())
            {
                try
                {
                    listener(first, second);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
