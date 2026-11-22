using UnityEngine;

/// <summary>Completes the level when the player enters this trigger.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class LevelExit : MonoBehaviour
{
    private bool hasCompletedLevel;
    private ProceduralMazeController mazeController;
    private GameUIController gameUI;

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
        if (hasCompletedLevel)
        {
            return;
        }

        if (other.GetComponentInParent<PlayerController>() == null || GameManager.Instance == null)
        {
            return;
        }

        if (mazeController == null)
        {
            mazeController = FindFirstObjectByType<ProceduralMazeController>();
        }

        if (mazeController != null && !mazeController.AllOrbsCollected)
        {
            if (gameUI == null) gameUI = FindFirstObjectByType<GameUIController>();
            gameUI?.ShowExitLocked();
            return;
        }

        hasCompletedLevel = GameManager.Instance.CompleteLevel();
    }
}
