using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Audio
{
    /// <summary>
    /// Zero-dependency procedural audio engine using AudioClip.Create so AFTERFALL ships with rich,
    /// responsive sound (wind/rain bed, Geiger counter, harvest, build snap, combat, UI, alerts) with zero missing assets.
    /// </summary>
    public sealed class ProceduralAudioService : MonoBehaviour, IAudioService
    {
        private const string PrefMaster = "Afterfall.Audio.Master";
        private const string PrefSfx = "Afterfall.Audio.Sfx";
        private const string PrefAmbient = "Afterfall.Audio.Ambient";
        private const string PrefMuted = "Afterfall.Audio.Muted";

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private float _radiationIntensity;
        private float _geigerTimer;

        public AudioSettingsSnapshot Settings { get; } = new AudioSettingsSnapshot();

        private void Awake()
        {
            LoadPrefs();

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            SynthesizeAllClips();
            StartAmbientBed();
            ApplyVolumes();

            ServiceLocator.Register<IAudioService>(this);
            ServiceLocator.Register(this);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Subscribe<StructurePlacedEvent>(OnStructurePlaced);
            EventBus.Subscribe<CombatHitEvent>(OnCombatHit);
            EventBus.Subscribe<WorldEventTriggeredEvent>(OnWorldEvent);
            EventBus.Subscribe<RadiationZoneChangedEvent>(OnRadiationChanged);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<CosmeticEquippedEvent>(OnCosmeticEquipped);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Unsubscribe<StructurePlacedEvent>(OnStructurePlaced);
            EventBus.Unsubscribe<CombatHitEvent>(OnCombatHit);
            EventBus.Unsubscribe<WorldEventTriggeredEvent>(OnWorldEvent);
            EventBus.Unsubscribe<RadiationZoneChangedEvent>(OnRadiationChanged);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<CosmeticEquippedEvent>(OnCosmeticEquipped);
        }

        private void OnDestroy()
        {
            foreach (var kv in _clips)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _clips.Clear();
        }

        private void Update()
        {
            if (_radiationIntensity <= 0.05f || Settings.IsMuted) return;

            _geigerTimer -= Time.deltaTime;
            if (_geigerTimer <= 0f)
            {
                PlaySfx("geiger", 0.55f);
                float rate = Mathf.Clamp(_radiationIntensity * 1.4f, 1.5f, 14f);
                _geigerTimer = (1f / rate) * Random.Range(0.6f, 1.4f);
            }
        }

        public void PlaySfx(string clipId, float volume = 1f)
        {
            if (_sfxSource == null || string.IsNullOrEmpty(clipId)) return;
            float eff = Settings.ResolveEffectiveVolume(AudioChannel.Sfx) * Mathf.Clamp01(volume);
            if (eff <= 0.001f) return;

            if (_clips.TryGetValue(clipId, out var clip) && clip != null)
            {
                _sfxSource.PlayOneShot(clip, eff);
            }
        }

        public void SetMasterVolume(float volume)
        {
            Settings.MasterVolume = Mathf.Clamp01(volume);
            SavePrefs();
            ApplyVolumes();
        }

        public void SetSfxVolume(float volume)
        {
            Settings.SfxVolume = Mathf.Clamp01(volume);
            SavePrefs();
            ApplyVolumes();
        }

        public void SetAmbientVolume(float volume)
        {
            Settings.AmbientVolume = Mathf.Clamp01(volume);
            SavePrefs();
            ApplyVolumes();
        }

        public void SetMuted(bool muted)
        {
            Settings.IsMuted = muted;
            SavePrefs();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_ambientSource != null)
                _ambientSource.volume = Settings.ResolveEffectiveVolume(AudioChannel.Ambient) * 0.35f;
        }

        private void StartAmbientBed()
        {
            if (_ambientSource != null && _clips.TryGetValue("wind_ambient", out var wind))
            {
                _ambientSource.clip = wind;
                _ambientSource.Play();
            }
        }

        private void LoadPrefs()
        {
            Settings.MasterVolume = PlayerPrefs.GetFloat(PrefMaster, 0.85f);
            Settings.SfxVolume = PlayerPrefs.GetFloat(PrefSfx, 0.90f);
            Settings.AmbientVolume = PlayerPrefs.GetFloat(PrefAmbient, 0.65f);
            Settings.IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        }

        private void SavePrefs()
        {
            PlayerPrefs.SetFloat(PrefMaster, Settings.MasterVolume);
            PlayerPrefs.SetFloat(PrefSfx, Settings.SfxVolume);
            PlayerPrefs.SetFloat(PrefAmbient, Settings.AmbientVolume);
            PlayerPrefs.SetInt(PrefMuted, Settings.IsMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnItemCollected(ItemCollectedEvent evt) => PlaySfx("harvest", 0.7f);
        private void OnStructurePlaced(StructurePlacedEvent evt) => PlaySfx("build", 0.85f);
        private void OnCombatHit(CombatHitEvent evt) => PlaySfx("hit", 0.9f);
        private void OnWorldEvent(WorldEventTriggeredEvent evt) => PlaySfx("alert", 0.95f);
        private void OnRadiationChanged(RadiationZoneChangedEvent evt) => _radiationIntensity = evt.InZone ? evt.IntensityPerSecond : 0f;
        private void OnPlayerDied(PlayerDiedEvent evt) => PlaySfx("death", 1.0f);
        private void OnCosmeticEquipped(CosmeticEquippedEvent evt) => PlaySfx("ui_click", 0.75f);

        private void SynthesizeAllClips()
        {
            _clips["wind_ambient"] = CreateFilteredNoiseClip("wind_ambient", 2.5f, 0.08f);
            _clips["geiger"] = CreateToneClip("geiger", 0.018f, 3200f, 0.9f, decay: 18f);
            _clips["harvest"] = CreateToneClip("harvest", 0.09f, 220f, 0.7f, decay: 10f);
            _clips["build"] = CreateToneClip("build", 0.14f, 160f, 0.8f, decay: 8f);
            _clips["hit"] = CreateToneClip("hit", 0.11f, 130f, 0.85f, decay: 11f);
            _clips["ui_click"] = CreateToneClip("ui_click", 0.045f, 680f, 0.55f, decay: 16f);
            _clips["alert"] = CreateToneClip("alert", 0.35f, 520f, 0.75f, decay: 3.5f);
            _clips["death"] = CreateToneClip("death", 0.60f, 110f, 0.85f, decay: 2.5f);
        }

        private static AudioClip CreateToneClip(string name, float durationSec, float freqHz, float amp, float decay)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(durationSec * sampleRate));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-decay * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * freqHz * t) * amp * env;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFilteredNoiseClip(string name, float durationSec, float smoothing)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(durationSec * sampleRate));
            float[] data = new float[samples];
            var rng = new System.Random(1337);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev + smoothing * (raw - prev);
                // Smooth loop fade at edges
                float fade = 1f;
                if (i < 512) fade = i / 512f;
                else if (i > samples - 512) fade = (samples - i) / 512f;
                data[i] = prev * 0.45f * fade;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
