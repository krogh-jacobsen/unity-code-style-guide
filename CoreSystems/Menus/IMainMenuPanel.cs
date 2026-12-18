using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// A game-specific main-menu panel, such as level select or credits. Implement it on a component on the
    /// <see cref="MainMenuController"/>'s GameObject; the controller finds it, wires its button and shows it in the
    /// shared panel host.
    /// </summary>
    public interface IMainMenuPanel
    {
        /// <summary>Stable identifier passed to <see cref="MainMenuController.ShowPanel(string)"/>.</summary>
        string Id { get; }

        /// <summary>Name of the menu button that opens the panel, or null for none.</summary>
        string ButtonName { get; }

        /// <summary>Panel host title while shown.</summary>
        string Title { get; }

        /// <summary>Builds the panel's view inside the cleared panel content; the controller disposes it.</summary>
        ToolkitView Open(VisualElement content);

        /// <summary>Closes an inline prompt before the menu handles Cancel. Returns false when the menu may go back.</summary>
        bool HandleEscape();

        /// <summary>Another panel was shown; cancel work that belongs to this panel being visible.</summary>
        void OnHidden();
    }
}
