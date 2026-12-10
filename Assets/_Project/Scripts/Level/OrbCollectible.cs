using UnityEngine;

/// <summary>A glowing collectible that advances the active maze's orb objective.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider))]
public sealed class OrbCollectible : MonoBehaviour, IInteractable
{
    private ProceduralMazeController mazeController;
    private Vector3 initialScale;
    private float animationPhase;

    public bool IsCollected { get; private set; }
    public string InteractionPrompt => "Press E to collect the signal orb.";

    /// <summary>Connects this collectible to its maze owner.</summary>
    public void Configure(ProceduralMazeController owner)
    {
        mazeController = owner;
        initialScale = transform.localScale;
        animationPhase = Random.Range(0f, Mathf.PI * 2f);
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            sphere.isTrigger = true;
            sphere.radius = Mathf.Max(sphere.radius, 0.85f);
        }
    }

    private void Update()
    {
        if (IsCollected)
        {
            return;
        }

        transform.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
        float pulse = 1f + Mathf.Sin(Time.time * 2.4f + animationPhase) * 0.08f;
        transform.localScale = initialScale * pulse;
    }

    public void Interact(PlayerController player)
    {
        if (IsCollected || mazeController == null)
        {
            return;
        }

        mazeController.CollectOrb(this);
    }

    /// <summary>Prevents this orb from being counted more than once.</summary>
    public bool TryMarkCollected()
    {
        if (IsCollected)
        {
            return false;
        }

        IsCollected = true;
        return true;
    }
}
