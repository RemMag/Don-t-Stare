using UnityEngine;

/// <summary>A collectible cell that restores charges to the player's emergency flash device.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider))]
public sealed class EmergencyFlashCell : MonoBehaviour, IInteractable
{
    [SerializeField, Min(1)] private int chargeAmount = 3;

    private Vector3 initialScale;
    private float animationPhase;
    private bool collected;

    public string InteractionPrompt => $"Press E to collect flash cells (+{chargeAmount}).";

    /// <summary>Sets the number of emergency flash charges this pickup restores.</summary>
    public void Configure(int charges)
    {
        chargeAmount = Mathf.Max(1, charges);
        initialScale = transform.localScale;
        animationPhase = Random.Range(0f, Mathf.PI * 2f);

        SphereCollider pickupCollider = GetComponent<SphereCollider>();
        if (pickupCollider != null)
        {
            pickupCollider.isTrigger = true;
            pickupCollider.radius = 0.9f;
        }
    }

    private void Update()
    {
        if (collected) return;

        transform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
        float pulse = 1f + Mathf.Sin(Time.time * 2.8f + animationPhase) * 0.06f;
        transform.localScale = initialScale * pulse;
    }

    /// <summary>Restores charges and removes the pickup only when charge was added.</summary>
    public void Interact(PlayerController player)
    {
        if (collected || player == null) return;

        EmergencyFlashDevice device = player.GetComponent<EmergencyFlashDevice>();
        if (device == null) return;

        int restored = device.Recharge(chargeAmount);
        GameUIController ui = FindFirstObjectByType<GameUIController>();
        if (restored <= 0)
        {
            ui?.ShowPickupNotification("FLASH DEVICE FULL");
            return;
        }

        collected = true;
        ui?.ShowPickupNotification($"FLASH CELLS +{restored}  /  {device.RemainingCharges:00}");
        Destroy(gameObject);
    }
}
