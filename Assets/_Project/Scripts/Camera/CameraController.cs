using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Places the camera at the player's eyes and applies first-person mouse look.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string lookActionName = "Look";
    [SerializeField] private string flashlightActionName = "Flashlight";
    [SerializeField, Min(0f)] private float eyeHeight = 1.6f;
    [SerializeField, Min(0.2f)] private float crouchedEyeHeight = 1.05f;
    [SerializeField, Min(0.1f)] private float eyeHeightTransitionSpeed = 8f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [SerializeField, Range(1f, 89f)] private float maxLookAngle = 85f;
    [SerializeField] private bool lockCursor = true;

    [Header("Flashlight")]
    [SerializeField] private bool flashlightStartsOn = true;
    [SerializeField] private Vector3 flashlightLocalPosition = new Vector3(0f, -0.08f, 0.12f);
    [SerializeField, Min(0.1f)] private float flashlightIntensity = 15f;
    [SerializeField, Min(1f)] private float flashlightRange = 30f;
    [SerializeField, Range(10f, 100f)] private float flashlightSpotAngle = 65f;
    [SerializeField, Range(0.1f, 1f)] private float flashlightInnerAngleRatio = 0.55f;
    [SerializeField] private Color flashlightColor = new Color(1f, 0.88f, 0.72f);
    [SerializeField] private LightShadows flashlightShadows = LightShadows.Soft;

    [Header("Flashlight Battery and Low-Battery Flicker")]
    [SerializeField, Min(30f)] private float flashlightBatteryLifeSeconds = 240f;
    [SerializeField, Range(0f, 0.5f)] private float lowBatteryThreshold = 0.14f;
    [SerializeField, Range(0.2f, 1f)] private float lowBatteryIntensityMultiplier = 0.75f;
    [SerializeField] private bool enableLowBatteryFlicker = true;
    [SerializeField, Range(0.02f, 0.2f)] private float flickerDuration = 0.08f;
    [SerializeField, Min(3f)] private float minimumFlickerInterval = 14f;
    [SerializeField, Min(4f)] private float maximumFlickerInterval = 24f;
    [SerializeField, Range(0.2f, 0.8f)] private float flickerIntensityMultiplier = 0.55f;

    private InputAction lookAction;
    private InputAction flashlightAction;
    private Light flashlight;
    private float yaw;
    private float pitch;
    private float currentEyeHeight;
    private float batteryRemainingSeconds;
    private float nextFlickerTime;
    private float flickerEndsAt;
    private PlayerController playerController;
    private bool uiPointerRequested;

    public InputActionAsset InputActions => inputActions;
    public bool UiPointerRequested => uiPointerRequested;
    public bool FlashlightIsOn => flashlight != null && flashlight.enabled && batteryRemainingSeconds > 0f;
    public float FlashlightBatteryNormalized => flashlightBatteryLifeSeconds > 0f
        ? Mathf.Clamp01(batteryRemainingSeconds / flashlightBatteryLifeSeconds)
        : 0f;
    public float LowBatteryThresholdNormalized => lowBatteryThreshold;

    private void Awake()
    {
        batteryRemainingSeconds = flashlightBatteryLifeSeconds;
    }

    private void OnEnable()
    {
        lookAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(lookActionName, false)
            : null;
        flashlightAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(flashlightActionName, false)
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
    }

    private void Start()
    {
        CreateFlashlight();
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
        transform.position = target.position + Vector3.up * currentEyeHeight;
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

    /// <summary>Refills a fraction of the lamp charge without automatically turning it on.</summary>
    public void RechargeFlashlightBattery(float normalizedCharge)
    {
        if (normalizedCharge <= 0f || flashlightBatteryLifeSeconds <= 0f) return;
        batteryRemainingSeconds = Mathf.Min(flashlightBatteryLifeSeconds,
            batteryRemainingSeconds + flashlightBatteryLifeSeconds * normalizedCharge);
        ApplyFlashlightIntensity();
    }

    /// <summary>Restores the lamp for a newly generated attempt.</summary>
    public void ResetFlashlightBattery()
    {
        batteryRemainingSeconds = flashlightBatteryLifeSeconds;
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

        batteryRemainingSeconds = Mathf.Max(0f, batteryRemainingSeconds - Time.deltaTime);
        if (batteryRemainingSeconds <= 0f)
        {
            flashlight.enabled = false;
            flickerEndsAt = 0f;
            ApplyFlashlightIntensity();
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
        flashlight.intensity = Time.time < flickerEndsAt
            ? lowPowerIntensity * flickerIntensityMultiplier
            : lowPowerIntensity;
    }

    private void ApplyFlashlightIntensity()
    {
        if (flashlight == null) return;
        flashlight.intensity = FlashlightBatteryNormalized <= lowBatteryThreshold
            ? flashlightIntensity * lowBatteryIntensityMultiplier
            : flashlightIntensity;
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
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
