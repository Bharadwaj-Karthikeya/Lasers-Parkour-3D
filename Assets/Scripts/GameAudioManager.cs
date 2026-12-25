using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central audio controller with clearly named AudioClip slots for external audio assets,
/// plus gentle synthesized fallback clips when slots are unassigned.
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("Fallback")]
    [SerializeField] private bool useSynthesizedFallbackIfMissing = true;

    [Header("Music & Ambience")]
    [SerializeField] private AudioClip mainMenuMusic;
    [SerializeField] private AudioClip gameplayMusic;
    [SerializeField] private AudioClip labAmbienceLoop;

    [Header("Player SFX")]
    [SerializeField] private AudioClip footstepSfx;
    [SerializeField] private AudioClip jumpSfx;
    [SerializeField] private AudioClip landSfx;

    [Header("Optical & Puzzle SFX")]
    [SerializeField] private AudioClip pickupComponentSfx;
    [SerializeField] private AudioClip placeComponentSfx;
    [SerializeField] private AudioClip rotateComponentSfx;
    [SerializeField] private AudioClip prismSplitSfx;
    [SerializeField] private AudioClip portalTeleportSfx;
    [SerializeField] private AudioClip laserHumLoop;

    [Header("Target & Progression SFX")]
    [SerializeField] private AudioClip plantChargingLoop;
    [SerializeField] private AudioClip plantActivatedSfx;
    [SerializeField] private AudioClip levelCompleteSfx;

    [Header("Hazard & UI SFX")]
    [SerializeField] private AudioClip uvRadiationLoop;
    [SerializeField] private AudioClip xrRadiationLoop;
    [SerializeField] private AudioClip radiationDeathSfx;
    [SerializeField] private AudioClip uiClickSfx;
    [SerializeField] private AudioClip uiHoverSfx;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.30f;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.22f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.70f;

    private AudioSource musicSource;
    private AudioSource ambienceSource;
    private AudioSource sfxSource;
    private AudioSource chargingSource;
    private AudioSource hazardSource;

    private readonly Dictionary<string, AudioClip> fallbackClips = new Dictionary<string, AudioClip>();
    private RadiationType activeHazardLoopType = RadiationType.None;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupAudioSources();
        BuildFallbackClips();
    }

    public static GameAudioManager EnsureExists()
    {
        if (Instance != null)
            return Instance;

        GameAudioManager existing = FindFirstObjectByType<GameAudioManager>();
        if (existing != null)
            return existing;

        GameObject prefab = Resources.Load<GameObject>("GameAudioManager");
        if (prefab != null)
        {
            GameObject go = Instantiate(prefab);
            return go.GetComponent<GameAudioManager>();
        }

        GameObject created = new GameObject("GameAudioManager");
        return created.AddComponent<GameAudioManager>();
    }

    private void SetupAudioSources()
    {
        musicSource = CreateChildSource("MusicSource", true, musicVolume);
        ambienceSource = CreateChildSource("AmbienceSource", true, ambienceVolume);
        sfxSource = CreateChildSource("SfxSource", false, sfxVolume);
        chargingSource = CreateChildSource("ChargingSource", true, 0.35f);
        hazardSource = CreateChildSource("HazardSource", true, 0.55f);
    }

    private AudioSource CreateChildSource(string childName, bool loop, float volume)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(transform);
        AudioSource src = child.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.volume = volume;
        return src;
    }

    private void BuildFallbackClips()
    {
        fallbackClips["pickup"] = CreateSweepClip("SynthPickup", 0.11f, 680f, 1140f, 0.35f);
        fallbackClips["place"] = CreateSweepClip("SynthPlace", 0.10f, 420f, 240f, 0.35f);
        fallbackClips["rotate"] = CreateSweepClip("SynthRotate", 0.06f, 520f, 640f, 0.22f);
        fallbackClips["jump"] = CreateSweepClip("SynthJump", 0.14f, 220f, 420f, 0.25f);
        fallbackClips["land"] = CreateSweepClip("SynthLand", 0.09f, 160f, 75f, 0.28f);
        fallbackClips["step"] = CreateNoiseBurstClip("SynthStep", 0.055f, 0.14f);
        fallbackClips["click"] = CreateNoiseBurstClip("SynthClick", 0.03f, 0.25f);
        fallbackClips["plantOn"] = CreateTriadClip("SynthPlantOn", new float[] { 440f, 554.37f, 659.25f }, 0.10f, 0.28f);
        fallbackClips["levelComplete"] = CreateTriadClip("SynthComplete", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.35f);
        fallbackClips["death"] = CreateSweepClip("SynthDeath", 0.45f, 380f, 75f, 0.45f);
        fallbackClips["chargeLoop"] = CreateHumClip("SynthChargeLoop", 1.2f, 220f, 330f, 0.18f);
        fallbackClips["uvLoop"] = CreatePulseClip("SynthUVLoop", 0.5f, 520f, 8f, 0.28f);
        fallbackClips["xrLoop"] = CreatePulseClip("SynthXRLoop", 0.4f, 880f, 16f, 0.35f);
        fallbackClips["ambience"] = CreateBrownNoiseClip("SynthAmbience", 4.0f, 0.10f);
    }

    public void PlayMenuMusic()
    {
        PlayMusicClip(mainMenuMusic);
        StopAmbience();
        StopAllGameplayLoops();
    }

    public void PlayGameplayMusic()
    {
        PlayMusicClip(gameplayMusic);
        AudioClip amb = Resolve(labAmbienceLoop, "ambience");
        if (amb != null && ambienceSource.clip != amb)
        {
            ambienceSource.clip = amb;
            ambienceSource.volume = ambienceVolume;
            ambienceSource.Play();
        }
        else if (amb != null && !ambienceSource.isPlaying)
        {
            ambienceSource.Play();
        }
    }

    private void PlayMusicClip(AudioClip clip)
    {
        if (clip == null)
        {
            musicSource.Stop();
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying)
            return;

        musicSource.clip = clip;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void StopAmbience()
    {
        if (ambienceSource != null && ambienceSource.isPlaying)
            ambienceSource.Stop();
    }

    public void StopAllGameplayLoops()
    {
        SetPlantCharging(false);
        SetRadiationLoop(RadiationType.None);
    }

    public void PlayPickup() => PlayOneShot(Resolve(pickupComponentSfx, "pickup"), 0.85f, 0.06f);
    public void PlayPlace() => PlayOneShot(Resolve(placeComponentSfx, "place"), 0.85f, 0.05f);
    public void PlayRotate() => PlayOneShot(Resolve(rotateComponentSfx, "rotate"), 0.65f, 0.06f);
    public void PlayPrismSplit() => PlayOneShot(Resolve(prismSplitSfx, "plantOn"), 0.45f, 0.03f);
    public void PlayPortalTeleport() => PlayOneShot(Resolve(portalTeleportSfx, "pickup"), 0.5f, 0.05f);
    public void PlayJump() => PlayOneShot(Resolve(jumpSfx, "jump"), 0.65f, 0.06f);
    public void PlayLand() => PlayOneShot(Resolve(landSfx, "land"), 0.6f, 0.06f);
    public void PlayFootstep() => PlayOneShot(Resolve(footstepSfx, "step"), 0.4f, 0.1f);
    public void PlayPlantActivated() => PlayOneShot(Resolve(plantActivatedSfx, "plantOn"), 0.85f, 0f);
    public void PlayLevelComplete() => PlayOneShot(Resolve(levelCompleteSfx, "levelComplete"), 0.95f, 0f);
    public void PlayRadiationDeath() => PlayOneShot(Resolve(radiationDeathSfx, "death"), 0.95f, 0f);
    public void PlayUIClick() => PlayOneShot(Resolve(uiClickSfx, "click"), 0.85f, 0.04f);
    public void PlayUIHover() => PlayOneShot(uiHoverSfx, 0.5f, 0.04f);

    public void SetPlantCharging(bool active)
    {
        if (chargingSource == null) return;
        if (active)
        {
            AudioClip clip = Resolve(plantChargingLoop, "chargeLoop");
            if (clip != null && !chargingSource.isPlaying)
            {
                chargingSource.clip = clip;
                chargingSource.Play();
            }
        }
        else if (chargingSource.isPlaying)
        {
            chargingSource.Stop();
        }
    }

    public void SetRadiationLoop(RadiationType type)
    {
        if (hazardSource == null) return;
        if (type == activeHazardLoopType && (type == RadiationType.None || hazardSource.isPlaying))
            return;

        activeHazardLoopType = type;

        if (type == RadiationType.None)
        {
            hazardSource.Stop();
            return;
        }

        AudioClip clip = type == RadiationType.XR
            ? Resolve(xrRadiationLoop, "xrLoop")
            : Resolve(uvRadiationLoop, "uvLoop");

        if (clip != null)
        {
            hazardSource.clip = clip;
            hazardSource.Play();
        }
    }

    private AudioClip Resolve(AudioClip assigned, string fallbackKey)
    {
        if (assigned != null)
            return assigned;

        if (useSynthesizedFallbackIfMissing && fallbackClips.TryGetValue(fallbackKey, out AudioClip synth))
            return synth;

        return null;
    }

    private void PlayOneShot(AudioClip clip, float scale, float pitchJitter)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.pitch = pitchJitter > 0f ? Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
        sfxSource.PlayOneShot(clip, sfxVolume * scale);
    }

    private static AudioClip CreateSweepClip(string name, float duration, float startHz, float endHz, float amp)
    {
        const int sr = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        float phase = 0f;
        int fade = Mathf.Min(samples / 4, Mathf.RoundToInt(sr * 0.005f));

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float hz = Mathf.Lerp(startHz, endHz, t);
            phase += 2f * Mathf.PI * hz / sr;
            float env = 1f - t * 0.65f;
            if (i < fade) env *= (float)i / fade;
            if (i > samples - fade) env *= (float)(samples - i) / fade;
            data[i] = Mathf.Sin(phase) * amp * env;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateTriadClip(string name, float[] freqs, float noteDur, float amp)
    {
        const int sr = 22050;
        int noteSamples = Mathf.RoundToInt(sr * noteDur);
        int total = noteSamples * freqs.Length;
        float[] data = new float[total];
        int fade = Mathf.RoundToInt(sr * 0.006f);

        for (int n = 0; n < freqs.Length; n++)
        {
            float hz = freqs[n];
            int offset = n * noteSamples;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / noteSamples;
                float env = 1f - t * 0.45f;
                if (i < fade) env *= (float)i / fade;
                if (i > noteSamples - fade) env *= (float)(noteSamples - i) / fade;
                float s = Mathf.Sin(2f * Mathf.PI * hz * i / sr);
                data[offset + i] = s * amp * env;
            }
        }

        AudioClip clip = AudioClip.Create(name, total, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateNoiseBurstClip(string name, float duration, float amp)
    {
        const int sr = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        float prev = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float white = (i * 1103515245 + 12345 & 0x7fff) / 16384f - 1f;
            prev = Mathf.Lerp(prev, white, 0.35f);
            float env = 1f - t;
            data[i] = prev * amp * env;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateHumClip(string name, float duration, float hzA, float hzB, float amp)
    {
        const int sr = 22050;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / sr;
            float s = Mathf.Sin(2f * Mathf.PI * hzA * time) * 0.6f + Mathf.Sin(2f * Mathf.PI * hzB * time) * 0.4f;
            data[i] = s * amp;
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreatePulseClip(string name, float duration, float hz, float pulseRate, float amp)
    {
        const int sr = 22050;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / sr;
            float gate = (Mathf.Sin(2f * Mathf.PI * pulseRate * time) > 0.25f) ? 1f : 0.08f;
            float s = Mathf.Sin(2f * Mathf.PI * hz * time);
            data[i] = s * gate * amp;
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateBrownNoiseClip(string name, float duration, float amp)
    {
        const int sr = 22050;
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        float brown = 0f;
        uint seed = 42u;
        for (int i = 0; i < samples; i++)
        {
            seed = seed * 1664525u + 1013904223u;
            float white = ((seed >> 16) / 32768f) - 1f;
            brown = Mathf.Clamp((brown + white * 0.04f) * 0.995f, -1f, 1f);
            float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * i / samples);
            data[i] = brown * amp * swell;
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
