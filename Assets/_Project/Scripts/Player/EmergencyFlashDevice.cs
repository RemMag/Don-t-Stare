using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Uses one emergency charge to briefly illuminate nearby space and alert local monsters.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController))]
public sealed class EmergencyFlashDevice : MonoBehaviour
{
    [Header("Charges")]
    [SerializeField, Min(0)] private int startingCharges = 5;

    [Header("Flash")]
    [SerializeField, Min(1f)] private float flashRange = 13f;
    [SerializeField, Range(30f, 160f)] private float flashSpotAngle = 105f;
    [SerializeField, Min(1f)] private float peakLightIntensity = 70f;
    [SerializeField, Min(0.1f)] private float flashDuration = 0.72f;
    [SerializeField, Min(0f)] private float activationCooldown = 0.35f;
    [SerializeField, Min(0f)] private float playerExposureDuration = 1.25f;

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string flashActionName = "EmergencyFlash";

    [Header("Detection")]
    [SerializeField, Range(0f, 1f)] private float noiseIntensity = 0.95f;
    [SerializeField, Min(0f)] private float investigationJitterRadius = 1.25f;

    private PlayerController playerController;
    private PlayerVisibility playerVisibility;
    private NoiseEmitter noiseEmitter;
    private Light burstLight;
    private InputAction flashAction;
    private int remainingCharges;
    private float flashStartedAt;
    private float nextActivationTime;
    private bool flashPlaying;

    /// <summary>Raised after a successful charge is consumed.</summary>
    public event Action<int> ChargesChanged;

    /// <summary>Raised when the flash effect starts.</summary>
    public event Action Activated;

    /// <summary>Raised when the player tries to activate the device with no charges.</summary>
    public event Action ActivationDenied;

    public int RemainingCharges => remainingCharges;
    public bool IsFlashPlaying => flashPlaying;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerVisibility = GetComponent<PlayerVisibility>();
        noiseEmitter = GetComponent<NoiseEmitter>();
        remainingCharges = Mathf.Max(0, startingCharges);
        ResolveInputAction();
        CreateBurstLight();
    }

    private void OnEnable()
    {
        ResolveInputAction();
        flashAction?.Enable();
    }

    private void Update()
    {
        if (flashAction != null && flashAction.WasPressedThisFrame())
            TryActivate();

        if (!flashPlaying || burstLight == null) return;

        float progress = (Time.unscaledTime - flashStartedAt) / Mathf.Max(0.1f, flashDuration);
        if (progress >= 1f)
        {
            burstLight.enabled = false;
            flashPlaying = false;
            return;
        }

        float envelope = progress < 0.06f
            ? Mathf.SmoothStep(0f, 1f, progress / 0.06f)
            : 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.06f) / 0.94f);
        burstLight.intensity = peakLightIntensity * envelope;
        burstLight.range = flashRange * Mathf.Lerp(0.7f, 1f, envelope);
    }

    /// <summary>Assigns the shared project actions and enables the R-bound flash action.</summary>
    public void Configure(InputActionAsset actions)
    {
        if (actions == null || inputActions == actions) return;
        flashAction?.Disable();
        inputActions = actions;
        ResolveInputAction();
        if (isActiveAndEnabled) flashAction?.Enable();
    }

    /// <summary>Consumes one charge and starts the emergency light burst when gameplay allows it.</summary>
    public bool TryActivate()
    {
        GameManager manager = GameManager.Instance;
        if (!isActiveAndEnabled || playerController == null || playerController.UiInputSuppressed ||
            (manager != null && manager.CurrentState != GameManager.GameState.Playing))
        {
            return false;
        }

        if (remainingCharges <= 0)
        {
            ActivationDenied?.Invoke();
            return false;
        }

        if (flashPlaying || Time.unscaledTime < nextActivationTime)
            return false;

        remainingCharges--;
        ChargesChanged?.Invoke(remainingCharges);
        nextActivationTime = Time.unscaledTime + activationCooldown;
        flashStartedAt = Time.unscaledTime;
        flashPlaying = true;
        if (burstLight != null)
        {
            burstLight.range = flashRange * 0.7f;
            burstLight.intensity = 0f;
            burstLight.enabled = true;
        }

        Vector3 sourcePosition = burstLight != null
            ? burstLight.transform.position
            : playerController.transform.position + Vector3.up * 1.5f;
        Vector2 offset = UnityEngine.Random.insideUnitCircle * investigationJitterRadius;
        Vector3 approximatePosition = playerController.transform.position + new Vector3(offset.x, 0f, offset.y);
        playerVisibility?.ExposeToFlash(playerExposureDuration);

        for (int i = 0; i < GazeRegistry.Count; i++)
        {
            if (GazeRegistry.GetAt(i) is Monster monster && monster != null)
                monster.NoticeEmergencyFlash(sourcePosition, approximatePosition, flashRange,
                    burstLight != null ? burstLight.transform.forward : transform.forward, flashSpotAngle);
        }

        // The hearing system applies each monster's own range, sensitivity, and wall obstruction.
        noiseEmitter?.EmitNoiseAt(approximatePosition, noiseIntensity);
        AudioManager.Instance?.PlayEmergencyFlash(sourcePosition);
        Activated?.Invoke();
        return true;
    }

    /// <summary>Restores the configured starting stock only when a new run begins.</summary>
    public void ResetForNewRun()
    {
        remainingCharges = Mathf.Max(0, startingCharges);
        flashPlaying = false;
        nextActivationTime = 0f;
        if (burstLight != null) burstLight.enabled = false;
        ChargesChanged?.Invoke(remainingCharges);
    }

    private void CreateBurstLight()
    {
        CameraController cameraController = FindFirstObjectByType<CameraController>();
        Transform lightOrigin = cameraController != null ? cameraController.transform : transform;
        GameObject lightObject = new GameObject("Emergency Flash Burst Light");
        lightObject.transform.SetParent(lightOrigin, false);
        lightObject.transform.localPosition = cameraController != null
            ? new Vector3(0f, 0f, 0.18f)
            : new Vector3(0f, 1.5f, 0f);

        burstLight = lightObject.AddComponent<Light>();
        burstLight.type = LightType.Spot;
        burstLight.color = Color.white;
        burstLight.intensity = 0f;
        burstLight.range = flashRange;
        burstLight.spotAngle = flashSpotAngle;
        burstLight.innerSpotAngle = flashSpotAngle * 0.76f;
        burstLight.shadows = LightShadows.Hard;
        burstLight.enabled = false;
    }

    private void ResolveInputAction()
    {
        if (inputActions == null)
        {
            CameraController cameraController = FindFirstObjectByType<CameraController>();
            inputActions = cameraController != null ? cameraController.InputActions : null;
        }

        flashAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(flashActionName, false)
            : null;
    }

    private void OnDisable()
    {
        flashAction?.Disable();
        if (burstLight != null) burstLight.enabled = false;
        flashPlaying = false;
    }
}
