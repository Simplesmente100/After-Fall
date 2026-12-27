using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum AdaptiveThermalTier
    {
        BatterySaver = 0,
        Low = 1,
        Medium = 2,
        High = 3
    }

    /// <summary>
    /// Pure C# rolling FPS & thermal guard evaluator with hysteresis to prevent rapid quality oscillation on Android.
    /// </summary>
    public sealed class PerformanceModel
    {
        private readonly Queue<float> _frameTimes = new Queue<float>();
        private readonly int _windowSize;
        private float _sumFrameTime;
        private float _timeSinceLastTierChange;

        public AdaptiveThermalTier CurrentTier { get; private set; }
        public float CooldownSeconds { get; }
        public float AverageFps => _frameTimes.Count > 0 && _sumFrameTime > 0.0001f
            ? _frameTimes.Count / _sumFrameTime
            : 60f;

        public PerformanceModel(AdaptiveThermalTier initialTier = AdaptiveThermalTier.Medium, int windowSize = 30, float cooldownSeconds = 6f)
        {
            CurrentTier = initialTier;
            _windowSize = Math.Max(5, windowSize);
            CooldownSeconds = Math.Max(1f, cooldownSeconds);
        }

        public bool RecordFrame(float deltaTimeSeconds, out AdaptiveThermalTier newTier)
        {
            float clamped = deltaTimeSeconds < 0.001f ? 0.001f : (deltaTimeSeconds > 0.5f ? 0.5f : deltaTimeSeconds);
            _frameTimes.Enqueue(clamped);
            _sumFrameTime += clamped;

            while (_frameTimes.Count > _windowSize)
            {
                _sumFrameTime -= _frameTimes.Dequeue();
            }

            _timeSinceLastTierChange += clamped;
            newTier = CurrentTier;

            if (_frameTimes.Count < _windowSize || _timeSinceLastTierChange < CooldownSeconds)
                return false;

            float fps = AverageFps;

            // Step down quickly if sustained FPS drops below 24 FPS
            if (fps < 24f && CurrentTier > AdaptiveThermalTier.BatterySaver)
            {
                CurrentTier = (AdaptiveThermalTier)((int)CurrentTier - 1);
                _timeSinceLastTierChange = 0f;
                newTier = CurrentTier;
                return true;
            }

            // Step up conservatively only when sustained FPS has ample headroom (>= 52 FPS)
            if (fps >= 52f && CurrentTier < AdaptiveThermalTier.High)
            {
                CurrentTier = (AdaptiveThermalTier)((int)CurrentTier + 1);
                _timeSinceLastTierChange = 0f;
                newTier = CurrentTier;
                return true;
            }

            return false;
        }
    }
}
