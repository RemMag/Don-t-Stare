using UnityEngine;

/// <summary>Resets progress if the player keeps the reticle on the ghost too long.</summary>
public sealed class ShyGhost : Monster
{
    [SerializeField, Min(0.01f)] private float resetAfterSeconds = 0.15f;

    private float gazeDuration;
    private bool resetRequestedForCurrentGaze;

    public override Color GazeFeedbackColor => new Color(1f, 0.58f, 0.16f, 1f);
    public override float RadarSignature => 0.58f;
    public override float RadarDetectionRange => 18f;
    protected override float FlashlightSensitivityMultiplier => 0.65f;
    protected override float FlashEventSensitivityMultiplier => 0.55f;
    protected override float PursuitSpeedMultiplier => 1.4f;
    protected override float HearingSensitivityMultiplier => 1.25f;
    protected override float NoticeDistanceMultiplier => 1.33f;
    protected override float IdleScanAngleMultiplier => 1.8f;
    protected override float IdleScanSpeedMultiplier => 1.6f;
    protected override float BodySwayAngleMultiplier => 1.8f;
    public float GazeDuration => gazeDuration;
    public float ResetAfterSeconds => resetAfterSeconds * DifficultyGazeGraceMultiplier;

    public override void OnGaze()
    {
        bool wasBeingGazedAt = IsBeingGazedAt;
        base.OnGaze();
        if (!wasBeingGazedAt)
        {
            AudioManager.Instance?.PlayGhostEncounter(transform.position);
        }

        if (resetRequestedForCurrentGaze)
        {
            return;
        }

        gazeDuration += Time.deltaTime;
        if (gazeDuration >= ResetAfterSeconds)
        {
            resetRequestedForCurrentGaze = RequestProgressReset();
        }
    }

    public override void OnGazeLost()
    {
        base.OnGazeLost();
        gazeDuration = 0f;

        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Resetting)
        {
            resetRequestedForCurrentGaze = false;
        }
    }

    protected override void OnProgressResetHandled()
    {
        gazeDuration = 0f;
        resetRequestedForCurrentGaze = false;
    }
}
