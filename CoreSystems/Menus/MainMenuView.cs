using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// The main menu column. Expects the named buttons newGameButton, loadGameButton, settingsButton, quitButton and
    /// backButton; optional continueButton (with continueName and continueDetail labels) for the newest save, optional
    /// menuSaveError label, and optional slideA/slideB layers for the background slideshow.
    /// </summary>
    public sealed class MainMenuView : ToolkitView
    {
        private const string k_slideShown = "main-menu__slide--shown";

        private readonly MainMenuController m_menu;
        private readonly ISaveGameCatalog m_saves;
        private readonly VisualElement[] m_slideLayers;
        private readonly Texture2D[] m_slides;
        private int m_nextSlide;
        private int m_frontLayer;

        /// <summary>Wires the menu column and the shared Back button.</summary>
        public MainMenuView(VisualElement root, MainMenuController menu) : base(root)
        {
            m_menu = menu;
            m_saves = menu.SaveGames;
            bool hasNewGamePanel = false;
            foreach (IMainMenuPanel panel in menu.Panels)
            {
                if (string.IsNullOrEmpty(panel.ButtonName))
                {
                    continue;
                }

                hasNewGamePanel |= panel.ButtonName == "newGameButton";
                string id = panel.Id;
                Click(panel.ButtonName, () => menu.ShowPanel(id));
            }

            if (!hasNewGamePanel)
            {
                Click("newGameButton", menu.StartNewGame);
                Root.Q<Button>("newGameButton").SetEnabled(menu.HasServices);
            }

            Click("loadGameButton", () => menu.ShowPanel(MainMenuPanel.LoadGame));
            Click("settingsButton", () => menu.ShowPanel(MainMenuPanel.Settings));
            Click("quitButton", menu.Quit);
            Click("backButton", () => menu.ShowPanel(MainMenuPanel.Main));
            if (ClickIfPresent("continueButton", Continue))
            {
                m_saves.Changed += ShowNewestSave;
                Own(() => m_saves.Changed -= ShowNewestSave);
                ShowNewestSave();
            }

            m_saves.Changed += ShowSaveError;
            Own(() => m_saves.Changed -= ShowSaveError);
            ShowSaveError();

            m_slideLayers = new[] { Root.Q("slideA"), Root.Q("slideB") };
            var slides = new List<Texture2D>();
            foreach (Texture2D slide in menu.BackgroundSlides)
            {
                if (slide != null)
                {
                    slides.Add(slide);
                }
            }

            m_slides = slides.ToArray();
            StartSlideshow(menu.SlideSeconds);
        }

        /// <summary>The most recent loadable save, autosaves included; null when none is Ready.</summary>
        public static SaveSlotSummary Newest(ISaveGameCatalog saves)
        {
            SaveSlotSummary newest = null;
            foreach (SaveSlotSummary slot in saves.Slots)
            {
                if (slot.Condition == SaveSlotCondition.Ready && (newest == null || slot.SavedAt > newest.SavedAt))
                {
                    newest = slot;
                }
            }

            return newest;
        }

        private void Continue()
        {
            SaveSlotSummary newest = Newest(m_saves);
            if (newest != null && !m_menu.IsLoading)
            {
                m_saves.Load(newest);
            }
        }

        private void ShowSaveError()
        {
            SaveScreens.ShowError(Root, "menuSaveError", m_saves);
        }

        // Continue appears only when a save exists; it stays visible but disabled while loading is unavailable.
        private void ShowNewestSave()
        {
            var button = Root.Q<Button>("continueButton");
            SaveSlotSummary newest = Newest(m_saves);
            button.EnableInClassList("hidden", newest == null);
            if (newest == null)
            {
                return;
            }

            button.SetEnabled(m_saves.CanLoad);
            button.tooltip = m_saves.CanLoad ? null : m_saves.LoadUnavailableReason;
            var saveName = Root.Q<Label>("continueName");
            if (saveName != null)
            {
                saveName.text = newest.DisplayName;
            }

            var detail = Root.Q<Label>("continueDetail");
            if (detail != null)
            {
                detail.text = "Saved " + SaveSlotText.Ago(newest.SavedAt, System.DateTime.Now).ToLowerInvariant();
            }
        }

        // Alternates two stacked layers so USS can cross-fade; with fewer than two slides it shows one and stops.
        private void StartSlideshow(float seconds)
        {
            if (m_slides.Length == 0 || m_slideLayers[0] == null || m_slideLayers[1] == null)
            {
                return;
            }

            m_frontLayer = 1;
            ShowNextSlide();
            if (m_slides.Length < 2)
            {
                return;
            }

            long interval = (long)(Mathf.Max(2f, seconds) * 1000f);
            Schedule(Root, "UI.Tick.MainMenuView.ShowNextSlide", ShowNextSlide, interval).StartingIn(interval);
        }

        private void ShowNextSlide()
        {
            VisualElement outgoing = m_slideLayers[m_frontLayer];
            m_frontLayer = 1 - m_frontLayer;
            VisualElement incoming = m_slideLayers[m_frontLayer];
            incoming.style.backgroundImage = Background.FromTexture2D(m_slides[m_nextSlide]);
            m_nextSlide = (m_nextSlide + 1) % m_slides.Length;
            incoming.BringToFront();
            incoming.AddToClassList(k_slideShown);
            outgoing.RemoveFromClassList(k_slideShown);
        }
    }
}
