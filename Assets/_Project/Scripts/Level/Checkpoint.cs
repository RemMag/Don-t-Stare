using UnityEngine;

/// <summary>Updates the player's respawn location when they enter this trigger.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class Checkpoint : MonoBehaviour
{
    [SerializeField] private string checkpointName = "Checkpoint";
    [SerializeField] private Transform respawnPoint;
    [SerializeField, Range(0f, 1f)] private float progressValue = 0.5f;

    private bool hasActivated;

    /// <summary>Sets this checkpoint's name, respawn target, and progress for generated levels.</summary>
    public void Configure(string displayName, Transform target, float progress)
    {
        checkpointName = string.IsNullOrWhiteSpace(displayName) ? "Checkpoint" : displayName;
        respawnPoint = target;
        progressValue = Mathf.Clamp01(progress);
        hasActivated = false;
    }

    private void Reset()
    {
        Collider trigger = GetComponent<Collider>();
        if (trigger != null)
        {
            trigger.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasActivated)
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        Transform point = respawnPoint != null ? respawnPoint : transform;
        player.SetCheckpoint(point.position, point.rotation);
        hasActivated = true;

        if (gameManager != null)
        {
            gameManager.NotifyCheckpointReached(checkpointName, progressValue);
        }
    }
}
