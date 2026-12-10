using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>Owns music, ambience, and reusable one-shot gameplay sound sources.</summary>
[DisallowMultipleComponent]
public sealed class AudioManager : MonoBehaviour
{
    private const string MusicVolumePreferenceKey = "DontStare.MusicVolume";
    private const string EffectsVolumePreferenceKey = "DontStare.EffectsVolume";

    public enum FootstepSurface { Stone, Metal, Wood }

    [Header("Volumes")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.8f;
    [SerializeField, Range(0f, 0.2f)] private float radioStaticVolume = 0.025f;

    [Header("Optional Audio Mixer Groups")]
    [SerializeField] private AudioMixerGroup musicMixerGroup;
    [SerializeField] private AudioMixerGroup ambienceMixerGroup;
    [SerializeField] private AudioMixerGroup effectsMixerGroup;
    [SerializeField] private AudioMixerGroup worldMixerGroup;

    [Header("3D Sound Occlusion")]
    [SerializeField] private LayerMask worldAudioOcclusionMask = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.05f)] private float occlusionCheckInterval = 0.2f;
    [SerializeField, Range(500f, 5000f)] private float occludedLowPassFrequency = 1350f;

    [Header("Music and Ambience")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip ambientLoop;
    [SerializeField] private AudioClip[] alternateAmbienceLoops;
    [SerializeField, Min(15f)] private float minimumAmbienceChangeDelay = 75f;
    [SerializeField, Min(15f)] private float maximumAmbienceChangeDelay = 130f;
    [SerializeField, Min(0.5f)] private float ambienceCrossfadeSeconds = 6f;

    [Header("Gameplay Sounds")]
    [SerializeField] private AudioClip playerFootstep;
    [SerializeField] private FootstepAudioSet[] footstepAudioSets;
    [SerializeField] private AudioClip monsterDetectionScreech;
    [SerializeField] private AudioClip medusaDetectionScreech;
    [SerializeField] private AudioClip shyGhostDetectionScreech;
    [SerializeField] private AudioClip attentionSeekerDetectionScreech;
    [SerializeField] private AudioClip weepingAngelDetectionScreech;
    [SerializeField] private AudioClip medusaEncounter;
    [SerializeField] private AudioClip ghostEncounter;
    [SerializeField] private AudioClip attentionSeekerActivation;
    [SerializeField] private AudioClip weepingAngelMovement;
    [SerializeField] private AudioClip flashlightToggle;
    [SerializeField] private AudioClip progressReset;
    [SerializeField] private AudioClip levelComplete;
    [SerializeField] private AudioClip radioStatic;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource effectsSource;
    [SerializeField] private AudioSource angelMovementSource;
    [SerializeField] private AudioSource radioStaticSource;

    private AudioClip generatedRadioStatic;
    private AudioClip generatedFlashlightToggle;
    private AudioClip generatedEmergencyFlash;
    private AudioClip generatedCameraProximityCue;
    private AudioSource secondaryAmbienceSource;
    private AudioSource[] worldFootstepSources;
    private readonly List<AudioSource> spatialSources = new List<AudioSource>(12);
    private AudioListener audioListener;
    private int nextWorldFootstepSource;
    private float nextOcclusionCheckTime;
    private float primaryAmbienceGain = 1f;
    private float secondaryAmbienceGain;
    private float ambienceDucking = 1f;
    private bool audioPreferencesDirty;
    private float audioPreferencesSaveAt;

    public static AudioManager Instance { get; private set; }
    public float MusicVolume => musicVolume;
    public float EffectsVolume => effectsVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePreferenceKey, musicVolume));
        effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsVolumePreferenceKey, effectsVolume));
        EnsureAudioSources();
        audioListener = FindFirstObjectByType<AudioListener>();
        ApplyVolumes();
    }

    private void Start()
    {
        if (audioListener == null) audioListener = FindFirstObjectByType<AudioListener>();
        StartLoop(musicSource, backgroundMusic, musicVolume);
        StartLoop(ambienceSource, ambientLoop, effectsVolume);
        if (alternateAmbienceLoops != null && alternateAmbienceLoops.Length > 0)
        {
            StartCoroutine(AmbiencePlaylist());
        }
        StartCoroutine(DistantFootstepEvents());
        StartCoroutine(AmbienceSilenceEvents());
        StartRadioStatic();
        if (angelMovementSource != null)
        {
            angelMovementSource.clip = weepingAngelMovement;
            angelMovementSource.volume = effectsVolume;
            angelMovementSource.Stop();
        }
    }

    private void Update()
    {
        if (audioPreferencesDirty && Time.unscaledTime >= audioPreferencesSaveAt)
        {
            PlayerPrefs.Save();
            audioPreferencesDirty = false;
        }

        if (Time.unscaledTime < nextOcclusionCheckTime) return;
        nextOcclusionCheckTime = Time.unscaledTime + occlusionCheckInterval;
        UpdateSpatialAudioOcclusion();
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicVolumePreferenceKey, musicVolume);
        MarkAudioPreferencesDirty();
        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }
    }

    public void SetEffectsVolume(float volume)
    {
        effectsVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(EffectsVolumePreferenceKey, effectsVolume);
        MarkAudioPreferencesDirty();
        if (effectsSource != null)
        {
            effectsSource.volume = 1f;
        }

        if (angelMovementSource != null)
        {
            angelMovementSource.volume = effectsVolume;
        }

        for (int i = 0; i < spatialSources.Count; i++)
        {
            AudioSource source = spatialSources[i];
            if (source != null && source.loop && source.clip == weepingAngelMovement)
            {
                source.volume = effectsVolume * 0.42f;
            }
        }

        if (radioStaticSource != null)
        {
            radioStaticSource.volume = radioStaticVolume * effectsVolume;
        }

        if (ambienceSource != null) ambienceSource.volume = effectsVolume * primaryAmbienceGain * ambienceDucking;
        if (secondaryAmbienceSource != null) secondaryAmbienceSource.volume = effectsVolume * secondaryAmbienceGain * ambienceDucking;
    }

    private void MarkAudioPreferencesDirty()
    {
        audioPreferencesDirty = true;
        audioPreferencesSaveAt = Time.unscaledTime + 0.75f;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveAudioPreferences();
    }

    private void OnApplicationQuit()
    {
        SaveAudioPreferences();
    }

    private void SaveAudioPreferences()
    {
        if (!audioPreferencesDirty) return;
        PlayerPrefs.Save();
        audioPreferencesDirty = false;
    }

    public void PlayFootstep() => PlayOneShot(playerFootstep);

    /// <summary>Plays a randomized player step matched to the floor and movement style.</summary>
    public void PlayPlayerFootstep(FootstepSurface surface, bool running, bool crouching)
    {
        AudioClip clip = FindFootstepClip(surface, running);
        if (clip == null) clip = playerFootstep;
        if (effectsSource == null || clip == null) return;

        float movementVolume = crouching ? 0.18f : running ? 0.9f : 0.58f;
        effectsSource.PlayOneShot(clip, effectsVolume * movementVolume);
    }

    /// <summary>Plays a monster step from its world position with distance rolloff.</summary>
    public void PlayMonsterFootstep(Vector3 position, Monster monster, bool chasing)
    {
        FootstepSurface surface = monster is WeepingAngel || monster is AttentionSeeker
            ? FootstepSurface.Metal
            : FootstepSurface.Stone;
        AudioClip clip = FindFootstepClip(surface, chasing);
        if (clip == null) clip = playerFootstep;
        PlayWorldFootstep(position, clip, chasing ? 0.8f : 0.48f,
            monster != null ? monster.GetInstanceID() : 0);
    }

    /// <summary>Plays an optional detection cue once when a monster enters pursuit.</summary>
    public void PlayMonsterDetection(Vector3 position, Monster monster)
    {
        AudioClip detectionClip = GetMonsterDetectionClip(monster);
        if (detectionClip == null) return;
        PlaySpatialOneShot(position, detectionClip, 0.95f);
    }

    private AudioClip GetMonsterDetectionClip(Monster monster)
    {
        if (monster is Medusa && medusaDetectionScreech != null) return medusaDetectionScreech;
        if (monster is ShyGhost && shyGhostDetectionScreech != null) return shyGhostDetectionScreech;
        if (monster is AttentionSeeker && attentionSeekerDetectionScreech != null) return attentionSeekerDetectionScreech;
        if (monster is WeepingAngel && weepingAngelDetectionScreech != null) return weepingAngelDetectionScreech;
        return monsterDetectionScreech;
    }
    public void PlayMedusaEncounter(Vector3 position) => PlaySpatialOneShot(position, medusaEncounter, 0.9f);
    public void PlayGhostEncounter(Vector3 position) => PlaySpatialOneShot(position, ghostEncounter, 0.8f);
    public void PlayAttentionSeekerActivation(Vector3 position) => PlaySpatialOneShot(position, attentionSeekerActivation, 0.85f);
    public void PlayFlashlightToggle(Vector3 position)
    {
        AudioClip clip = flashlightToggle != null ? flashlightToggle : CreateFlashlightToggleClick();
        PlaySpatialOneShot(position, clip, 0.3f);
    }

    /// <summary>Plays a short electronic discharge at the player's world position.</summary>
    public void PlayEmergencyFlash(Vector3 position)
    {
        PlaySpatialOneShot(position, CreateEmergencyFlashSound(), 0.78f);
    }

    /// <summary>Plays a quiet analog warning from the camera when a monster is close.</summary>
    public void PlayCameraProximityCue(Vector3 position, float proximity)
    {
        float volume = Mathf.Lerp(0.035f, 0.14f, Mathf.Clamp01(proximity));
        PlaySpatialOneShot(position, CreateCameraProximityCue(), volume);
    }

    public void PlayProgressReset() => PlayOneShot(progressReset);
    public void PlayLevelComplete() => PlayOneShot(levelComplete);

    public void SetWeepingAngelMoving(bool isMoving)
    {
        if (angelMovementSource == null || weepingAngelMovement == null)
        {
            return;
        }

        if (isMoving && !angelMovementSource.isPlaying)
        {
            angelMovementSource.Play();
        }
        else if (!isMoving && angelMovementSource.isPlaying)
        {
            angelMovementSource.Stop();
        }
    }

    /// <summary>Controls the angel's optional movement loop at the monster's world position.</summary>
    public void SetWeepingAngelMoving(Transform emitter, bool isMoving)
    {
        if (emitter == null) return;
        AudioSource source = emitter.GetComponent<AudioSource>();
        if (source == null) source = emitter.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        ConfigureSpatialSource(source, 1.5f, 22f);
        source.outputAudioMixerGroup = worldMixerGroup;
        source.clip = weepingAngelMovement;
        source.volume = effectsVolume * 0.42f;
        RegisterSpatialSource(source);
        if (weepingAngelMovement == null || !isMoving)
        {
            source.Stop();
            return;
        }

        if (!source.isPlaying) source.Play();
    }

    private void EnsureAudioSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }

        if (ambienceSource == null)
        {
            ambienceSource = gameObject.AddComponent<AudioSource>();
        }

        if (effectsSource == null)
        {
            effectsSource = gameObject.AddComponent<AudioSource>();
        }

        if (angelMovementSource == null)
        {
            angelMovementSource = gameObject.AddComponent<AudioSource>();
        }

        if (radioStaticSource == null)
        {
            GameObject radioObject = new GameObject("Radio Static Source");
            radioObject.transform.SetParent(transform, false);
            radioStaticSource = radioObject.AddComponent<AudioSource>();
        }

        ConfigureSource(musicSource, true, musicMixerGroup);
        ConfigureSource(ambienceSource, true, ambienceMixerGroup);
        ConfigureSource(effectsSource, false, effectsMixerGroup);
        ConfigureSource(angelMovementSource, true, worldMixerGroup);
        ConfigureSource(radioStaticSource, true, ambienceMixerGroup);

        GameObject secondaryAmbienceObject = new GameObject("Secondary Ambience Source");
        secondaryAmbienceObject.transform.SetParent(transform, false);
        secondaryAmbienceSource = secondaryAmbienceObject.AddComponent<AudioSource>();
        ConfigureSource(secondaryAmbienceSource, true, ambienceMixerGroup);
        secondaryAmbienceSource.volume = 0f;

        worldFootstepSources = new AudioSource[8];
        for (int i = 0; i < worldFootstepSources.Length; i++)
        {
            GameObject footstepObject = new GameObject("World Footstep Source " + (i + 1));
            footstepObject.transform.SetParent(transform, false);
            AudioSource source = footstepObject.AddComponent<AudioSource>();
            ConfigureSource(source, false, worldMixerGroup);
            ConfigureSpatialSource(source, 1.5f, 26f);
            RegisterSpatialSource(source);
            worldFootstepSources[i] = source;
        }
    }

    private void ConfigureSource(AudioSource source, bool loop, AudioMixerGroup mixerGroup)
    {
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = mixerGroup;
    }

    private static readonly AnimationCurve SpatialRolloff = new AnimationCurve(
        new Keyframe(0f, 1f), new Keyframe(0.08f, 0.82f),
        new Keyframe(0.38f, 0.3f), new Keyframe(1f, 0f));

    private void ConfigureSpatialSource(AudioSource source, float minimumDistance, float maximumDistance)
    {
        source.spatialBlend = 1f;
        source.minDistance = minimumDistance;
        source.maxDistance = maximumDistance;
        source.rolloffMode = AudioRolloffMode.Custom;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, SpatialRolloff);
        source.dopplerLevel = 0f;
        source.spread = 18f;

        AudioLowPassFilter lowPass = source.GetComponent<AudioLowPassFilter>();
        if (lowPass == null) lowPass = source.gameObject.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 22000f;
        lowPass.lowpassResonanceQ = 1f;
    }

    private void RegisterSpatialSource(AudioSource source)
    {
        if (source != null && !spatialSources.Contains(source)) spatialSources.Add(source);
    }

    private void UpdateSpatialAudioOcclusion()
    {
        if (audioListener == null) audioListener = FindFirstObjectByType<AudioListener>();
        if (audioListener == null) return;

        Vector3 listenerPosition = audioListener.transform.position;
        for (int i = spatialSources.Count - 1; i >= 0; i--)
        {
            AudioSource source = spatialSources[i];
            if (source == null)
            {
                spatialSources.RemoveAt(i);
                continue;
            }

            AudioLowPassFilter lowPass = source.GetComponent<AudioLowPassFilter>();
            if (lowPass == null || !source.isPlaying)
            {
                if (lowPass != null) lowPass.cutoffFrequency = 22000f;
                continue;
            }

            Vector3 toSource = source.transform.position - listenerPosition;
            float distance = toSource.magnitude;
            bool occluded = distance > 0.2f && Physics.Raycast(listenerPosition, toSource / distance,
                distance - 0.15f, worldAudioOcclusionMask, QueryTriggerInteraction.Ignore);
            lowPass.cutoffFrequency = occluded ? occludedLowPassFrequency : 22000f;
        }
    }

    private void StartLoop(AudioSource source, AudioClip clip, float volume)
    {
        if (source == null || clip == null)
        {
            return;
        }

        source.clip = clip;
        source.volume = volume;
        source.Play();
    }

    private void StartRadioStatic()
    {
        if (radioStaticSource == null)
        {
            return;
        }

        AudioClip clip = radioStatic != null ? radioStatic : CreateSoftRadioStatic();
        if (clip == null)
        {
            return;
        }

        radioStaticSource.clip = clip;
        radioStaticSource.volume = radioStaticVolume * effectsVolume;
        radioStaticSource.Play();
    }

    private AudioClip CreateSoftRadioStatic()
    {
        const int sampleRate = 22050;
        const int durationSeconds = 3;
        const int crossfadeSamples = 512;
        int sampleCount = sampleRate * durationSeconds;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(4127);
        float lowFrequencyNoise = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float whiteNoise = (float)(random.NextDouble() * 2.0 - 1.0);
            lowFrequencyNoise += (whiteNoise - lowFrequencyNoise) * 0.055f;
            samples[i] = lowFrequencyNoise * 0.7f + whiteNoise * 0.08f;
        }

        int fadeStart = sampleCount - crossfadeSamples;
        for (int i = 0; i < crossfadeSamples; i++)
        {
            float blend = i / (float)(crossfadeSamples - 1);
            samples[fadeStart + i] = Mathf.Lerp(samples[fadeStart + i], samples[i], blend);
        }

        generatedRadioStatic = AudioClip.Create("Generated Soft Radio Static", sampleCount, 1, sampleRate, false);
        generatedRadioStatic.SetData(samples, 0);
        return generatedRadioStatic;
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (effectsSource != null && clip != null)
        {
            effectsSource.PlayOneShot(clip, effectsVolume);
        }
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }

        if (effectsSource != null)
        {
            effectsSource.volume = 1f;
        }

        if (angelMovementSource != null)
        {
            angelMovementSource.volume = effectsVolume;
        }

        if (radioStaticSource != null)
        {
            radioStaticSource.volume = radioStaticVolume * effectsVolume;
        }

        if (ambienceSource != null) ambienceSource.volume = effectsVolume * primaryAmbienceGain * ambienceDucking;
        if (secondaryAmbienceSource != null) secondaryAmbienceSource.volume = effectsVolume * secondaryAmbienceGain * ambienceDucking;
    }

    private AudioClip FindFootstepClip(FootstepSurface surface, bool running)
    {
        if (footstepAudioSets == null) return null;
        for (int i = 0; i < footstepAudioSets.Length; i++)
        {
            FootstepAudioSet set = footstepAudioSets[i];
            if (set == null || set.surface != surface) continue;
            AudioClip[] clips = running ? set.runningClips : set.walkingClips;
            if (clips == null || clips.Length == 0)
                clips = running ? set.walkingClips : set.runningClips;
            if (clips == null || clips.Length == 0) return null;
            return clips[Random.Range(0, clips.Length)];
        }

        return null;
    }

    private void PlayWorldFootstep(Vector3 position, AudioClip clip, float volume, int variationSeed)
    {
        if (clip == null || worldFootstepSources == null || worldFootstepSources.Length == 0) return;
        AudioSource source = worldFootstepSources[nextWorldFootstepSource];
        nextWorldFootstepSource = (nextWorldFootstepSource + 1) % worldFootstepSources.Length;
        source.transform.position = position;
        source.pitch = Random.Range(0.94f, 1.06f) + Mathf.Abs(variationSeed % 3) * 0.005f;
        source.PlayOneShot(clip, effectsVolume * volume);
    }

    private void PlaySpatialOneShot(Vector3 position, AudioClip clip, float volume)
    {
        if (clip == null || worldFootstepSources == null || worldFootstepSources.Length == 0) return;
        AudioSource source = worldFootstepSources[nextWorldFootstepSource];
        nextWorldFootstepSource = (nextWorldFootstepSource + 1) % worldFootstepSources.Length;
        source.transform.position = position;
        source.pitch = 1f;
        source.PlayOneShot(clip, effectsVolume * volume);
    }

    private AudioClip CreateFlashlightToggleClick()
    {
        if (generatedFlashlightToggle != null) return generatedFlashlightToggle;

        const int sampleRate = 22050;
        const int sampleCount = 1213;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(6037);
        float filteredNoise = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            filteredNoise += (noise - filteredNoise) * 0.24f;
            float envelope = Mathf.Exp(-time * 95f);
            samples[i] = (filteredNoise * 0.36f + Mathf.Sin(time * 2f * Mathf.PI * 410f) * 0.28f) * envelope;
        }

        generatedFlashlightToggle = AudioClip.Create("Generated Flashlight Switch", sampleCount, 1,
            sampleRate, false);
        generatedFlashlightToggle.SetData(samples, 0);
        return generatedFlashlightToggle;
    }

    private AudioClip CreateEmergencyFlashSound()
    {
        if (generatedEmergencyFlash != null) return generatedEmergencyFlash;

        const int sampleRate = 22050;
        const int sampleCount = 8820;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(8431);
        float lowNoise = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float progress = time / (sampleCount / (float)sampleRate);
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            lowNoise += (noise - lowNoise) * 0.18f;
            float frequency = Mathf.Lerp(520f, 115f, progress);
            float tone = Mathf.Sin(time * 2f * Mathf.PI * frequency) * 0.46f;
            float transient = (lowNoise * 0.45f + noise * 0.12f) * Mathf.Exp(-time * 8f);
            float envelope = Mathf.Exp(-time * 5.2f) * Mathf.Clamp01(time * 85f);
            samples[i] = (tone + transient) * envelope * 0.42f;
        }

        generatedEmergencyFlash = AudioClip.Create("Generated Emergency Flash Discharge", sampleCount,
            1, sampleRate, false);
        generatedEmergencyFlash.SetData(samples, 0);
        return generatedEmergencyFlash;
    }

    private AudioClip CreateCameraProximityCue()
    {
        if (generatedCameraProximityCue != null) return generatedCameraProximityCue;

        const int sampleRate = 22050;
        const int sampleCount = 3969;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(2174);
        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float envelope = Mathf.Exp(-time * 18f) * Mathf.Clamp01(time * 120f);
            float warble = Mathf.Sin(time * 2f * Mathf.PI * 7f) * 22f;
            float carrier = Mathf.Sin(time * 2f * Mathf.PI * (720f + warble));
            float harmonic = Mathf.Sin(time * 2f * Mathf.PI * 1080f) * 0.18f;
            float staticTick = (float)(random.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-time * 55f) * 0.08f;
            samples[i] = (carrier * 0.72f + harmonic + staticTick) * envelope * 0.52f;
        }

        generatedCameraProximityCue = AudioClip.Create("Generated Camera Proximity Warning", sampleCount,
            1, sampleRate, false);
        generatedCameraProximityCue.SetData(samples, 0);
        return generatedCameraProximityCue;
    }

    private IEnumerator AmbiencePlaylist()
    {
        while (true)
        {
            float maximumDelay = Mathf.Max(minimumAmbienceChangeDelay, maximumAmbienceChangeDelay);
            yield return new WaitForSeconds(Random.Range(minimumAmbienceChangeDelay, maximumDelay));

            AudioClip nextClip = PickDifferentAmbience(ambienceSource.clip);
            if (nextClip == null) continue;
            secondaryAmbienceSource.clip = nextClip;
            secondaryAmbienceSource.time = Random.Range(0f, Mathf.Max(0.1f, nextClip.length - 1f));
            secondaryAmbienceSource.Play();

            float elapsed = 0f;
            while (elapsed < ambienceCrossfadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float blend = Mathf.Clamp01(elapsed / ambienceCrossfadeSeconds);
                primaryAmbienceGain = 1f - blend;
                secondaryAmbienceGain = blend;
                ambienceSource.volume = effectsVolume * primaryAmbienceGain * ambienceDucking;
                secondaryAmbienceSource.volume = effectsVolume * secondaryAmbienceGain * ambienceDucking;
                yield return null;
            }

            ambienceSource.Stop();
            AudioSource oldPrimary = ambienceSource;
            ambienceSource = secondaryAmbienceSource;
            secondaryAmbienceSource = oldPrimary;
            primaryAmbienceGain = 1f;
            secondaryAmbienceGain = 0f;
            ambienceSource.volume = effectsVolume * ambienceDucking;
            secondaryAmbienceSource.volume = 0f;
        }
    }

    private AudioClip PickDifferentAmbience(AudioClip current)
    {
        if (alternateAmbienceLoops == null || alternateAmbienceLoops.Length == 0) return null;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            AudioClip option = alternateAmbienceLoops[Random.Range(0, alternateAmbienceLoops.Length)];
            if (option != null && option != current) return option;
        }

        return null;
    }

    private IEnumerator DistantFootstepEvents()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(28f, 52f));
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                continue;

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) continue;
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.01f) direction = Vector2.right;
            float distance = Random.Range(9f, 16f);
            Vector3 sourcePosition = player.transform.position + new Vector3(direction.x, 0f, direction.y) * distance;
            int steps = Random.Range(2, 5);
            for (int i = 0; i < steps; i++)
            {
                FootstepSurface surface = i % 3 == 0 ? FootstepSurface.Metal : FootstepSurface.Stone;
                AudioClip clip = FindFootstepClip(surface, false);
                if (clip == null) clip = playerFootstep;
                PlayWorldFootstep(sourcePosition + new Vector3(0.15f * i, 0f, 0f), clip, 0.34f, i);
                yield return new WaitForSeconds(Random.Range(0.32f, 0.55f));
            }
        }
    }

    private IEnumerator AmbienceSilenceEvents()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(90f, 155f));
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                continue;

            yield return FadeAmbienceDucking(1f, 0.12f, 2.2f);
            yield return new WaitForSeconds(Random.Range(2.5f, 4.5f));
            yield return FadeAmbienceDucking(0.12f, 1f, 2.8f);
        }
    }

    private IEnumerator FadeAmbienceDucking(float from, float to, float duration)
    {
        float elapsed = 0f;
        ambienceDucking = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            ambienceDucking = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            if (ambienceSource != null) ambienceSource.volume = effectsVolume * primaryAmbienceGain * ambienceDucking;
            if (secondaryAmbienceSource != null) secondaryAmbienceSource.volume = effectsVolume * secondaryAmbienceGain * ambienceDucking;
            yield return null;
        }
        ambienceDucking = to;
    }

    private void OnDestroy()
    {
        if (generatedRadioStatic != null)
        {
            Destroy(generatedRadioStatic);
            generatedRadioStatic = null;
        }

        if (generatedFlashlightToggle != null)
        {
            Destroy(generatedFlashlightToggle);
            generatedFlashlightToggle = null;
        }

        if (generatedEmergencyFlash != null)
        {
            Destroy(generatedEmergencyFlash);
            generatedEmergencyFlash = null;
        }

        if (generatedCameraProximityCue != null)
        {
            Destroy(generatedCameraProximityCue);
            generatedCameraProximityCue = null;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
