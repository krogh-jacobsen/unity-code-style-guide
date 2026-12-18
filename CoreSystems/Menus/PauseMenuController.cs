using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>Panels the pause menu shows.</summary>
    public enum PauseMenuPanel
    {
        Main,
        SaveGame,
        LoadGame,
        Settings
    }

    /// <summary>
    /// In-game pause menu. Cancel opens it and stops game time (<see cref="Time.timeScale"/> 0); Cancel again backs out of
    /// a prompt, then a panel, then resumes. Offers Resume, Save, Load, Settings, Main menu and Quit, reusing the same
    /// views as the main menu. The UXML must contain: pauseRoot, pauseColumn, panelHost, panelContent, panelTitle (Label)
    /// and the buttons resumeButton, saveButton, loadButton, settingsButton, mainMenuButton, quitButton and backButton.
    /// The scene's <see cref="GameplayEntryPoint"/> injects its dependencies.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    [DisallowMultipleComponent]
    public sealed class PauseMenuController : MonoBehaviour
    {
        private const string k_leavingWarning = "Progress since your last save will be lost.";

        [SerializeField] private PanelRenderer m_panelRenderer;
        [SerializeField] private VisualTreeAsset m_saveGameTemplate;
        [SerializeField] private VisualTreeAsset m_loadGameTemplate;
        [SerializeField] private VisualTreeAsset m_settingsTemplate;

        [Tooltip("Optional Cancel action (for example UI/Cancel). Empty uses the Escape key.")]
        [SerializeField] private InputActionReference m_cancelAction;

        private CoreServices m_services;
        private Func<SaveSlotSummary> m_describeSave;
        private VisualElement m_root;
        private VisualElement m_gatedRoot;
        private VisualElement m_gatedModal;
        private ToolkitView m_panelView;
        private Func<bool> m_panelEscape;
        private float m_timeScaleBeforePause = 1f;
        private int m_treeVersion = -1;

        /// <summary>Raised after the menu opens or closes, with the new state.</summary>
        public event Action<bool> PauseChanged;

        /// <summary>Whether the game is paused by this menu.</summary>
        public bool IsPaused { get; private set; }

        /// <summary>Panel currently shown while paused.</summary>
        public PauseMenuPanel CurrentPanel { get; private set; } = PauseMenuPanel.Main;

        private void OnEnable()
        {
            if (m_panelRenderer == null)
            {
                m_panelRenderer = GetComponent<PanelRenderer>();
            }

            m_panelRenderer.RegisterUIReloadCallback(HandleUIReload);
            MenuInput.Enable(m_cancelAction);
        }

        private void OnDisable()
        {
            if (m_panelRenderer != null)
            {
                m_panelRenderer.UnregisterUIReloadCallback(HandleUIReload);
            }

            if (IsPaused)
            {
                Resume();
            }

            ReleasePanel();
            LeaveInputGate();
            m_root = null;
            m_treeVersion = -1;
        }

        private void Update()
        {
            if (m_services == null || m_services.Scenes.IsLoading || !MenuInput.WasCancelPressed(m_cancelAction))
            {
                return;
            }

            if (!IsPaused)
            {
                Pause();
                return;
            }

            if (m_panelEscape != null && m_panelEscape())
            {
                return;
            }

            if (CurrentPanel != PauseMenuPanel.Main)
            {
                ShowPanel(PauseMenuPanel.Main);
                return;
            }

            Resume();
        }

        /// <summary>Supplies the services and a callback that describes the running game as a save card.</summary>
        public void InjectDependencies(CoreServices services, Func<SaveSlotSummary> describeSave)
        {
            m_services = services ?? throw new ArgumentNullException(nameof(services));
            m_describeSave = describeSave ?? throw new ArgumentNullException(nameof(describeSave));
            BindRoot();
        }

        /// <summary>Opens the menu on its main column and stops game time.</summary>
        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            m_timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
            IsPaused = true;
            ShowPanel(PauseMenuPanel.Main);
            PauseChanged?.Invoke(true);
        }

        /// <summary>Closes the menu and restores the time scale it found.</summary>
        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            ReleasePanel();
            IsPaused = false;
            Time.timeScale = m_timeScaleBeforePause;
            m_root?.Q("pauseRoot")?.AddToClassList("hidden");
            PauseChanged?.Invoke(false);
        }

        /// <summary>Shows a panel; only meaningful while paused.</summary>
        public void ShowPanel(PauseMenuPanel panel)
        {
            CurrentPanel = panel;
            if (m_root == null || m_services == null)
            {
                return;
            }

            ReleasePanel();
            m_root.Q("pauseRoot").EnableInClassList("hidden", !IsPaused);
            m_root.Q("pauseColumn").EnableInClassList("hidden", panel != PauseMenuPanel.Main);
            m_root.Q("panelHost").EnableInClassList("hidden", panel == PauseMenuPanel.Main);
            VisualElement content = m_root.Q("panelContent");
            content.Clear();
            var title = m_root.Q<Label>("panelTitle");
            switch (panel)
            {
                case PauseMenuPanel.SaveGame:
                    title.text = "Save game";
                    var save = new SaveGameView(MenuTemplates.Clone(m_saveGameTemplate, content), m_services.SaveGames,
                        m_describeSave(), HandleSaved, () => ShowPanel(PauseMenuPanel.Main));
                    m_panelView = save;
                    m_panelEscape = save.HandleEscape;
                    break;
                case PauseMenuPanel.LoadGame:
                    title.text = "Load game";
                    var load = new LoadGameView(MenuTemplates.Clone(m_loadGameTemplate, content), m_services.SaveGames, k_leavingWarning);
                    m_panelView = load;
                    m_panelEscape = load.HandleEscape;
                    break;
                case PauseMenuPanel.Settings:
                    title.text = "Settings";
                    m_panelView = new SettingsView(MenuTemplates.Clone(m_settingsTemplate, content), m_services.Settings);
                    break;
                default:
                    m_root.Q<Button>("resumeButton")?.Focus();
                    break;
            }
        }

        private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            if (m_treeVersion == version && m_root == root)
            {
                return;
            }

            m_treeVersion = version;
            LeaveInputGate();
            m_root = root;
            BindRoot();
        }

        // Buttons are bound directly on the tree; they live and die with it, so a reload rebinds them.
        private void BindRoot()
        {
            if (m_root == null || m_services == null)
            {
                return;
            }

            JoinInputGate();
            BindButton("resumeButton", Resume);
            BindButton("saveButton", () => ShowPanel(PauseMenuPanel.SaveGame));
            BindButton("loadButton", () => ShowPanel(PauseMenuPanel.LoadGame));
            BindButton("settingsButton", () => ShowPanel(PauseMenuPanel.Settings));
            BindButton("mainMenuButton", m_services.Scenes.ReturnToMainMenu);
            BindButton("quitButton", m_services.Scenes.Quit);
            BindButton("backButton", () => ShowPanel(PauseMenuPanel.Main));
            ShowPanel(CurrentPanel);
        }

        // The open pause overlay is a modal, so world hover, clicks and camera input stop while it is shown.
        private void JoinInputGate()
        {
            LeaveInputGate();
            m_gatedRoot = m_root;
            m_gatedModal = m_root.Q("pauseRoot");
            m_services.Input.RegisterPanel(m_gatedRoot);
            if (m_gatedModal != null)
            {
                m_services.Input.RegisterModal(m_gatedModal);
            }
        }

        private void LeaveInputGate()
        {
            if (m_services == null)
            {
                return;
            }

            if (m_gatedRoot != null)
            {
                m_services.Input.UnregisterPanel(m_gatedRoot);
            }

            if (m_gatedModal != null)
            {
                m_services.Input.UnregisterModal(m_gatedModal);
            }

            m_gatedRoot = null;
            m_gatedModal = null;
        }

        private void BindButton(string buttonName, Action action)
        {
            var button = m_root.Q<Button>(buttonName);
            if (button != null)
            {
                button.clickable = new Clickable(action);
            }
        }

        private void BindButton(string buttonName, Func<bool> action)
        {
            // A statement body converts only to Action; an expression body would pick this overload again and recurse.
            Action discardResult = () =>
            {
                action();
            };
            BindButton(buttonName, discardResult);
        }

        private void HandleSaved(SaveSlotSummary saved)
        {
            ShowPanel(PauseMenuPanel.Main);
        }

        private void ReleasePanel()
        {
            m_panelView?.Dispose();
            m_panelView = null;
            m_panelEscape = null;
        }
    }
}
