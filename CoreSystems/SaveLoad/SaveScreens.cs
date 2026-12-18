using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>Element builders shared by the save screens and the main menu's Continue button.</summary>
    public static class SaveScreens
    {
        /// <summary>Shows <paramref name="catalog"/>'s last error in the optional label <paramref name="labelName"/>,
        /// hiding it when there is none.</summary>
        public static void ShowError(VisualElement root, string labelName, ISaveGameCatalog catalog)
        {
            var error = root.Q<Label>(labelName);
            if (error == null)
            {
                return;
            }

            error.text = catalog.LastError;
            error.EnableInClassList("hidden", string.IsNullOrEmpty(error.text));
        }

        /// <summary>Paints <paramref name="snapshot"/> as the element's background, or marks it as a placeholder.</summary>
        public static void ApplySnapshot(VisualElement element, Texture2D snapshot)
        {
            if (element == null)
            {
                return;
            }

            element.style.backgroundImage = snapshot != null ? Background.FromTexture2D(snapshot) : new StyleBackground(StyleKeyword.None);
            element.EnableInClassList("snapshot--placeholder", snapshot == null);
        }

        /// <summary>Appends one "save-card__stat" label per stat to <paramref name="parent"/>.</summary>
        public static void AddStats(VisualElement parent, IReadOnlyList<SaveSlotStat> stats)
        {
            foreach (SaveSlotStat stat in stats)
            {
                var label = new Label(stat.Value) { pickingMode = PickingMode.Ignore, tooltip = stat.Label };
                label.AddToClassList("save-card__stat");
                parent.Add(label);
            }
        }

        /// <summary>Appends one label/value row to a fact table.</summary>
        public static void AddFact(VisualElement table, string label, string value)
        {
            var row = new VisualElement();
            row.AddToClassList("fact-row");
            var name = new Label(label);
            name.AddToClassList("fact-row__label");
            var text = new Label(value);
            text.AddToClassList("fact-row__value");
            row.Add(name);
            row.Add(text);
            table.Add(row);
        }
    }
}
