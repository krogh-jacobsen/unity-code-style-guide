using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace UnityStarter.CoreSystems.Tests
{
    public sealed class SettingsPersistenceTests
    {
        private readonly List<GameObject> m_hosts = new List<GameObject>();
        private MemorySettingsStore m_store;
        private float m_listenerVolume;

        [SetUp]
        public void SetUp()
        {
            m_store = new MemorySettingsStore();
            m_listenerVolume = AudioListener.volume;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject host in m_hosts)
            {
                Object.DestroyImmediate(host);
            }

            m_hosts.Clear();
            AudioListener.volume = m_listenerVolume;
        }

        [Test]
        public void AudioVolumes_PersistThroughTheStoreAndClamp()
        {
            AudioSettingsController first = AddController<AudioSettingsController>();
            first.SetVolume(AudioBus.Music, 25f);
            first.SetVolume(AudioBus.Sfx, 150f);
            AudioSettingsController second = AddController<AudioSettingsController>();

            second.LoadSettings();

            Assert.That(second.MusicVolume, Is.EqualTo(25f).Within(0.001f));
            Assert.That(second.SfxVolume, Is.EqualTo(100f));
            Assert.That(m_store.HasKey("Audio_" + AudioBusInfo.ExposedVolumeParam(AudioBus.Music)), Is.True);
        }

        [Test]
        public void AudioReset_RestoresDefaultsAndSaves()
        {
            AudioSettingsController audio = AddController<AudioSettingsController>();
            audio.SetVolume(AudioBus.Master, 5f);
            audio.MuteAll = true;

            audio.ResetToDefaults();

            Assert.That(audio.MasterVolume, Is.EqualTo(80f));
            Assert.That(audio.MuteAll, Is.False);
            Assert.That(m_store.SaveCount, Is.GreaterThan(0));
        }

        [Test]
        public void CameraProjection_IsAppliedToTheInjectedTargetAndPersisted()
        {
            CameraSettingsController first = AddController<CameraSettingsController>();
            var target = new RecordingCameraTarget();
            first.InjectDependencies(target);

            first.ProjectionIndex = (int)CameraProjection.Orthographic;
            CameraSettingsController second = AddController<CameraSettingsController>();
            second.LoadSettings();

            Assert.That(target.Last, Is.EqualTo(CameraProjection.Orthographic));
            Assert.That(second.ProjectionIndex, Is.EqualTo((int)CameraProjection.Orthographic));
        }

        [Test]
        public void TooltipSeenTips_PersistAndReset()
        {
            TooltipSettingsController first = AddController<TooltipSettingsController>();
            first.MarkTipSeen("intro");
            TooltipSettingsController second = AddController<TooltipSettingsController>();
            second.LoadSettings();

            Assert.That(second.HasSeenTip("intro"), Is.True);

            second.ResetSeenTips();
            Assert.That(second.SeenTipCount, Is.Zero);
        }

        private T AddController<T>() where T : SettingsControllerBase
        {
            // Controllers disallow duplicates, so each instance gets its own host.
            var host = new GameObject("SettingsTestHost");
            m_hosts.Add(host);
            T controller = host.AddComponent<T>();
            controller.UseStore(m_store);
            return controller;
        }

        private sealed class RecordingCameraTarget : ICameraProjectionTarget
        {
            public CameraProjection Last { get; private set; }

            public void SetProjection(CameraProjection projection)
            {
                Last = projection;
            }
        }
    }
}
