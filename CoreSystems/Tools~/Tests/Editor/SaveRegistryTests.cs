using System;
using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class SaveRegistryTests
    {
        [Test]
        public void CaptureThenRestore_RoundTripsEachSection()
        {
            var registry = new SaveRegistry();
            var gold = new FakeSaveable("gold", 2) { State = "150" };
            var level = new FakeSaveable("level", 1) { State = "4" };
            registry.Register(gold);
            registry.Register(level);
            string payload = registry.Capture();
            gold.State = "0";
            level.State = "0";

            bool isRestored = registry.TryRestore(payload, out SaveRestoreReport report);

            Assert.That(isRestored, Is.True);
            Assert.That(gold.State, Is.EqualTo("150"));
            Assert.That(gold.RestoredVersion, Is.EqualTo(2));
            Assert.That(level.State, Is.EqualTo("4"));
            Assert.That(report.Restored, Is.EquivalentTo(new[] { "gold", "level" }));
            Assert.That(report.Unknown, Is.Empty);
            Assert.That(report.Missing, Is.Empty);
        }

        [Test]
        public void TryRestore_ReportsUnknownAndMissingSections()
        {
            var writer = new SaveRegistry();
            writer.Register(new FakeSaveable("removedFeature", 1) { State = "x" });
            string payload = writer.Capture();
            var reader = new SaveRegistry();
            var added = new FakeSaveable("newFeature", 1) { State = "kept" };
            reader.Register(added);

            reader.TryRestore(payload, out SaveRestoreReport report);

            Assert.That(report.Unknown, Is.EqualTo(new[] { "removedFeature" }));
            Assert.That(report.Missing, Is.EqualTo(new[] { "newFeature" }));
            Assert.That(added.State, Is.EqualTo("kept"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        public void TryRestore_RejectsUnreadablePayload(string payload)
        {
            var registry = new SaveRegistry();

            Assert.That(registry.TryRestore(payload, out SaveRestoreReport report), Is.False);
            Assert.That(report, Is.Null);
        }

        [Test]
        public void Register_RejectsDuplicateAndEmptyKeys()
        {
            var registry = new SaveRegistry();
            registry.Register(new FakeSaveable("a", 1));

            Assert.Throws<InvalidOperationException>(() => registry.Register(new FakeSaveable("a", 1)));
            Assert.Throws<ArgumentException>(() => registry.Register(new FakeSaveable("", 1)));
        }

        [Test]
        public void Unregister_RemovesTheKey()
        {
            var registry = new SaveRegistry();
            var saveable = new FakeSaveable("a", 1);
            registry.Register(saveable);

            Assert.That(registry.Unregister(saveable), Is.True);
            Assert.That(registry.Contains("a"), Is.False);
            Assert.That(registry.Count, Is.Zero);
        }

        private sealed class FakeSaveable : ISaveable
        {
            public FakeSaveable(string key, int version)
            {
                SaveKey = key;
                SaveVersion = version;
            }

            public string SaveKey { get; }
            public int SaveVersion { get; }
            public string State { get; set; }
            public int RestoredVersion { get; private set; }

            public string CaptureState() => State;

            public void RestoreState(string state, int version)
            {
                State = state;
                RestoredVersion = version;
            }
        }
    }
}
