using UnityEngine;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Runs a <see cref="TooltipSession"/> on a panel in this scene: help for its UI, and for the world when a camera is
    /// set. Elements of every PanelRenderer that shares the panel's PanelSettings get help, since they share one panel.
    /// Uses the tooltip preferences and input gate from <see cref="CoreServices"/> when the scene was bootstrapped.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TooltipLayer : MonoBehaviour, ISceneEntryPoint
    {
        [Tooltip("Panel the card is drawn in; defaults to the PanelRenderer on this GameObject.")]
        [SerializeField] private PanelRenderer m_panelRenderer;

        [Tooltip("Camera for world help on objects with a WorldTooltipSource. Leave empty for UI help only.")]
        [SerializeField] private Camera m_worldCamera;

        private CoreServices m_services;
        private VisualElement m_root;
        private int m_treeVersion = -1;
        private TooltipSession m_session;

        /// <summary>The running session, or null before the panel is ready.</summary>
        public TooltipSession Session => m_session;

        /// <inheritdoc/>
        public void Initialize(CoreServices services)
        {
            m_services = services;
            Rebuild();
        }

        private void OnEnable()
        {
            if (m_panelRenderer == null)
            {
                m_panelRenderer = GetComponent<PanelRenderer>();
            }

            if (m_panelRenderer != null)
            {
                m_panelRenderer.RegisterUIReloadCallback(HandleUIReload);
            }
        }

        private void OnDisable()
        {
            if (m_panelRenderer != null)
            {
                m_panelRenderer.UnregisterUIReloadCallback(HandleUIReload);
            }

            ReleaseSession();
            m_root = null;
            m_treeVersion = -1;
        }

        private void LateUpdate()
        {
            m_session?.Tick();
        }

        private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            if (m_treeVersion == version && m_root == root)
            {
                return;
            }

            m_treeVersion = version;
            m_root = root;
            Rebuild();
        }

        private void Rebuild()
        {
            ReleaseSession();
            if (m_root == null || !isActiveAndEnabled)
            {
                return;
            }

            // Unity's null check first: an unassigned category is a destroyed-object stand-in, not a C# null.
            TooltipSettingsController tooltips = m_services?.Settings.Tooltips;
            ITooltipPreferences preferences = tooltips != null ? tooltips : null;
            InputGate gate = m_services?.Input;
            IWorldTooltipAdapter world = m_worldCamera != null ? new ComponentWorldTooltipAdapter() : null;
            m_session = new TooltipSession(m_root, preferences, gate, world, GetWorldCamera);
        }

        private Camera GetWorldCamera() => m_worldCamera;

        private void ReleaseSession()
        {
            m_session?.Dispose();
            m_session = null;
        }
    }
}
