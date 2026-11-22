using UnityEngine;

/// <summary>Contract for objects that react while inside the player's gaze.</summary>
public interface IGazeReactive
{
    /// <summary>World position projected to screen space for gaze detection.</summary>
    Vector3 GazePosition { get; }

    /// <summary>Extra screen-space radius, in pixels, for this target.</summary>
    float GazeRadiusPixels { get; }

    /// <summary>Reticle color to display while this target is being watched.</summary>
    Color GazeFeedbackColor { get; }

    /// <summary>Called every frame while this target is the active gaze target.</summary>
    void OnGaze();

    /// <summary>Called once when this target stops being the active gaze target.</summary>
    void OnGazeLost();
}
