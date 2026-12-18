using System;
using NUnit.Framework;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class InMemorySaveGameCatalogTests
    {
        private int m_changedCount;

        [Test]
        public void SaveRenameDuplicateDelete_UpdateSlotsAndRaiseChanged()
        {
            var catalog = new InMemorySaveGameCatalog(null, Clock);
            catalog.Changed += HandleChanged;

            SaveSlotSummary saved = catalog.Save(new SaveSlotSummary(null, "A", "", DateTime.MinValue, TimeSpan.Zero));
            catalog.Rename(saved, "B");
            SaveSlotSummary copy = catalog.Duplicate(catalog.Slots[0]);
            catalog.Delete(catalog.Slots[0]);
            catalog.Changed -= HandleChanged;

            Assert.That(m_changedCount, Is.EqualTo(4));
            Assert.That(catalog.Slots, Has.Count.EqualTo(1));
            Assert.That(catalog.Slots[0].Id, Is.EqualTo(copy.Id));
            Assert.That(catalog.CanLoad, Is.False);
        }

        private void HandleChanged()
        {
            m_changedCount++;
        }

        private static DateTime Clock() => new DateTime(2026, 1, 1);
    }
}
