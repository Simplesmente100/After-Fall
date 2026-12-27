using UnityEngine;
using UnityEngine.UI;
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
    /// Mobile Android graphics profile selector (Low / Medium / High) targeting 30-60 FPS on mid-range & flagship phones.
    /// </summary>
    public sealed class GraphicsSettingsUI : MonoBehaviour
    {
        private const string PrefKey = "Afterfall.GraphicsPreset";

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text activePresetLabel;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Medium;

        public void Configure(GameObject root, Text label)
        {
            panelRoot = root;
            activePresetLabel = label;
        }

        private void Start()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, (int)GraphicsPreset.Medium);
            ApplyPreset((GraphicsPreset)Mathf.Clamp(saved, 0, 2));
        }

        public void TogglePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(!panelRoot.activeSelf);
        }

        public void SetLow() => ApplyPreset(GraphicsPreset.Low);
        public void SetMedium() => ApplyPreset(GraphicsPreset.Medium);
        public void SetHigh() => ApplyPreset(GraphicsPreset.High);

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
                    SetUrpRenderScale(0.75f);
                    break;
                case GraphicsPreset.Medium:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowDistance = 40f;
                    SetUrpRenderScale(0.90f);
                    break;
                case GraphicsPreset.High:
                    Application.targetFrameRate = 60;
                    QualitySettings.lodBias = 1.4f;
                    QualitySettings.shadowDistance = 70f;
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
