/// <summary>Describes an object the player can use from the first-person view.</summary>
public interface IInteractable
{
    /// <summary>Short action text shown in the interaction prompt.</summary>
    string InteractionPrompt { get; }

    /// <summary>Called when the player presses the interact action while targeting this object.</summary>
    void Interact(PlayerController player);
}
