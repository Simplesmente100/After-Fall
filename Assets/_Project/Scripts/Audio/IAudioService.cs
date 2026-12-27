using Afterfall.Core;

namespace Afterfall.Audio
{
    /// <summary>Stage 5 contract for procedural ambient weather, radiation Geiger, combat, building, and UI SFX.</summary>
    public interface IAudioService
    {
        AudioSettingsSnapshot Settings { get; }
        void PlaySfx(string clipId, float volume = 1f);
        void SetMasterVolume(float volume);
        void SetSfxVolume(float volume);
        void SetAmbientVolume(float volume);
        void SetMuted(bool muted);
    }
}
