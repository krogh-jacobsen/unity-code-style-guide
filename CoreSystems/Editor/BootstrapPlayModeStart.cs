using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityStarter.CoreSystems.Editor
{
    /// <summary>
    /// Makes Play Mode always start in the Bootstrap scene (build index 0), so services exist in whichever scene you
    /// are editing, then reopens that scene. Toggle it under Core Systems > Start Play Mode From Bootstrap.
    /// </summary>
    [InitializeOnLoad]
    public static class BootstrapPlayModeStart
    {
        private const string k_menuPath = "Core Systems/Start Play Mode From Bootstrap";
        private const string k_enabledKey = "UnityStarter.CoreSystems.StartFromBootstrap";

        static BootstrapPlayModeStart()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.delayCall += Apply;
        }

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(k_enabledKey, true);
            set => EditorPrefs.SetBool(k_enabledKey, value);
        }

        [MenuItem(k_menuPath, priority = 0)]
        private static void Toggle()
        {
            IsEnabled = !IsEnabled;
            Apply();
        }

        [MenuItem(k_menuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(k_menuPath, IsEnabled);
            return true;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            Apply();
            if (EditorSceneManager.playModeStartScene != null)
            {
                SessionState.SetString(CoreBootstrapper.EditorStartSceneKey, EditorSceneManager.GetActiveScene().path);
            }
        }

        // Uses the first enabled scene in the build profile; with none, Play Mode starts in the open scene as usual.
        private static void Apply()
        {
            SceneAsset bootstrap = null;
            if (IsEnabled)
            {
                foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                {
                    if (scene.enabled)
                    {
                        bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path);
                        break;
                    }
                }
            }

            EditorSceneManager.playModeStartScene = bootstrap;
            if (IsEnabled && bootstrap == null)
            {
                Debug.LogWarning("[CoreSystems] No enabled scene in the build profile; Play Mode starts in the open scene.");
            }
        }
    }
}
