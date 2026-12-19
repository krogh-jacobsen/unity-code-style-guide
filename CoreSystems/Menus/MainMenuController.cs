using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>Panels the main menu shows; <see cref="Extension"/> is a game's <see cref="IMainMenuPanel"/>.</summary>
    public enum MainMenuPanel
    {
        Main,
        LoadGame,
        Settings,
        Extension
    }

    /// <summary>
    /// Main menu shell and the MainMenu scene's entry point. Owns panel lifetimes (Load game, Settings and any
    /// <see cref="IMainMenuPanel"/> on this GameObject) and shows a loading overlay while <see cref="SceneFlow"/> loads.
    /// The UXML must contain: menuColumn, panelHost, panelContent, panelTitle (Label), loadingColumn, loadingProgress
    /// (ProgressBar) and loadingStatus (Label); <see cref="MainMenuView"/> lists its own names. Opened without the
    /// bootstrap, it falls back to sample saves so the screen can still be designed, and New game is unavailable.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour, ISceneEntryPoint
    {
        [SerializeField] private PanelRenderer m_panelRenderer;
        [SerializeField] private VisualTreeAsset m_settingsTemplate;
        [SerializeField] private VisualTreeAsset m_loadGameTemplate;

        [Tooltip("Optional Cancel action (for example UI/Cancel). Empty uses the Escape key.")]
        [SerializeField] private InputActionReference m_cancelAction;

        [Tooltip("Images cross-faded behind the menu, in order; loops.")]
        [SerializeField] private Texture2D[] m_backgroundSlides = Array.Empty<Texture2D>();

        [Tooltip("Seconds each background image stays before the next fades in.")]
        [SerializeField, Min(2f)] private float m_slideSeconds = 7f;

        [Tooltip("Example saves shown when the scene runs without the bootstrap; empty shows none.")]
        [SerializeField] private SampleSavesDataSO m_sampleSaves;

        private CoreServices m_services;
        private ISaveGameCatalog m_saveGames;
        private IReadOnlyList<IMainMenuPanel> m_panels;
        private VisualElement m_root;
        private MainMenuView m_menu;
        private ToolkitView m_panelView;
        private Func<bool> m_panelEscape;
        private bool m_isReady;
        private int m_treeVersion = -1;

        /// <summary>Panel currently shown; survives visual-tree reloads.</summary>
        public MainMenuPanel CurrentPanel { get; private set; } = MainMenuPanel.Main;

        /// <summary>Id of the shown game panel while <see cref="CurrentPanel"/> is Extension, otherwise null.</summary>
        public string CurrentPanelId { get; private set; }

        /// <summary>Game panels on this GameObject, in component order, cached on first access.</summary>
        public IReadOnlyList<IMainMenuPanel> Panels => m_panels ??= Array.AsReadOnly(GetComponents<IMainMenuPanel>());

        /// <summary>Saved games behind Continue and Load game; null before initialization.</summary>
        public ISaveGameCatalog SaveGames => m_saveGames;

        /// <summary>Whether the bootstrap supplied services, so New game and loading work.</summary>
        public bool HasServices => m_services != null;

        /// <summary>Whether a scene load is under way; menu input is ignored.</summary>
        public bool IsLoading => m_services != null && m_services.Scenes.IsLoading;

        /// <summary>Background images; may be empty.</summary>
        public IReadOnlyList<Texture2D> BackgroundSlides => m_backgroundSlides;

        /// <summary>Seconds each background image is shown, at least 2.</summary>
        public float SlideSeconds => m_slideSeconds;

        /// <summary>The bound visual tree; null before the renderer creates it.</summary>
        public VisualElement Root => m_root;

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

            UnsubscribeLoading();
            ReleaseViews();
            m_root = null;
            m_treeVersion = -1;
        }

        private void Start()
        {
            if (m_services == null)
            {
                Debug.LogWarning("[MainMenu] Running without the bootstrap: showing sample saves; New game is unavailable. "
                    + "Start Play Mode from the Bootstrap scene, or enable Core Systems > Start Play Mode From Bootstrap.", this);
                m_saveGames = m_sampleSaves != null ? m_sampleSaves.CreateCatalog(DateTime.Now) : new InMemorySaveGameCatalog();
                MarkReady();
            }
        }

        private void Update()
        {
            if (IsLoading || !MenuInput.WasCancelPressed(m_cancelAction))
            {
                return;
            }

            // An open inline prompt (rename, delete) closes before the panel does.
            if (m_panelEscape != null && m_panelEscape())
            {
                return;
            }

            if (CurrentPanel != MainMenuPanel.Main)
            {
                ShowPanel(MainMenuPanel.Main);
            }
        }

        /// <inheritdoc/>
        public void Initialize(CoreServices services)
        {
            m_services = services ?? throw new ArgumentNullException(nameof(services));
            m_saveGames = services.SaveGames;
            m_saveGames.Refresh();
            services.Scenes.LoadStarted += HandleLoadStarted;
            services.Scenes.ProgressChanged += HandleLoadProgress;
            MarkReady();
        }

        /// <summary>Switches to a built-in panel, disposing the previous panel's callbacks.</summary>
        public void ShowPanel(MainMenuPanel panel)
        {
            if (panel == MainMenuPanel.Extension)
            {
                throw new ArgumentException("Show a game panel by its id.", nameof(panel));
            }

            Show(panel, null);
        }

        /// <summary>Switches to the game panel with <paramref name="id"/>.</summary>
        public void ShowPanel(string id)
        {
            if (Find(id) == null)
            {
                throw new ArgumentException($"No main-menu panel '{id}' on {name}.", nameof(id));
            }

            Show(MainMenuPanel.Extension, id);
        }

        /// <summary>Starts a new game through <see cref="SceneFlow"/>; does nothing without the bootstrap.</summary>
        public void StartNewGame()
        {
            if (m_services == null)
            {
                Debug.LogWarning("[MainMenu] New game needs the bootstrap scene.", this);
                return;
            }

            m_services.Scenes.StartNewGame();
        }

        /// <summary>Quits the player, or leaves Play Mode in the Editor.</summary>
        public void Quit()
        {
            if (m_services != null)
            {
                m_services.Scenes.Quit();
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void MarkReady()
        {
            if (m_isReady)
            {
                return;
            }

            m_isReady = true;
            Rebuild();
        }

        private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            if (m_treeVersion == version && m_root == root)
            {
                return;
            }

            m_treeVersion = version;
            ReleaseViews();
            m_root = root;
            Rebuild();
        }

        private void Rebuild()
        {
            if (!m_isReady || m_root == null || !isActiveAndEnabled)
            {
                return;
            }

            ReleaseViews();
            m_menu = new MainMenuView(m_root, this);
            Show(CurrentPanel, CurrentPanelId);
            if (IsLoading)
            {
                HandleLoadProgress(m_services.Scenes.Progress);
            }
        }

        private void ReleaseViews()
        {
            m_panelView?.Dispose();
            m_panelView = null;
            m_panelEscape = null;
            m_menu?.Dispose();
            m_menu = null;
        }

        private IMainMenuPanel Find(string id)
        {
            foreach (IMainMenuPanel panel in Panels)
            {
                if (panel.Id == id)
                {
                    return panel;
                }
            }

            return null;
        }

        private void Show(MainMenuPanel panel, string id)
        {
            foreach (IMainMenuPanel extension in Panels)
            {
                if (extension.Id != id)
                {
                    extension.OnHidden();
                }
            }

            CurrentPanel = panel;
            CurrentPanelId = id;
            if (!m_isReady || m_root == null)
            {
                return;
            }

            m_panelView?.Dispose();
            m_panelView = null;
            m_panelEscape = null;
            VisualElement content = m_root.Q("panelContent");
            content.Clear();
            m_root.Q("menuColumn").EnableInClassList("hidden", panel != MainMenuPanel.Main);
            m_root.Q("panelHost").EnableInClassList("hidden", panel == MainMenuPanel.Main);
            var title = m_root.Q<Label>("panelTitle");
            switch (panel)
            {
                case MainMenuPanel.LoadGame:
                    title.text = "Load game";
                    var load = new LoadGameView(MenuTemplates.Clone(m_loadGameTemplate, content), m_saveGames);
                    m_panelView = load;
                    m_panelEscape = load.HandleEscape;
                    break;
                case MainMenuPanel.Settings:
                    title.text = "Settings";
                    SettingsManager settings = m_services?.Settings;
                    m_panelView = new SettingsView(MenuTemplates.Clone(m_settingsTemplate, content), settings);
                    break;
                case MainMenuPanel.Extension:
                    IMainMenuPanel extension = Find(id);
                    title.text = extension.Title;
                    m_panelView = extension.Open(content);
                    m_panelEscape = extension.HandleEscape;
                    break;
                default:
                    m_root.Q<Button>("newGameButton")?.Focus();
                    break;
            }
        }

        private void HandleLoadStarted(string sceneName)
        {
            HandleLoadProgress(0f);
        }

        // Replaces the menu column with a progress bar; survives visual-tree reloads through Rebuild.
        private void HandleLoadProgress(float progress)
        {
            if (m_root == null)
            {
                return;
            }

            m_root.Q("menuColumn").AddToClassList("hidden");
            m_root.Q("panelHost").AddToClassList("hidden");
            m_root.Q("loadingColumn").RemoveFromClassList("hidden");
            var bar = m_root.Q<ProgressBar>("loadingProgress");
            bar.value = progress * bar.highValue;
            bar.title = Mathf.RoundToInt(progress * 100f) + "%";
            m_root.Q<Label>("loadingStatus").text = progress < 1f ? "Loading…" : "Starting…";
        }

        private void UnsubscribeLoading()
        {
            if (m_services == null)
            {
                return;
            }

            m_services.Scenes.LoadStarted -= HandleLoadStarted;
            m_services.Scenes.ProgressChanged -= HandleLoadProgress;
        }
    }
}
