using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Scans nearby objectives and selected monsters, then publishes imperfect radar contacts.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(NoiseEmitter))]
public sealed class HandheldRadar : MonoBehaviour
{
    public enum ContactKind { Objective, Threat }

    public readonly struct Contact
    {
        public readonly int Id;
        public readonly ContactKind Kind;
        public readonly Vector3 LastKnownPosition;
        public readonly float Strength;
        public readonly float ExpiresAt;

        public Contact(int id, ContactKind kind, Vector3 position, float strength, float expiresAt)
        {
            Id = id;
            Kind = kind;
            LastKnownPosition = position;
            Strength = strength;
            ExpiresAt = expiresAt;
        }
    }

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string radarActionName = "Radar";

    [Header("Scan")]
    [SerializeField, Min(0.2f)] private float scanInterval = 1.25f;
    [SerializeField, Min(1f)] private float objectiveDetectionRange = 22f;
    [SerializeField, Min(1f)] private float signalLifetime = 2.5f;
    [SerializeField, Min(0f)] private float farSignalJitter = 2.25f;
    [SerializeField, Range(0f, 1f)] private float radarNoiseIntensity = 0.4f;
    [SerializeField, Min(1f)] private float displayRange = 18f;

    private readonly List<Contact> contacts = new List<Contact>(16);
    private readonly List<Contact> sampledContacts = new List<Contact>(16);
    private InputAction radarAction;
    private PlayerController playerController;
    private NoiseEmitter noiseEmitter;
    private ProceduralMazeController mazeController;
    private AudioSource audioSource;
    private AudioClip pulseClip;
    private ProceduralMazeController subscribedMaze;
    private float nextScanTime;
    private bool isActive;
    private bool inputSuppressed;

    /// <summary>Raised when the player turns the device on or off.</summary>
    public event System.Action<bool> ActiveChanged;

