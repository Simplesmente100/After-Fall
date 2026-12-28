using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
#if AFTERFALL_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace Afterfall.World
{
    /// <summary>
    /// Android thermal guard & adaptive performance governor.
    /// Respects manual user presets unless Adaptive Mode is enabled, and displays an optional compact FPS badge.
    /// </summary>
    public sealed class MobilePerformanceManager : MonoBehaviour
    {
        private const string PrefAdaptive = "Afterfall.AdaptivePerformance";
        private const string PrefShowFps = "Afterfall.ShowFpsBadge";

        [SerializeField] private Text fpsBadgeText;
        private readonly PerformanceModel _model = new PerformanceModel(AdaptiveThermalTier.Medium, 30, 6f);
        private float _badgeTimer;

        public bool AdaptiveEnabled { get; private set; } = true;
        public bool ShowFpsBadge { get; private set; }
        public AdaptiveThermalTier CurrentTier => _model.CurrentTier;
        public float AverageFps => _model.AverageFps;

        public void Configure(Text badgeText)
        {
            fpsBadgeText = badgeText;
            ApplyBadgeVisibility();
        }

        private void Awake()
        {
            AdaptiveEnabled = PlayerPrefs.GetInt(PrefAdaptive, 1) == 1;
            ShowFpsBadge = PlayerPrefs.GetInt(PrefShowFps, 0) == 1;
            ServiceLocator.Register(this);
            ApplyBadgeVisibility();
        }

        public void SetAdaptiveEnabled(bool enabled)
        {
            AdaptiveEnabled = enabled;
            if (enabled) ApplyTier(_model.CurrentTier);
            PlayerPrefs.SetInt(PrefAdaptive, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetShowFpsBadge(bool show)
        {
            ShowFpsBadge = show;
            PlayerPrefs.SetInt(PrefShowFps, show ? 1 : 0);
            PlayerPrefs.Save();
            ApplyBadgeVisibility();
        }

        private void Update()
        {
            bool changed = _model.RecordFrame(Time.unscaledDeltaTime, out var nextTier);
            if (AdaptiveEnabled && changed)
            {
                ApplyTier(nextTier);
                EventBus.Publish(new PerformanceTierChangedEvent(nextTier, _model.AverageFps));
            }

            if (ShowFpsBadge && fpsBadgeText != null)
            {
                _badgeTimer += Time.unscaledDeltaTime;
                if (_badgeTimer >= 0.5f)
                {
                    _badgeTimer = 0f;
                    long memMb = System.GC.GetTotalMemory(false) / (1024 * 1024);
                    fpsBadgeText.text = $"{_model.AverageFps:0} FPS | {memMb} MB | {CurrentTier}";
                }
            }
        }

        private void ApplyBadgeVisibility()
        {
            if (fpsBadgeText != null) fpsBadgeText.gameObject.SetActive(ShowFpsBadge);
        }

        private static void ApplyTier(AdaptiveThermalTier tier)
        {
            switch (tier)
            {
                case AdaptiveThermalTier.BatterySaver:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 0.6f;
                    QualitySettings.shadowDistance = 15f;
                    SetShadowDistance(15f);
                    SetRenderScale(0.68f);
                    break;
                case AdaptiveThermalTier.Low:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 0.75f;
                    QualitySettings.shadowDistance = 22f;
                    SetShadowDistance(22f);
                    SetRenderScale(0.78f);
                    break;
                case AdaptiveThermalTier.Medium:
                    Application.targetFrameRate = 30;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowDistance = 40f;
                    SetShadowDistance(40f);
                    SetRenderScale(0.90f);
                    break;
                case AdaptiveThermalTier.High:
                    Application.targetFrameRate = 60;
                    QualitySettings.lodBias = 1.35f;
                    QualitySettings.shadowDistance = 65f;
                    SetShadowDistance(65f);
                    SetRenderScale(1.0f);
                    break;
            }
        }

        private static void SetShadowDistance(float distance)
        {
#if AFTERFALL_URP
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = distance;
            }
#endif
        }

        private static void SetRenderScale(float scale)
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
