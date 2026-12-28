using UnityEngine;
using UnityEngine.UI;
using Afterfall.Audio;
using Afterfall.Core;
using Afterfall.World;
#if AFTERFALL_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace Afterfall.UI
{
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Mobile Android Settings panel: Graphics Presets (Low / Medium / High), Procedural Audio Volume/Mute,
    /// Adaptive Thermal Guard toggle, and optional FPS/Memory overlay badge.
    /// </summary>
    public sealed class GraphicsSettingsUI : MonoBehaviour
    {
        private const string PrefKey = "Afterfall.GraphicsPreset";

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text activePresetLabel;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Button muteAudioButton;
        [SerializeField] private Button adaptivePerfButton;
        [SerializeField] private Button fpsBadgeButton;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Medium;

        public void Configure(GameObject root, Text label)
        {
            panelRoot = root;
            activePresetLabel = label;
        }

        public void ConfigureStage5Controls(Slider masterSlider, Button muteBtn, Button adaptiveBtn, Button fpsBtn)
        {
            masterVolumeSlider = masterSlider;
            muteAudioButton = muteBtn;
            adaptivePerfButton = adaptiveBtn;
            fpsBadgeButton = fpsBtn;
        }

        private void Awake()
        {
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (ServiceLocator.TryGet<IAudioService>(out var audio)) audio.SetMasterVolume(v);
                });
            }
            if (muteAudioButton != null)
            {
                muteAudioButton.onClick.AddListener(() =>
                {
                    if (ServiceLocator.TryGet<IAudioService>(out var audio))
                    {
                        audio.SetMuted(!audio.Settings.IsMuted);
                        RefreshAudioPerfLabels();
                    }
                });
            }
            if (adaptivePerfButton != null)
            {
                adaptivePerfButton.onClick.AddListener(() =>
                {
                    if (ServiceLocator.TryGet<MobilePerformanceManager>(out var perf))
                    {
                        perf.SetAdaptiveEnabled(!perf.AdaptiveEnabled);
                        RefreshAudioPerfLabels();
                    }
                });
            }
            if (fpsBadgeButton != null)
            {
                fpsBadgeButton.onClick.AddListener(() =>
                {
                    if (ServiceLocator.TryGet<MobilePerformanceManager>(out var perf))
                    {
                        perf.SetShowFpsBadge(!perf.ShowFpsBadge);
                        RefreshAudioPerfLabels();
                    }
                });
            }
        }

        private void Start()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, (int)GraphicsPreset.Medium);
            ApplyPreset((GraphicsPreset)Mathf.Clamp(saved, 0, 2));
            if (masterVolumeSlider != null && ServiceLocator.TryGet<IAudioService>(out var audio))
                masterVolumeSlider.SetValueWithoutNotify(audio.Settings.MasterVolume);
            RefreshAudioPerfLabels();
        }

        public void TogglePanel()
        {
            if (panelRoot == null) return;
            panelRoot.SetActive(!panelRoot.activeSelf);
            if (panelRoot.activeSelf) RefreshAudioPerfLabels();
        }

        public void SetLow() => SelectManualPreset(GraphicsPreset.Low);
        public void SetMedium() => SelectManualPreset(GraphicsPreset.Medium);
        public void SetHigh() => SelectManualPreset(GraphicsPreset.High);

        // A preset chosen by the player must not be overridden by adaptive mode.
        private void SelectManualPreset(GraphicsPreset preset)
        {
            if (ServiceLocator.TryGet<MobilePerformanceManager>(out var perf)) perf.SetAdaptiveEnabled(false);
            ApplyPreset(preset);
            RefreshAudioPerfLabels();
        }

        public void ApplyPreset(GraphicsPreset preset)
        {
            CurrentPreset = preset;
            PlayerPrefs.SetInt(PrefKey, (int)preset);
            PlayerPrefs.Save();

            switch (preset)
            {
                case GraphicsPreset.Low:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.shadowDistance = 20f;
                    SetUrpShadowDistance(20f);
                    SetUrpRenderScale(0.75f);
                    break;
                case GraphicsPreset.Medium:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowDistance = 40f;
                    SetUrpShadowDistance(40f);
                    SetUrpRenderScale(0.90f);
                    break;
                case GraphicsPreset.High:
                    Application.targetFrameRate = 60;
                    QualitySettings.lodBias = 1.4f;
                    QualitySettings.shadowDistance = 70f;
                    SetUrpShadowDistance(70f);
                    SetUrpRenderScale(1.0f);
                    break;
            }

            if (activePresetLabel != null)
            {
                string pt = preset switch
                {
                    GraphicsPreset.Low => "Baixo (30 FPS / Escala 75%)",
                    GraphicsPreset.Medium => "Médio (30 FPS / Escala 90%)",
                    GraphicsPreset.High => "Alto (60 FPS / Escala 100%)",
                    _ => "Médio"
                };
                activePresetLabel.text = $"Perfil Gráfico Atual: {pt}";
            }
        }

        private void RefreshAudioPerfLabels()
        {
            if (muteAudioButton != null && ServiceLocator.TryGet<IAudioService>(out var audio))
            {
                var txt = muteAudioButton.GetComponentInChildren<Text>();
                if (txt != null) txt.text = audio.Settings.IsMuted ? "ÁUDIO: MUDO" : "ÁUDIO: ATIVO";
            }
            if (adaptivePerfButton != null && ServiceLocator.TryGet<MobilePerformanceManager>(out var perf))
            {
                var txt = adaptivePerfButton.GetComponentInChildren<Text>();
                if (txt != null) txt.text = perf.AdaptiveEnabled ? "ADAPTATIVO: ON" : "ADAPTATIVO: OFF";
            }
            if (fpsBadgeButton != null && ServiceLocator.TryGet<MobilePerformanceManager>(out var perf2))
            {
                var txt = fpsBadgeButton.GetComponentInChildren<Text>();
                if (txt != null) txt.text = perf2.ShowFpsBadge ? "FPS HUD: ON" : "FPS HUD: OFF";
            }
        }

        private static void SetUrpShadowDistance(float distance)
        {
#if AFTERFALL_URP
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = distance;
            }
#endif
        }

        private static void SetUrpRenderScale(float scale)
        {
#if AFTERFALL_URP
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = scale;
            }
#endif
        }
    }
}