    public IReadOnlyList<Contact> Contacts => contacts;
    public bool IsActive => isActive;
    public float DisplayRange => displayRange;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        noiseEmitter = GetComponent<NoiseEmitter>();
        mazeController = FindFirstObjectByType<ProceduralMazeController>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.22f;
        pulseClip = CreatePulseClip();
        ResolveInputAction();
        ResolveMazeController();
    }

    private void OnEnable()
    {
        ResolveInputAction();
        ResolveMazeController();
        radarAction?.Enable();
    }

    private void OnDisable()
    {
        radarAction?.Disable();
        if (subscribedMaze != null) subscribedMaze.OrbCollected -= HandleOrbCollected;
        subscribedMaze = null;
        SetActive(false);
    }

    private void OnDestroy()
    {
        if (pulseClip != null) Destroy(pulseClip);
    }

    private void Update()
    {
        if (inputSuppressed ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing))
        {
            SetActive(false);
            return;
        }

        if (radarAction != null && radarAction.WasPressedThisFrame())
        {
            SetActive(!isActive);
        }

        if (!isActive) return;

        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            Scan();
        }

        for (int i = contacts.Count - 1; i >= 0; i--)
        {
            if (contacts[i].ExpiresAt < Time.time) contacts.RemoveAt(i);
        }
    }

    /// <summary>Uses the project's Player/Radar action when attached at runtime by the UI controller.</summary>
    public void Configure(InputActionAsset actions)
    {
        if (actions == null || inputActions == actions) return;
        radarAction?.Disable();
        inputActions = actions;
        ResolveInputAction();
        if (isActiveAndEnabled) radarAction?.Enable();
    }

    /// <summary>Temporarily blocks the radar hotkey while a full-screen UI is being used.</summary>
    public void SetInputSuppressed(bool suppressed)
    {
        inputSuppressed = suppressed;
        if (suppressed) SetActive(false);
    }

    /// <summary>Closes the scanner without changing its input suppression state.</summary>
    public void Close()
    {
        SetActive(false);
    }

    private void ResolveInputAction()
    {
        if (inputActions == null)
        {
            CameraController cameraController = FindFirstObjectByType<CameraController>();
            inputActions = cameraController != null ? cameraController.InputActions : null;
        }

        radarAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(radarActionName, false)
            : null;
    }

    private void SetActive(bool active)
    {
        if (isActive == active) return;
        isActive = active;
        nextScanTime = active ? Time.time + 0.15f : 0f;
        if (active) PlayPulse(0.9f);
        ActiveChanged?.Invoke(active);
    }

    private void Scan()
    {
        ResolveMazeController();
        sampledContacts.Clear();
        Vector3 scanOrigin = transform.position + Vector3.up * 1.1f;

        if (mazeController != null)
        {
            IReadOnlyList<OrbCollectible> orbs = mazeController.Orbs;
            for (int i = 0; i < orbs.Count; i++)
            {
                OrbCollectible orb = orbs[i];
                if (orb == null || orb.IsCollected) continue;
                TrySample(orb.GetInstanceID(), ContactKind.Objective, orb.transform.position,
                    objectiveDetectionRange, 1f, scanOrigin, orb.transform);
            }
        }

        for (int i = 0; i < GazeRegistry.MonsterCount; i++)
        {
            Monster monster = GazeRegistry.GetMonsterAt(i);
            if (monster == null || !monster.isActiveAndEnabled || !monster.RadarDetectable) continue;
            TrySample(monster.GetInstanceID(), ContactKind.Threat, monster.GazePosition,
                monster.RadarDetectionRange, monster.RadarSignature, scanOrigin, monster.transform);
        }

        for (int i = 0; i < sampledContacts.Count; i++)
        {
            Contact sampled = sampledContacts[i];
            int existingIndex = -1;
            for (int c = 0; c < contacts.Count; c++)
            {
                if (contacts[c].Id == sampled.Id)
                {
                    existingIndex = c;
                    break;
                }
            }

            if (existingIndex >= 0) contacts[existingIndex] = sampled;
            else contacts.Add(sampled);
        }

        noiseEmitter?.EmitNoise(radarNoiseIntensity);
        bool closeThreat = false;
        for (int i = 0; i < sampledContacts.Count; i++)
        {
            if (sampledContacts[i].Kind == ContactKind.Threat && sampledContacts[i].Strength >= 0.68f)
            {
                closeThreat = true;
                break;
            }
        }
        PlayPulse(closeThreat ? 1.25f : 0.72f);
    }

    private void ResolveMazeController()
    {
        if (mazeController == null) mazeController = FindFirstObjectByType<ProceduralMazeController>();
        if (subscribedMaze == mazeController) return;
        if (subscribedMaze != null) subscribedMaze.OrbCollected -= HandleOrbCollected;
        subscribedMaze = mazeController;
        if (subscribedMaze != null) subscribedMaze.OrbCollected += HandleOrbCollected;
    }

    private void HandleOrbCollected(OrbCollectible orb)
    {
        if (orb == null) return;
        int orbId = orb.GetInstanceID();
        for (int i = contacts.Count - 1; i >= 0; i--)
        {
            if (contacts[i].Kind == ContactKind.Objective && contacts[i].Id == orbId)
                contacts.RemoveAt(i);
        }
        for (int i = sampledContacts.Count - 1; i >= 0; i--)
        {
            if (sampledContacts[i].Kind == ContactKind.Objective && sampledContacts[i].Id == orbId)
                sampledContacts.RemoveAt(i);
        }
    }

    private void TrySample(int id, ContactKind kind, Vector3 targetPosition, float range,
        float signature, Vector3 origin, Transform target)
    {
        range = Mathf.Min(range, displayRange);
        Vector3 offset = targetPosition - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;
        if (distance > range || distance < 0.1f) return;

        bool obstructed = Physics.Linecast(origin, targetPosition, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            hit.transform != target && !hit.transform.IsChildOf(target);
        float wallPenalty = obstructed ? 0.22f : 1f;
        float proximity = Mathf.Lerp(0.34f, 1f, 1f - distance / range);
        float detectionChance = Mathf.Clamp01(signature * wallPenalty * proximity);
        if (Random.value > detectionChance) return;

        float strength = Mathf.Clamp01(signature * wallPenalty * Mathf.Lerp(0.35f, 1f, 1f - distance / range));
        Vector3 jitter = Random.insideUnitSphere * (farSignalJitter * (1f - strength));
        jitter.y = 0f;
        sampledContacts.Add(new Contact(id, kind, targetPosition + jitter, strength, Time.time + signalLifetime));
    }

    private void PlayPulse(float pitch)
    {
        if (audioSource == null || pulseClip == null) return;
        float effectsVolume = AudioManager.Instance != null ? AudioManager.Instance.EffectsVolume : 1f;
        audioSource.volume = Mathf.Clamp01(effectsVolume) * 0.22f;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(pulseClip);
    }

    private static AudioClip CreatePulseClip()
    {
        const int sampleRate = 22050;
        const int sampleCount = 2205;
        AudioClip clip = AudioClip.Create("Handheld Radar Pulse", sampleCount, 1, sampleRate, false);
        float[] samples = new float[sampleCount];
        for (int i = 0; i < samples.Length; i++)
        {
            float envelope = 1f - (float)i / samples.Length;
            samples[i] = Mathf.Sin(2f * Mathf.PI * 660f * i / sampleRate) * envelope * 0.22f;
        }
        clip.SetData(samples, 0);
        return clip;
    }
}
