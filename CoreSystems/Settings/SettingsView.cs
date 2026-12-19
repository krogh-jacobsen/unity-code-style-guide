using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Settings screen: one tab per assigned category, with controls generated from the category's typed properties.
    /// Changes apply immediately; there is no Apply button. Expects Settings.uxml's named elements: graphicsButton,
    /// audioButton, cameraButton, helpButton, resetButton and the settingsContent ScrollView. A tab whose category is
    /// absent is hidden.
    /// </summary>
    public sealed class SettingsView : ToolkitView
    {
        private readonly SettingsManager m_settings;
        private CategoryView m_category;
        private SettingsControllerBase m_selected;

        /// <summary>Binds initialized settings; refreshing never writes values back.</summary>
        public SettingsView(VisualElement root, SettingsManager settings) : base(root)
        {
            m_settings = settings;
            Tab("graphicsButton", settings != null ? settings.Graphics : null);
            Tab("audioButton", settings != null ? settings.Audio : null);
            Tab("cameraButton", settings != null ? settings.Camera : null);
            Tab("helpButton", settings != null ? settings.Tooltips : null);
            Click("resetButton", ResetSelected);
            m_selected = FirstCategory();
            Build();
        }

        /// <summary>The category whose controls are shown, or null when none is assigned.</summary>
        public SettingsControllerBase Selected => m_selected;

        /// <summary>Shows the controls for <paramref name="category"/>.</summary>
        public void Select(SettingsControllerBase category)
        {
            m_selected = category;
            Build();
        }

        /// <inheritdoc/>
        public override void RefreshOnShow()
        {
            m_category?.RefreshOnShow();
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            m_category?.Dispose();
            base.Dispose();
        }

        private void Tab(string buttonName, SettingsControllerBase category)
        {
            var button = Root.Q<Button>(buttonName);
            if (button == null)
            {
                return;
            }

            button.EnableInClassList("hidden", category == null);
            if (category != null)
            {
                Click(buttonName, () => Select(category));
            }
        }

        private SettingsControllerBase FirstCategory()
        {
            if (m_settings == null)
            {
                return null;
            }

            if (m_settings.Graphics != null)
            {
                return m_settings.Graphics;
            }

            if (m_settings.Audio != null)
            {
                return m_settings.Audio;
            }

            return m_settings.Camera != null ? m_settings.Camera : m_settings.Tooltips;
        }

        private void ResetSelected()
        {
            if (m_selected != null)
            {
                m_selected.ResetToDefaults();
            }
        }

        private void Build()
        {
            m_category?.Dispose();
            var content = Root.Q<ScrollView>("settingsContent");
            content.Clear();
            m_category = new CategoryView(content, m_selected);
            Root.Q<Button>("resetButton").SetEnabled(m_selected != null);
            foreach (string tab in new[] { "graphicsButton", "audioButton", "cameraButton", "helpButton" })
            {
                Root.Q<Button>(tab)?.RemoveFromClassList("selected");
            }

            string selectedTab = m_selected switch
            {
                GraphicsSettingsController => "graphicsButton",
                AudioSettingsController => "audioButton",
                CameraSettingsController => "cameraButton",
                TooltipSettingsController => "helpButton",
                _ => null
            };
            if (selectedTab != null)
            {
                Root.Q<Button>(selectedTab)?.AddToClassList("selected");
            }
        }

        /// <summary>Controls for one category. Each control re-reads its value on SettingsChanged without notifying.</summary>
        private sealed class CategoryView : ToolkitView
        {
            private readonly List<Action> m_refresh = new List<Action>();

            public CategoryView(VisualElement root, SettingsControllerBase controller) : base(root)
            {
                if (controller == null)
                {
                    root.Add(new Label("No settings are available."));
                    return;
                }

                switch (controller)
                {
                    case GraphicsSettingsController graphics:
                        BuildGraphics(graphics);
                        break;
                    case AudioSettingsController audio:
                        BuildAudio(audio);
                        break;
                    case CameraSettingsController cameraSettings:
                        AddDropdown("Projection", "projection", cameraSettings.ProjectionOptions,
                            () => cameraSettings.ProjectionIndex, value => cameraSettings.ProjectionIndex = value);
                        break;
                    case TooltipSettingsController tooltips:
                        BuildTooltips(tooltips);
                        break;
                }

                controller.SettingsChanged += Refresh;
                Own(() => controller.SettingsChanged -= Refresh);
                Refresh();
            }

            public override void RefreshOnShow()
            {
                Refresh();
            }

            private void BuildGraphics(GraphicsSettingsController graphics)
            {
                AddDropdown("Window mode", "windowMode", graphics.WindowModeOptions,
                    () => graphics.WindowModeIndex, value => graphics.WindowModeIndex = value);
                AddDropdown("Resolution", "resolution", graphics.ResolutionOptions,
                    () => graphics.ResolutionIndex, value => graphics.ResolutionIndex = value);
                AddDropdown("Quality preset", "qualityPreset", graphics.QualityPresetOptions,
                    () => graphics.QualityPresetIndex, value => graphics.QualityPresetIndex = value);
                AddToggle("VSync", "vSync", () => graphics.VSync, value => graphics.VSync = value);
                AddDropdown("Frame rate limit", "frameRate", graphics.FrameRateOptions,
                    () => graphics.FrameRateLimitIndex, value => graphics.FrameRateLimitIndex = value);
                AddDropdown("Texture quality", "textureQuality", graphics.TextureQualityOptions,
                    () => graphics.TextureQualityIndex, value => graphics.TextureQualityIndex = value);
                AddDropdown("Anisotropic filtering", "anisotropic", graphics.AnisotropicOptions,
                    () => graphics.AnisotropicIndex, value => graphics.AnisotropicIndex = value);
                AddSlider("Render scale", "renderScale", GraphicsSettingsController.MinRenderScale,
                    GraphicsSettingsController.MaxRenderScale, () => graphics.RenderScale, value => graphics.RenderScale = value);
                AddToggle("HDR", "hdr", () => graphics.Hdr, value => graphics.Hdr = value);
                AddToggle("FPS counter", "fpsCounter", () => graphics.FpsCounter, value => graphics.FpsCounter = value);
            }

            private void BuildAudio(AudioSettingsController audio)
            {
                AddVolume("Master", "masterVolume", audio, AudioBus.Master);
                AddVolume("Music", "musicVolume", audio, AudioBus.Music);
                AddVolume("Effects", "sfxVolume", audio, AudioBus.Sfx);
                AddVolume("Ambience", "ambienceVolume", audio, AudioBus.Ambience);
                AddVolume("Voice", "voiceVolume", audio, AudioBus.Voice);
                AddToggle("Mute all", "muteAll", () => audio.MuteAll, value => audio.MuteAll = value);
                AddToggle("Mute when unfocused", "muteUnfocused", () => audio.MuteWhenUnfocused, value => audio.MuteWhenUnfocused = value);
            }

            private void BuildTooltips(TooltipSettingsController tooltips)
            {
                AddToggle("Tooltips", "tooltipsEnabled", () => tooltips.TooltipsEnabled, value => tooltips.TooltipsEnabled = value);
                AddDropdown("Tooltip delay", "tooltipDelay", tooltips.DelayOptions,
                    () => tooltips.DelayIndex, value => tooltips.DelayIndex = value);
                AddToggle("First-time tips", "showTips", () => tooltips.ShowTips, value => tooltips.ShowTips = value);
                Button resetTips = AddButton(Root, "resetTipsButton", "Show all tips again", tooltips.ResetSeenTips);
                m_refresh.Add(() => resetTips.SetEnabled(tooltips.SeenTipCount > 0));
            }

            private void AddVolume(string label, string fieldName, AudioSettingsController audio, AudioBus bus)
            {
                AddSlider(label, fieldName, 0f, 100f, () => audio.GetVolume(bus), value => audio.SetVolume(bus, value));
            }

            private void AddDropdown(string label, string fieldName, string[] options, Func<int> read, Action<int> write)
            {
                var choices = new List<string>(options ?? Array.Empty<string>());
                var field = new DropdownField(label, choices, 0) { name = fieldName };
                Root.Add(field);
                field.SetEnabled(choices.Count > 0);
                Change(field, _ =>
                {
                    if (field.index >= 0)
                    {
                        write(field.index);
                    }
                });
                m_refresh.Add(() =>
                {
                    int index = read();
                    field.SetValueWithoutNotify(index >= 0 && index < choices.Count ? choices[index] : null);
                });
            }

            private void AddToggle(string label, string fieldName, Func<bool> read, Action<bool> write)
            {
                var field = new Toggle(label) { name = fieldName };
                Root.Add(field);
                Change(field, write);
                m_refresh.Add(() => field.SetValueWithoutNotify(read()));
            }

            private void AddSlider(string label, string fieldName, float low, float high, Func<float> read, Action<float> write)
            {
                var field = new Slider(label, low, high) { name = fieldName, showInputField = true };
                Root.Add(field);
                Change(field, write);
                m_refresh.Add(() => field.SetValueWithoutNotify(read()));
            }

            private void Refresh()
            {
                foreach (Action refresh in m_refresh)
                {
                    refresh();
                }
            }
        }
    }
}
