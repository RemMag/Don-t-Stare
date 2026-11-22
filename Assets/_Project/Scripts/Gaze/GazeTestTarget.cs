using UnityEngine;

/// <summary>Temporary Phase 2 target that reports gaze enter/exit in the Console.</summary>
public sealed class GazeTestTarget : Monster
{
    public override void OnGaze()
    {
        bool wasBeingGazedAt = IsBeingGazedAt;
        base.OnGaze();

        if (!wasBeingGazedAt)
        {
            Debug.Log($"Gaze started on {name}.", this);
        }
    }

    public override void OnGazeLost()
    {
        bool wasBeingGazedAt = IsBeingGazedAt;
        base.OnGazeLost();

        if (wasBeingGazedAt)
        {
            Debug.Log($"Gaze ended on {name}.", this);
        }
    }
}
