using UnityEngine;

/// <summary>Describes how visible the player is from movement stance and flashlight use.</summary>
[DisallowMultipleComponent]
public sealed class PlayerVisibility : MonoBehaviour
{
    [SerializeField, Range(0.2f, 1f)] private float crouchingVisibilityMultiplier = 0.62f;
    [SerializeField, Range(1f, 1.5f)] private float sprintVisibilityMultiplier = 1.12f;
    [SerializeField, Range(1f, 1.5f)] private float flashExposureMultiplier = 1.35f;

    private PlayerController playerController;
    private CameraController cameraController;
    private float flashExposureEndsAt;

    /// <summary>Exposure multiplier used by monster vision; crouching lowers it but never hides the player.</summary>
    public float ExposureMultiplier
    {
        get
        {
            float exposure = playerController != null && playerController.IsCrouching
                ? crouchingVisibilityMultiplier
                : 1f;
            if (playerController != null && playerController.IsSprinting)
                exposure *= sprintVisibilityMultiplier;
            if (Time.time < flashExposureEndsAt)
                exposure = Mathf.Max(exposure, flashExposureMultiplier);
            return exposure;
        }
    }

    public bool FlashlightIsOn => cameraController != null && cameraController.FlashlightIsOn;
    public bool NightVisionIsOn => cameraController != null && cameraController.NightVisionIsOn;
    public float FlashlightBatteryNormalized => cameraController != null
        ? cameraController.FlashlightBatteryNormalized
        : 0f;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    private void Start()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        cameraController = FindFirstObjectByType<CameraController>();
    }

    /// <summary>Returns true when the player's active beam reaches the supplied target without an obstruction.</summary>
    public bool IsIlluminating(Transform target)
    {
        return target != null && cameraController != null && cameraController.FlashlightIlluminates(target);
    }

    /// <summary>Recharges the player's flashlight through its camera-owned controller.</summary>
    public void RechargeFlashlight(float normalizedCharge)
    {
        cameraController?.RechargeFlashlightBattery(normalizedCharge);
    }

    /// <summary>Refills the flashlight at the start of a new maze attempt.</summary>
    public void ResetFlashlightBattery()
    {
        cameraController?.ResetFlashlightBattery();
    }

    /// <summary>Makes the player easier to see briefly after a bright emergency flash.</summary>
    public void ExposeToFlash(float duration)
    {
        if (duration <= 0f) return;
        flashExposureEndsAt = Mathf.Max(flashExposureEndsAt, Time.time + duration);
    }
}
