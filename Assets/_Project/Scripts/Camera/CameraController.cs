using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Places the camera at the player's eyes and applies first-person mouse look.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraController : MonoBehaviour
{
    public const string MouseSensitivityPreferenceKey = "DontStare.MouseSensitivity";
    public const string CameraShakePreferenceKey = "DontStare.CameraShake";

    [SerializeField] private Transform target;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string lookActionName = "Look";
    [SerializeField] private string flashlightActionName = "Flashlight";
    [SerializeField] private string nightVisionActionName = "NightVision";
    [Header("Camcorder Night Vision Battery")]
    [SerializeField, Range(0f, 0.5f)] private float nightVisionLowBatteryThreshold = 0.15f;
    [SerializeField, Min(1f), Tooltip("Night vision drains this many times faster than the flashlight from the shared camera battery.")]
    private float nightVisionBatteryDrainMultiplier = 1.5f;
    [Header("Night Vision Environment Light")]
    [SerializeField, Min(0f)] private float nightVisionLightIntensity = 8f;
    [SerializeField, Min(1f)] private float nightVisionLightRange = 18f;
    [SerializeField, Range(60f, 150f)] private float nightVisionLightAngle = 125f;
    [SerializeField] private Color nightVisionLightColor = new Color(0.42f, 1f, 0.5f, 1f);
    [SerializeField, Min(0.01f)] private float nightVisionLightTransitionSeconds = 0.16f;
    [SerializeField, Min(0f)] private float eyeHeight = 1.6f;
    [SerializeField, Min(0.2f)] private float crouchedEyeHeight = 1.05f;
    [SerializeField, Min(0.1f)] private float eyeHeightTransitionSpeed = 8f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [SerializeField, Min(0.01f)] private float minMouseSensitivity = 0.03f;
    [SerializeField, Min(0.05f)] private float maxMouseSensitivity = 0.35f;
    [SerializeField, Range(1f, 89f)] private float maxLookAngle = 85f;
    [SerializeField] private bool lockCursor = true;

    [Header("Camera Head-Bob and Shake")]
    [SerializeField] private bool enableCameraShake = true;
    [SerializeField, Min(0f)] private float walkBobFrequency = 8.5f;
    [SerializeField, Min(0f)] private float walkBobAmplitude = 0.022f;
    [SerializeField, Min(0f)] private float sprintBobMultiplier = 1.65f;
    [SerializeField, Min(0f)] private float resetShakeAmplitude = 0.055f;

    [Header("Flashlight")]
    [SerializeField] private bool flashlightStartsOn = true;
    [SerializeField] private Vector3 flashlightLocalPosition = new Vector3(0f, -0.08f, 0.12f);
    [SerializeField, Min(0.01f)] private float flashlightTurnDelay = 0.50f;
    [SerializeField, Min(0.1f)] private float flashlightIntensity = 10f;
    [SerializeField, Min(1f)] private float flashlightRange = 25f;
    [SerializeField, Range(10f, 100f)] private float flashlightSpotAngle = 78f;
    [SerializeField, Range(0.1f, 1f)] private float flashlightInnerAngleRatio = 0.4f;
    [SerializeField] private Color flashlightColor = new Color(1f, 0.88f, 0.72f);
    [SerializeField] private LightShadows flashlightShadows = LightShadows.None;

    [Header("Flashlight Battery and Low-Battery Flicker")]
    [SerializeField, Min(30f)] private float flashlightBatteryLifeSeconds = 240f;
    [SerializeField, Range(0.1f, 1f), Tooltip("Battery drain rate while only the flashlight is active. Lower values make the charge last longer.")]
    private float flashlightBatteryDrainMultiplier = 0.65f;
    [SerializeField, Range(0f, 0.5f)] private float lowBatteryThreshold = 0.1f;
    [SerializeField, Range(0.2f, 1f)] private float lowBatteryIntensityMultiplier = 0.75f;
    [SerializeField] private bool enableLowBatteryFlicker = false;
    [SerializeField, Range(0.02f, 0.2f)] private float flickerDuration = 0.035f;
    [SerializeField, Min(1f)] private float minimumFlickerInterval = 3.5f;
    [SerializeField, Min(2f)] private float maximumFlickerInterval = 8.5f;
    [SerializeField, Range(0.2f, 1f)] private float flickerIntensityMultiplier = 0.85f;

    private InputAction lookAction;
    private InputAction flashlightAction;
    private InputAction nightVisionAction;
    private Light flashlight;
    private Light nightVisionIlluminator;
    private float yaw;
    private float pitch;
    private float currentEyeHeight;
    private float batteryRemainingSeconds;
    private float nightVisionLightBlend;
    private float nextFlickerTime;
    private float flickerEndsAt;
    private float lastAppliedFlashlightIntensity = -1f;
    private float headBobPhase;
    private float currentBobOffset;
    private float traumaAmount;
    private PlayerController playerController;
    private VhsOverlayController vhsOverlay;
    private bool uiPointerRequested;
    private bool nightVisionEnabled;

    public InputActionAsset InputActions => inputActions;
    public bool UiPointerRequested => uiPointerRequested;
    public float MouseSensitivityNormalized => Mathf.InverseLerp(minMouseSensitivity, maxMouseSensitivity, mouseSensitivity);
    public bool CameraShakeEnabled => enableCameraShake;
    public bool FlashlightIsOn => flashlight != null && flashlight.enabled && batteryRemainingSeconds > 0f;
    public float FlashlightBatteryNormalized => flashlightBatteryLifeSeconds > 0f
        ? Mathf.Clamp01(batteryRemainingSeconds / flashlightBatteryLifeSeconds)
        : 0f;
    public float LowBatteryThresholdNormalized => lowBatteryThreshold;
    public bool NightVisionIsOn => nightVisionEnabled;
    public float NightVisionBatteryNormalized => FlashlightBatteryNormalized;
    public float NightVisionLowBatteryThresholdNormalized => nightVisionLowBatteryThreshold;

    private void Awake()
    {
        batteryRemainingSeconds = flashlightBatteryLifeSeconds;
        LoadUserPreferences();
    }

    private void OnEnable()
    {
        lookAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(lookActionName, false)
            : null;
        flashlightAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(flashlightActionName, false)
            : null;
        nightVisionAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(nightVisionActionName, false)
            : null;

        if (lookAction == null)
        {
            Debug.LogError(
                $"CameraController could not find '{actionMapName}/{lookActionName}'. " +
                "Assign the project's InputSystem_Actions asset in the Inspector.", this);
            return;
        }

        lookAction.Enable();
        flashlightAction?.Enable();
        nightVisionAction?.Enable();
    }

    private void Start()
    {
        CreateFlashlight();
        CreateNightVisionIlluminator();
        playerController = target != null ? target.GetComponent<PlayerController>() : null;

        if (target == null)
        {
            Debug.LogError("Assign the Player transform as the Camera Controller target.", this);
            return;
        }

        yaw = target.eulerAngles.y;
        pitch = 0f;
        currentEyeHeight = eyeHeight;
        ApplyViewRotation();
        UpdateCursorState();
    }

    private void Update()
    {
        bool gameplayActive = GameManager.Instance == null ||
                              GameManager.Instance.CurrentState == GameManager.GameState.Playing;
        if (gameplayActive && !uiPointerRequested && flashlightAction != null &&
            flashlightAction.WasPressedThisFrame() && flashlight != null)
        {
            TryToggleFlashlight();
        }

        UpdateNightVision(gameplayActive && !uiPointerRequested);
        UpdateNightVisionIlluminator();

        UpdateFlashlightBattery(gameplayActive);
        UpdateFlashlightFlicker(gameplayActive);

        if (target == null)
        {
            return;
        }

        UpdateCursorState();
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Resetting)
        {
            yaw = target.eulerAngles.y;
            pitch = 0f;
            ApplyViewRotation();
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        if (!uiPointerRequested && lookAction != null)
        {
            Vector2 lookInput = lookAction.ReadValue<Vector2>();
            yaw += lookInput.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - lookInput.y * mouseSensitivity, -maxLookAngle, maxLookAngle);
        }

        ApplyViewRotation();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float desiredEyeHeight = playerController != null && playerController.IsCrouching
            ? crouchedEyeHeight
            : eyeHeight;
        currentEyeHeight = Mathf.MoveTowards(currentEyeHeight, desiredEyeHeight,
            eyeHeightTransitionSpeed * Time.deltaTime);

        float targetBob = 0f;
        if (enableCameraShake && playerController != null &&
            (GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing))
        {
            if (playerController.CurrentState == PlayerController.PlayerState.Walking ||
                playerController.CurrentState == PlayerController.PlayerState.Running ||
                playerController.CurrentState == PlayerController.PlayerState.Crouching)
            {
                float speedScale = playerController.IsSprinting
                    ? sprintBobMultiplier
                    : playerController.IsCrouching ? 0.55f : 1f;
                headBobPhase += Time.deltaTime * walkBobFrequency * speedScale;
                targetBob = Mathf.Sin(headBobPhase) * walkBobAmplitude * speedScale;
            }
            else
            {
                headBobPhase = 0f;
            }
        }
        else
        {
            headBobPhase = 0f;
        }

        currentBobOffset = Mathf.Lerp(currentBobOffset, targetBob, 1f - Mathf.Exp(-14f * Time.deltaTime));

        Vector3 shakeOffset = Vector3.zero;
        if (enableCameraShake && traumaAmount > 0.001f)
        {
            traumaAmount = Mathf.MoveTowards(traumaAmount, 0f, Time.unscaledDeltaTime * 2.2f);
            float magnitude = traumaAmount * resetShakeAmplitude;
            shakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.unscaledTime * 28f, 0.3f) - 0.5f) * 2f * magnitude,
                (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 28f) - 0.5f) * 2f * magnitude,
                0f);
        }

        transform.position = target.position + Vector3.up * (currentEyeHeight + currentBobOffset) + shakeOffset;
        UpdateFlashlightAim();
    }

    /// <summary>Aligns camera yaw/pitch with the player transform (e.g. after spawning in a new maze).</summary>
    public void SyncLookToTarget()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
        pitch = 0f;
        ApplyViewRotation();
    }

    /// <summary>Sets normalized mouse sensitivity [0..1] and persists it across sessions.</summary>
    public void SetMouseSensitivityNormalized(float normalized)
    {
        float clamped = Mathf.Clamp01(normalized);
        mouseSensitivity = Mathf.Lerp(minMouseSensitivity, maxMouseSensitivity, clamped);
        PlayerPrefs.SetFloat(MouseSensitivityPreferenceKey, clamped);
        PlayerPrefs.Save();
    }

    /// <summary>Enables or disables head-bob and event camera shake and persists the choice.</summary>
    public void SetCameraShakeEnabled(bool enabled)
    {
        enableCameraShake = enabled;
        if (!enabled)
        {
            currentBobOffset = 0f;
            traumaAmount = 0f;
        }
        PlayerPrefs.SetInt(CameraShakePreferenceKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Triggers a brief camera trauma pulse when a shock event occurs.</summary>
    public void AddCameraShake(float amount)
    {
        if (!enableCameraShake || amount <= 0f) return;
        traumaAmount = Mathf.Clamp01(Mathf.Max(traumaAmount, amount));
    }

    private void LoadUserPreferences()
    {
        float defaultNormalized = Mathf.InverseLerp(minMouseSensitivity, maxMouseSensitivity, mouseSensitivity);
        float savedSensitivity = Mathf.Clamp01(PlayerPrefs.GetFloat(MouseSensitivityPreferenceKey, defaultNormalized));
        mouseSensitivity = Mathf.Lerp(minMouseSensitivity, maxMouseSensitivity, savedSensitivity);
        enableCameraShake = PlayerPrefs.GetInt(CameraShakePreferenceKey, enableCameraShake ? 1 : 0) == 1;
    }

    private void ApplyViewRotation()
    {
        target.rotation = Quaternion.Euler(0f, yaw, 0f);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void CreateFlashlight()
    {
        GameObject flashlightObject = new GameObject("Player Flashlight");
        flashlightObject.transform.SetParent(transform, false);
        flashlightObject.transform.localPosition = flashlightLocalPosition;
        flashlightObject.transform.localRotation = Quaternion.identity;

        flashlight = flashlightObject.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.color = flashlightColor;
        flashlight.intensity = flashlightIntensity;
        flashlight.range = flashlightRange;
        flashlight.spotAngle = flashlightSpotAngle;
        flashlight.innerSpotAngle = flashlightSpotAngle * flashlightInnerAngleRatio;
        flashlight.shadows = flashlightShadows;
        flashlight.enabled = flashlightStartsOn && batteryRemainingSeconds > 0f;
        nextFlickerTime = Time.time + GetNextFlickerInterval();
    }

    /// <summary>Creates the separate green camera lamp that illuminates scene geometry in night vision.</summary>
    private void CreateNightVisionIlluminator()
    {
        GameObject lampObject = new GameObject("Camcorder Night Vision Illuminator");
        lampObject.transform.SetParent(transform, false);
        lampObject.transform.localPosition = Vector3.zero;
        lampObject.transform.localRotation = Quaternion.identity;

        nightVisionIlluminator = lampObject.AddComponent<Light>();
        nightVisionIlluminator.type = LightType.Spot;
        nightVisionIlluminator.color = nightVisionLightColor;
        nightVisionIlluminator.intensity = 0f;
        nightVisionIlluminator.range = nightVisionLightRange;
        nightVisionIlluminator.spotAngle = nightVisionLightAngle;
        nightVisionIlluminator.innerSpotAngle = nightVisionLightAngle * 0.72f;
        nightVisionIlluminator.shadows = LightShadows.Soft;
        nightVisionIlluminator.shadowStrength = 0.45f;
        nightVisionIlluminator.enabled = false;
    }

    /// <summary>Fades the scene illuminator with the night-vision camera mode.</summary>
    private void UpdateNightVisionIlluminator()
    {
        if (nightVisionIlluminator == null) return;
        if (vhsOverlay == null)
            vhsOverlay = FindFirstObjectByType<VhsOverlayController>();
        Color tint = vhsOverlay != null ? vhsOverlay.NightVisionTintColor : nightVisionLightColor;
        if (nightVisionIlluminator.color != tint)
            nightVisionIlluminator.color = tint;
        float target = nightVisionEnabled ? 1f : 0f;
        float duration = Mathf.Max(0.01f, nightVisionLightTransitionSeconds);
        nightVisionLightBlend = Mathf.MoveTowards(nightVisionLightBlend, target,
            Time.unscaledDeltaTime / duration);
        nightVisionIlluminator.enabled = nightVisionLightBlend > 0.001f;
        nightVisionIlluminator.intensity = nightVisionLightIntensity * nightVisionLightBlend;
    }

    /// <summary>Lets the beam ease toward the camera direction with a short, configurable lag.</summary>
    private void UpdateFlashlightAim()
    {
        if (flashlight == null || flashlightTurnDelay <= 0f) return;
        float blend = 1f - Mathf.Exp(-Time.deltaTime / flashlightTurnDelay);
        flashlight.transform.rotation = Quaternion.Slerp(
            flashlight.transform.rotation, transform.rotation, blend);
    }

    /// <summary>Refills a fraction of the lamp charge without automatically turning it on.</summary>
    public void RechargeFlashlightBattery(float normalizedCharge)
    {
        if (normalizedCharge <= 0f || flashlightBatteryLifeSeconds <= 0f) return;
        batteryRemainingSeconds = Mathf.Min(flashlightBatteryLifeSeconds,
            batteryRemainingSeconds + flashlightBatteryLifeSeconds * normalizedCharge);
        vhsOverlay?.SetNightVisionBattery(NightVisionBatteryNormalized, nightVisionLowBatteryThreshold);
        ApplyFlashlightIntensity();
    }

    /// <summary>Restores the lamp for a newly generated attempt.</summary>
    public void ResetFlashlightBattery()
    {
        batteryRemainingSeconds = flashlightBatteryLifeSeconds;
        if (nightVisionEnabled) SetNightVision(false);
        vhsOverlay?.SetNightVisionBattery(NightVisionBatteryNormalized, nightVisionLowBatteryThreshold);
        flickerEndsAt = 0f;
        nextFlickerTime = Time.time + GetNextFlickerInterval();
        if (flashlight != null)
        {
            flashlight.enabled = flashlightStartsOn;
            ApplyFlashlightIntensity();
        }
    }

    private void TryToggleFlashlight()
    {
        if (flashlight == null) return;
        if (!flashlight.enabled && batteryRemainingSeconds <= 0f) return;

        flashlight.enabled = !flashlight.enabled;
        flickerEndsAt = 0f;
        nextFlickerTime = Time.time + GetNextFlickerInterval();
        ApplyFlashlightIntensity();
        AudioManager.Instance?.PlayFlashlightToggle(transform.position);
    }

    private void UpdateFlashlightBattery(bool gameplayActive)
    {
        if (!gameplayActive || !FlashlightIsOn) return;

        batteryRemainingSeconds = Mathf.Max(0f,
            batteryRemainingSeconds - Time.deltaTime * flashlightBatteryDrainMultiplier);
        if (batteryRemainingSeconds <= 0f)
        {
            flashlight.enabled = false;
            flickerEndsAt = 0f;
            ApplyFlashlightIntensity();
        }
    }

    private void UpdateNightVision(bool inputAllowed)
    {
        bool held = inputAllowed && (nightVisionAction != null && nightVisionAction.IsPressed());
        if (!held && inputAllowed && Mouse.current != null)
            held = Mouse.current.rightButton.isPressed;

        bool shouldBeOn = held && batteryRemainingSeconds > 0f;
        if (shouldBeOn != nightVisionEnabled)
            SetNightVision(shouldBeOn);

        if (!nightVisionEnabled) return;
        batteryRemainingSeconds = Mathf.Max(0f,
            batteryRemainingSeconds - Time.deltaTime * flashlightBatteryDrainMultiplier *
            nightVisionBatteryDrainMultiplier);
        vhsOverlay?.SetNightVisionBattery(NightVisionBatteryNormalized, nightVisionLowBatteryThreshold);
        if (batteryRemainingSeconds <= 0f)
        {
            SetNightVision(false);
            if (flashlight != null)
            {
                flashlight.enabled = false;
                ApplyFlashlightIntensity();
            }
        }
    }

    /// <summary>Restores a fraction of the shared camera battery for night vision and the flashlight.</summary>
    public void RechargeNightVisionBattery(float normalizedCharge)
    {
        RechargeFlashlightBattery(normalizedCharge);
    }

    private void SetNightVision(bool enabled)
    {
        if (enabled && batteryRemainingSeconds <= 0f) return;
        if (vhsOverlay == null) vhsOverlay = FindFirstObjectByType<VhsOverlayController>();
        if (vhsOverlay != null)
        {
            // The overlay method reports success; keep our input state equal to
            // the requested mode so a release does not leave the hold input latched.
            if (vhsOverlay.SetNightVisionEnabled(enabled))
                nightVisionEnabled = enabled;
            vhsOverlay.SetNightVisionBattery(NightVisionBatteryNormalized, nightVisionLowBatteryThreshold);
        }
        else
        {
            nightVisionEnabled = false;
            if (enabled)
                Debug.LogWarning("Night vision could not activate because the camera overlay is missing.", this);
        }
    }

    private void UpdateFlashlightFlicker(bool gameplayActive)
    {
        if (flashlight == null) return;
        if (!gameplayActive || !FlashlightIsOn || !enableLowBatteryFlicker ||
            FlashlightBatteryNormalized > lowBatteryThreshold)
        {
            flickerEndsAt = 0f;
            ApplyFlashlightIntensity();
            return;
        }

        if (Time.time >= nextFlickerTime)
        {
            flickerEndsAt = Time.time + flickerDuration;
            nextFlickerTime = Time.time + GetNextFlickerInterval();
        }

        float lowPowerIntensity = flashlightIntensity * lowBatteryIntensityMultiplier;
        float desiredIntensity = Time.time < flickerEndsAt
            ? lowPowerIntensity * flickerIntensityMultiplier
            : lowPowerIntensity;
        SetFlashlightIntensity(desiredIntensity);
    }

    private void ApplyFlashlightIntensity()
    {
        if (flashlight == null) return;
        float desired = FlashlightBatteryNormalized <= lowBatteryThreshold
            ? flashlightIntensity * lowBatteryIntensityMultiplier
            : flashlightIntensity;
        SetFlashlightIntensity(desired);
    }

    private void SetFlashlightIntensity(float intensity)
    {
        if (flashlight == null || Mathf.Approximately(lastAppliedFlashlightIntensity, intensity)) return;
        lastAppliedFlashlightIntensity = intensity;
        flashlight.intensity = intensity;
    }

    private float GetNextFlickerInterval()
    {
        return Random.Range(minimumFlickerInterval, Mathf.Max(minimumFlickerInterval, maximumFlickerInterval));
    }

    /// <summary>Checks whether the active flashlight beam reaches a target without hitting a wall first.</summary>
    public bool FlashlightIlluminates(Transform target)
    {
        if (!FlashlightIsOn || target == null) return false;
        Vector3 origin = flashlight.transform.position;
        Vector3 toTarget = target.position + Vector3.up - origin;
        float distance = toTarget.magnitude;
        if (distance <= 0.01f || distance > flashlight.range ||
            Vector3.Angle(flashlight.transform.forward, toTarget) > flashlight.spotAngle * 0.5f)
        {
            return false;
        }

        if (!Physics.Raycast(origin, toTarget / distance, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return hit.transform == target || hit.transform.IsChildOf(target);
    }

    private void UpdateCursorState()
    {
        bool shouldLock = lockCursor && !uiPointerRequested &&
            (GameManager.Instance == null ||
             (GameManager.Instance.CurrentState != GameManager.GameState.Paused &&
              GameManager.Instance.CurrentState != GameManager.GameState.LevelComplete &&
              GameManager.Instance.CurrentState != GameManager.GameState.GameOver));

        Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !shouldLock;
    }

    /// <summary>Releases the mouse for clickable gameplay overlays such as the inventory and radar terminal.</summary>
    public void SetUiPointerMode(bool enabled)
    {
        uiPointerRequested = enabled;
        UpdateCursorState();
    }

    private void OnDisable()
    {
        lookAction?.Disable();
        flashlightAction?.Disable();
        nightVisionAction?.Disable();
        if (nightVisionEnabled && vhsOverlay != null)
        {
            vhsOverlay.SetNightVisionEnabled(false);
            nightVisionEnabled = false;
        }
        if (nightVisionIlluminator != null)
            nightVisionIlluminator.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
