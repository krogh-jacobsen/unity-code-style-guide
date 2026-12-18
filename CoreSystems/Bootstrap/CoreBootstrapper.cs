using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Composition root for the whole game. Lives on the CoreServices prefab in the Bootstrap scene (build index 0).
    /// On Awake it keeps itself across scene loads, initializes audio, then settings, then the save catalog, and builds
    /// <see cref="CoreServices"/>. After every scene load it calls <see cref="ISceneEntryPoint.Initialize"/> on that
    /// scene's root entry points. On Start it opens the main menu (or, in the Editor, the scene you pressed Play in).
    /// A second bootstrapper, for example from loading the Bootstrap scene again, destroys itself.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class CoreBootstrapper : MonoBehaviour
    {
        /// <summary>SessionState key the Editor play-mode hook writes with the scene to open after bootstrapping.</summary>
        public const string EditorStartSceneKey = "UnityStarter.CoreSystems.EditorStartScene";

        private static CoreBootstrapper s_instance;

        [SerializeField] private AudioManager m_audio;
        [SerializeField] private SettingsManager m_settings;
        [SerializeField] private SceneFlow m_sceneFlow;

        [Header("Saves")]
        [Tooltip("Folder under Application.persistentDataPath that holds the save files.")]
        [SerializeField] private string m_saveFolder = "Saves";

        [Tooltip("Current save format. Increase it when the payload changes incompatibly; older saves then list as Other version.")]
        [SerializeField, Min(1)] private int m_saveFormatVersion = 1;

        private readonly List<ISceneEntryPoint> m_entryPoints = new List<ISceneEntryPoint>();
        private FileSaveGameCatalog m_catalog;
        private string m_bootstrapScenePath;

        /// <summary>The services built on Awake; null on a duplicate that is destroying itself.</summary>
        public CoreServices Services { get; private set; }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this;
            // Recorded before DontDestroyOnLoad moves this object into a scene with no path.
            m_bootstrapScenePath = gameObject.scene.path;
            DontDestroyOnLoad(gameObject);
            m_settings.InjectDependencies(m_audio);
            m_settings.InitializeSession();
            string folder = Path.Combine(Application.persistentDataPath, m_saveFolder);
            m_catalog = new FileSaveGameCatalog(folder, m_saveFormatVersion, CapturePayload, LoadSlot);
            Services = new CoreServices(m_audio, m_settings, m_catalog, m_sceneFlow, new InputGate());
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            if (s_instance != this)
            {
                return;
            }

            if (!TryOpenEditorStartScene())
            {
                m_sceneFlow.ReturnToMainMenu();
            }
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private string CapturePayload()
        {
            return Services.CaptureActiveSession();
        }

        private void LoadSlot(SaveSlotSummary slot)
        {
            if (m_catalog.TryReadPayload(slot, out string payload))
            {
                m_sceneFlow.LoadSavedGame(payload);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Services == null)
            {
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                m_entryPoints.Clear();
                root.GetComponentsInChildren(true, m_entryPoints);
                foreach (ISceneEntryPoint entryPoint in m_entryPoints)
                {
                    entryPoint.Initialize(Services);
                }
            }

            m_entryPoints.Clear();
        }

        // The Editor hook starts Play Mode in the Bootstrap scene and records the scene you were editing.
        private bool TryOpenEditorStartScene()
        {
#if UNITY_EDITOR
            string path = UnityEditor.SessionState.GetString(EditorStartSceneKey, string.Empty);
            UnityEditor.SessionState.EraseString(EditorStartSceneKey);
            if (string.IsNullOrEmpty(path) || path == m_bootstrapScenePath)
            {
                return false;
            }

            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, parameters);
            return true;
#else
            return false;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_instance = null;
        }
    }
}
