using UnityEngine;

/// <summary>Opens a room supply crate and restores a small amount of flashlight charge.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class SupplyCrateInteractable : MonoBehaviour, IInteractable
{
    [SerializeField, Range(0f, 1f)] private float flashlightRecharge = 0.22f;

    private GameObject closedVisual;
    private GameObject openedVisual;
    private Collider interactionCollider;
    private bool isOpened;

    public string InteractionPrompt => isOpened ? string.Empty : "Press E to open the crate.";

    /// <summary>Connects the crate's two visual states, trigger, and flashlight reward.</summary>
    public void Configure(
        GameObject closedState,
        GameObject openedState,
        Collider trigger,
        float rechargeAmount)
    {
        closedVisual = closedState;
        openedVisual = openedState;
        interactionCollider = trigger;
        flashlightRecharge = Mathf.Clamp01(rechargeAmount);
        isOpened = false;
    }

    /// <summary>Opens the crate once and recharges the player's existing flashlight system.</summary>
    public void Interact(PlayerController player)
    {
        if (isOpened)
        {
            return;
        }

        isOpened = true;
        if (closedVisual != null) closedVisual.SetActive(false);
        if (openedVisual != null) openedVisual.SetActive(true);
        if (interactionCollider != null) interactionCollider.enabled = false;

        if (player != null)
        {
            player.GetComponent<PlayerVisibility>()?.RechargeFlashlight(flashlightRecharge);
        }
    }
}
