using System;

namespace Afterfall.Core
{
    public enum AudioChannel
    {
        Master = 0,
        Sfx = 1,
        Ambient = 2
    }

    [Serializable]
    public sealed class AudioSettingsSnapshot
    {
        public float MasterVolume = 0.85f;
        public float SfxVolume = 0.90f;
        public float AmbientVolume = 0.65f;
        public bool IsMuted;

        public float ResolveEffectiveVolume(AudioChannel channel)
        {
            if (IsMuted) return 0f;
            float m = Clamp01(MasterVolume);
            return channel switch
            {
                AudioChannel.Sfx => m * Clamp01(SfxVolume),
                AudioChannel.Ambient => m * Clamp01(AmbientVolume),
                _ => m
            };
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
