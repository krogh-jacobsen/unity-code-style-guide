using System;
using System.IO;
using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class FileSaveGameCatalogTests
    {
        private static readonly DateTime s_now = new DateTime(2026, 10, 10, 13, 5, 0);

        private string m_directory;
        private string m_payload;

        [SetUp]
        public void SetUp()
        {
            m_directory = Path.Combine(Path.GetTempPath(), "CoreSystemsTests_" + Guid.NewGuid().ToString("N"));
            m_payload = "{\"Sections\":[]}";
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_directory))
            {
                Directory.Delete(m_directory, true);
            }
        }

        [Test]
        public void Save_WritesAHeaderAndPayloadThatANewCatalogLists()
        {
            FileSaveGameCatalog catalog = Create(1);

            SaveSlotSummary saved = catalog.Save(Draft("First"));
            FileSaveGameCatalog reopened = Create(1);

            Assert.That(saved, Is.Not.Null);
            Assert.That(reopened.Slots, Has.Count.EqualTo(1));
            Assert.That(reopened.Slots[0].DisplayName, Is.EqualTo("First"));
            Assert.That(reopened.Slots[0].Condition, Is.EqualTo(SaveSlotCondition.Ready));
            Assert.That(reopened.TryReadPayload(reopened.Slots[0], out string payload), Is.True);
            Assert.That(payload, Is.EqualTo(m_payload));
        }

        [Test]
        public void Save_OverwriteKeepsTheIdAndReplacesThePayload()
        {
            FileSaveGameCatalog catalog = Create(1);
            SaveSlotSummary first = catalog.Save(Draft("Slot"));
            m_payload = "{\"Sections\":[{\"Key\":\"k\",\"Version\":1,\"State\":\"2\"}]}";

            SaveSlotSummary second = catalog.Save(Draft("Slot"), first);

            Assert.That(second.Id, Is.EqualTo(first.Id));
            Assert.That(catalog.Slots, Has.Count.EqualTo(1));
            Assert.That(catalog.TryReadPayload(second, out string payload), Is.True);
            Assert.That(payload, Is.EqualTo(m_payload));
            Assert.That(Directory.GetFiles(m_directory, "*" + FileSaveGameCatalog.PayloadSuffix), Has.Length.EqualTo(1));
        }

        [Test]
        public void RenameAndDuplicate_PersistAcrossReopen()
        {
            FileSaveGameCatalog catalog = Create(1);
            SaveSlotSummary slot = catalog.Save(Draft("Old name"));

            Assert.That(catalog.Rename(slot, "  New name "), Is.True);
            Assert.That(catalog.Duplicate(catalog.Slots[0]), Is.Not.Null);
            FileSaveGameCatalog reopened = Create(1);

            Assert.That(reopened.Slots, Has.Count.EqualTo(2));
            Assert.That(reopened.Slots, Has.Some.Matches<SaveSlotSummary>(IsNamed("New name")));
            Assert.That(reopened.Slots, Has.Some.Matches<SaveSlotSummary>(IsNamed("New name (copy)")));
        }

        [Test]
        public void Delete_RemovesHeaderAndPayload()
        {
            FileSaveGameCatalog catalog = Create(1);
            SaveSlotSummary slot = catalog.Save(Draft("Doomed"));

            Assert.That(catalog.Delete(slot), Is.True);
            Assert.That(catalog.Slots, Is.Empty);
            Assert.That(Directory.GetFiles(m_directory), Is.Empty);
        }

        [Test]
        public void Refresh_MarksOtherFormatVersionsAndDoesNotLoadThem()
        {
            Create(1).Save(Draft("Old format"));
            SaveSlotSummary loaded = null;
            var catalog = new FileSaveGameCatalog(m_directory, 2, Capture, slot => loaded = slot, Clock);

            catalog.Load(catalog.Slots[0]);

            Assert.That(catalog.Slots[0].Condition, Is.EqualTo(SaveSlotCondition.OtherVersion));
            Assert.That(loaded, Is.Null);
        }

        [Test]
        public void Refresh_ListsAnUnreadableHeaderAsDamaged()
        {
            Directory.CreateDirectory(m_directory);
            File.WriteAllText(Path.Combine(m_directory, "broken" + FileSaveGameCatalog.HeaderSuffix), "{ nope");

            FileSaveGameCatalog catalog = Create(1);

            Assert.That(catalog.Slots, Has.Count.EqualTo(1));
            Assert.That(catalog.Slots[0].Condition, Is.EqualTo(SaveSlotCondition.Damaged));
            Assert.That(catalog.Delete(catalog.Slots[0]), Is.True);
        }

        [Test]
        public void Save_StorageFailureReportsAnErrorAndKeepsThePreviousSave()
        {
            FileSaveGameCatalog writer = Create(1);
            SaveSlotSummary first = writer.Save(Draft("Keep me"));
            var failing = new FileSaveGameCatalog(m_directory, 1, Capture, null, Clock, ThrowingWrite);

            SaveSlotSummary result = failing.Save(Draft("Keep me"), failing.Slots[0]);
            FileSaveGameCatalog reopened = Create(1);

            Assert.That(result, Is.Null);
            Assert.That(failing.LastError, Does.StartWith("Could not save the game"));
            Assert.That(reopened.Slots, Has.Count.EqualTo(1));
            Assert.That(reopened.Slots[0].Id, Is.EqualTo(first.Id));
        }

        [Test]
        public void Constructor_RejectsNonPositiveFormatVersion()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FileSaveGameCatalog(m_directory, 0));
        }

        private FileSaveGameCatalog Create(int formatVersion)
        {
            return new FileSaveGameCatalog(m_directory, formatVersion, Capture, null, Clock);
        }

        private string Capture() => m_payload;

        private static DateTime Clock() => s_now;

        private static void ThrowingWrite(string path, string contents)
        {
            throw new IOException("disk full");
        }

        private static SaveSlotSummary Draft(string name)
        {
            return new SaveSlotSummary(null, name, "Test", s_now, TimeSpan.FromMinutes(12));
        }

        private static Predicate<SaveSlotSummary> IsNamed(string name)
        {
            return slot => slot.DisplayName == name;
        }
    }
}
