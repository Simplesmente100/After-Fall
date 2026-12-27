namespace Afterfall.Audio
{
    /// <summary>Stage 2/5 contract for ambient weather, footsteps, radiation geiger, and UI SFX.</summary>
    public interface IAudioService
    {
        void PlaySfx(string clipId, float volume = 1f);
        void SetMasterVolume(float volume);
    }
}
