using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class CommittedNotificationTests
    {
        private int m_calls;

        [Test]
        public void Invoke_RunsLaterListenersAfterOneThrows()
        {
            Action<int> listeners = Throw;
            listeners += Count;
            LogAssert.Expect(LogType.Exception, new Regex("listener failed"));

            CommittedNotification.Invoke(listeners, 7);

            Assert.That(m_calls, Is.EqualTo(1));
        }

        [Test]
        public void Invoke_IgnoresNull()
        {
            Assert.DoesNotThrow(() => CommittedNotification.Invoke(null));
            Assert.DoesNotThrow(() => CommittedNotification.Invoke<int>(null, 1));
        }

        private static void Throw(int value)
        {
            throw new InvalidOperationException("listener failed");
        }

        private void Count(int value)
        {
            m_calls++;
        }
    }
}
