using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems.Authoring
{
    /// <summary>
    /// Authors the Core Systems kit's assets through Editor APIs: PanelSettings, the CoreServices prefab and the
    /// Bootstrap, MainMenu and Gameplay scenes, then registers the scenes in the build list.
    /// Run from the menu or headless with -executeMethod UnityStarter.CoreSystems.Authoring.AuthorCoreSystems.Run.
    /// </summary>
    public static class AuthorCoreSystems
    {
        private const string k_root = "Assets/CoreSystems";
        private const string k_uI = k_root + "/UI";
        private const string k_scenes = k_root + "/Scenes";
        private const string k_mixerPath = k_root + "/Audio/CoreSystemsMixer.mixer";
        private const string k_panelSettingsPath = k_uI + "/CoreSystemsPanelSettings.asset";
        private const string k_prefabPath = k_root + "/Bootstrap/CoreServices.prefab";

        [MenuItem("Core Systems/Authoring/Author Kit Assets")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            AudioMixer mixer = PrepareMixer();
            PanelSettings panelSettings = CreatePanelSettings();
            GameObject servicesPrefab = CreateServicesPrefab(mixer);

            string bootstrap = CreateBootstrapScene(servicesPrefab);
            string mainMenu = CreateMainMenuScene(panelSettings);
            string gameplay = CreateGameplayScene(panelSettings);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrap, true),
                new EditorBuildSettingsScene(mainMenu, true),
                new EditorBuildSettingsScene(gameplay, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[AuthorCoreSystems] Done.");
        }

        private static AudioMixer PrepareMixer()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(k_mixerPath);
            if (mixer == null)
            {
                throw new System.InvalidOperationException("Mixer missing at " + k_mixerPath);
            }

            if (mixer.name != "CoreSystemsMixer")
            {
                mixer.name = "CoreSystemsMixer";
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssetIfDirty(mixer);
            }

            return mixer;
        }

        private static PanelSettings CreatePanelSettings()
        {
            PanelSettings existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_panelSettingsPath);
            if (existing != null)
            {
                return existing;
            }

            PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(k_uI + "/CoreSystemsTheme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            AssetDatabase.CreateAsset(settings, k_panelSettingsPath);
            return settings;
        }

        private static GameObject CreateServicesPrefab(AudioMixer mixer)
        {
            var root = new GameObject("CoreServices");
            AudioManager audio = root.AddComponent<AudioManager>();
            SettingsManager settings = root.AddComponent<SettingsManager>();
            GraphicsSettingsController graphics = root.AddComponent<GraphicsSettingsController>();
            AudioSettingsController audioSettings = root.AddComponent<AudioSettingsController>();
            CameraSettingsController camera = root.AddComponent<CameraSettingsController>();
            TooltipSettingsController tooltips = root.AddComponent<TooltipSettingsController>();
            SceneFlow sceneFlow = root.AddComponent<SceneFlow>();
            CoreBootstrapper bootstrapper = root.AddComponent<CoreBootstrapper>();

            Assign(audio, "m_mixer", mixer);
            Assign(audio, "m_sfxWorldGroup", FindGroup(mixer, "SFX_World"));
            Assign(audio, "m_sfxUIGroup", FindGroup(mixer, "SFX_UI"));
            Assign(settings, "m_graphics", graphics);
            Assign(settings, "m_audio", audioSettings);
            Assign(settings, "m_camera", camera);
            Assign(settings, "m_tooltips", tooltips);
            Assign(bootstrapper, "m_audio", audio);
            Assign(bootstrapper, "m_settings", settings);
            Assign(bootstrapper, "m_sceneFlow", sceneFlow);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, k_prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static string CreateBootstrapScene(GameObject servicesPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(servicesPrefab, scene);
            return Save(scene, "Bootstrap");
        }

        private static string CreateMainMenuScene(PanelSettings panelSettings)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(new Color(0.06f, 0.07f, 0.09f));

            var menu = new GameObject("MainMenu");
            PanelRenderer renderer = AddPanel(menu, panelSettings, "MainMenu.uxml");
            MainMenuController controller = menu.AddComponent<MainMenuController>();
            Assign(controller, "m_panelRenderer", renderer);
            Assign(controller, "m_settingsTemplate", LoadUxml("Settings.uxml"));
            Assign(controller, "m_loadGameTemplate", LoadUxml("LoadGame.uxml"));
            return Save(scene, "MainMenu");
        }

        private static string CreateGameplayScene(PanelSettings panelSettings)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 4f, -8f), Quaternion.Euler(25f, 0f, 0f));
            UnityCameraProjectionTarget cameraTarget = camera.gameObject.AddComponent<UnityCameraProjectionTarget>();

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "SaveableCube";
            cube.transform.position = new Vector3(0f, 0.5f, 0f);
            SaveableTransform saveable = cube.AddComponent<SaveableTransform>();
            saveable.SetSaveKey("cube");

            var pause = new GameObject("PauseMenu");
            PanelRenderer renderer = AddPanel(pause, panelSettings, "PauseMenu.uxml");
            PauseMenuController pauseMenu = pause.AddComponent<PauseMenuController>();
            Assign(pauseMenu, "m_panelRenderer", renderer);
            Assign(pauseMenu, "m_saveGameTemplate", LoadUxml("SaveGame.uxml"));
            Assign(pauseMenu, "m_loadGameTemplate", LoadUxml("LoadGame.uxml"));
            Assign(pauseMenu, "m_settingsTemplate", LoadUxml("Settings.uxml"));

            var entry = new GameObject("GameplayEntryPoint");
            GameplayEntryPoint entryPoint = entry.AddComponent<GameplayEntryPoint>();
            Assign(entryPoint, "m_pauseMenu", pauseMenu);
            Assign(entryPoint, "m_cameraTarget", cameraTarget);
            return Save(scene, "Gameplay");
        }

        private static void CreateCamera(Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            go.AddComponent<AudioListener>();
        }

        private static PanelRenderer AddPanel(GameObject go, PanelSettings panelSettings, string uxml)
        {
            PanelRenderer renderer = go.AddComponent<PanelRenderer>();
            renderer.panelSettings = panelSettings;
            renderer.visualTreeAsset = LoadUxml(uxml);
            return renderer;
        }

        private static VisualTreeAsset LoadUxml(string file)
        {
            VisualTreeAsset asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_uI + "/" + file);
            if (asset == null)
            {
                throw new System.InvalidOperationException("UXML missing: " + file);
            }

            return asset;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            foreach (AudioMixerGroup group in groups)
            {
                if (group.name == name)
                {
                    return group;
                }
            }

            throw new System.InvalidOperationException("Mixer group missing: " + name);
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.InvalidOperationException(target.GetType().Name + " has no field " + field);
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string Save(Scene scene, string name)
        {
            string path = k_scenes + "/" + name + ".unity";
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new System.InvalidOperationException("Could not save " + path);
            }

            return path;
        }
    }
}
