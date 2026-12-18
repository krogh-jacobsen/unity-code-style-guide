using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UnityStarter.CoreSystems.Tests
{
    /// <summary>
    /// End-to-end check of the sample scenes: Bootstrap opens the main menu, New game opens Gameplay, and a save
    /// restores a moved SaveableTransform. Uses the kit's real scenes and file catalog; deletes the save it makes.
    /// </summary>
    public sealed class CoreSystemsSmokeTests
    {
        private const string k_bootstrapScene = "Assets/CoreSystems/Scenes/Bootstrap.unity";
        // Real time, not frames: batch mode runs uncapped, so a frame budget can expire before a first scene load.
        private const float k_timeoutSeconds = 30f;

        [UnityTest]
        public IEnumerator Bootstrap_MenuNewGameSaveLoad_RestoresSavedState()
        {
            EditorSceneManager.OpenScene(k_bootstrapScene);
            yield return new EnterPlayMode();

            yield return WaitForScene("MainMenu");
            CoreServices services = UnityEngine.Object.FindFirstObjectByType<CoreBootstrapper>().Services;
            Assert.That(services, Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<MainMenuController>(), Is.Not.Null);

            Assert.That(services.Scenes.StartNewGame(), Is.True);
            yield return WaitForScene("Gameplay");
            Assert.That(services.ActiveSaveRegistry, Is.Not.Null);

            var saved = new Vector3(3f, 0.5f, 2f);
            GameObject.Find("SaveableCube").transform.position = saved;
            SaveSlotSummary slot = services.SaveGames.Save(
                new SaveSlotSummary(null, "Smoke test", "Gameplay", DateTime.Now, TimeSpan.Zero));
            Assert.That(slot, Is.Not.Null, services.SaveGames.LastError);
            GameObject.Find("SaveableCube").transform.position = Vector3.zero;

            try
            {
                services.SaveGames.Load(slot);
                Assert.That(services.Scenes.IsLoading, Is.True, "Load should start a scene load");
                yield return WaitWhileLoading(services.Scenes);

                Vector3 restored = GameObject.Find("SaveableCube").transform.position;
                Assert.That(Vector3.Distance(restored, saved), Is.LessThan(0.001f));
                GameplayEntryPoint entryPoint = UnityEngine.Object.FindFirstObjectByType<GameplayEntryPoint>();
                Assert.That(entryPoint.LastRestore.Missing, Is.Empty);
                Assert.That(entryPoint.LastRestore.Unknown, Is.Empty);
            }
            finally
            {
                services.SaveGames.Delete(slot);
            }

            Assert.That(services.Scenes.ReturnToMainMenu(), Is.True);
            yield return WaitForScene("MainMenu");
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// The menus receive their UI. PanelRenderer builds its tree only while rendering runs, which batch mode skips,
        /// so this test needs a graphical Editor (the Editor binary with -runTests and without -batchmode).
        /// </summary>
        [UnityTest]
        public IEnumerator Menus_ReceiveTheirUITrees()
        {
            if (Application.isBatchMode)
            {
                Assert.Ignore("PanelRenderer UI is built only while rendering runs; run this test in a graphical Editor.");
            }

            EditorSceneManager.OpenScene(k_bootstrapScene);
            yield return new EnterPlayMode();
            yield return WaitForScene("MainMenu");
            yield return WaitForRoot(UnityEngine.Object.FindFirstObjectByType<MainMenuController>());
            CoreServices services = UnityEngine.Object.FindFirstObjectByType<CoreBootstrapper>().Services;
            Assert.That(services.Scenes.StartNewGame(), Is.True);
            yield return WaitForScene("Gameplay");
            yield return WaitForRoot(UnityEngine.Object.FindFirstObjectByType<PauseMenuController>());
            Assert.That(services.Scenes.ReturnToMainMenu(), Is.True);
            yield return WaitForScene("MainMenu");
            yield return new ExitPlayMode();
        }

        // The controllers keep the tree PanelRenderer hands them in a private field; there is no public accessor.
        private static IEnumerator WaitForRoot(MonoBehaviour controller)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            System.Reflection.FieldInfo field = controller.GetType().GetField("m_root", flags);
            float deadline = Time.realtimeSinceStartup + k_timeoutSeconds;
            while (field.GetValue(controller) == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(field.GetValue(controller), Is.Not.Null, controller.GetType().Name + " never received its UI tree");
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + k_timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                {
                    yield return null;
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"Timed out waiting for scene {sceneName}; active scene is '{SceneManager.GetActiveScene().path}', "
                + $"bootstrapper present: {UnityEngine.Object.FindFirstObjectByType<CoreBootstrapper>() != null}, "
                + $"start scene: '{EditorSceneManager.playModeStartScene}', {Describe()}");
        }

        private static string Describe()
        {
            SceneFlow flow = UnityEngine.Object.FindFirstObjectByType<SceneFlow>();
            string state = flow == null ? "no SceneFlow" : $"loading={flow.IsLoading} progress={flow.Progress}";
            return $"{state} frame={Time.frameCount} timeScale={Time.timeScale} playing={Application.isPlaying}";
        }

        private static IEnumerator WaitWhileLoading(SceneFlow sceneFlow)
        {
            float deadline = Time.realtimeSinceStartup + k_timeoutSeconds;
            while (sceneFlow.IsLoading && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(sceneFlow.IsLoading, Is.False, "Timed out waiting for the scene load");
            yield return null;
        }
    }
}
