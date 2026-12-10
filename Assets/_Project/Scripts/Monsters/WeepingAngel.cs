using UnityEngine;

/// <summary>Roams while distant, hunts quickly when nearby and unseen, and freezes under the player's gaze.</summary>
[DisallowMultipleComponent]
public sealed class WeepingAngel : Monster
{
    public override Color GazeFeedbackColor => new Color(0.35f, 0.78f, 1f, 1f);
    public override float RadarSignature => 0.18f;
    public override float RadarDetectionRange => 12f;

    protected override float PursuitSpeedMultiplier => 1.45f;
    protected override float HearingSensitivityMultiplier => 1.15f;
    protected override float FlashlightSensitivityMultiplier => 1.4f;
    protected override float FlashEventSensitivityMultiplier => 1.4f;
    protected override float NoticeDistanceMultiplier => 1.83f;
    protected override float IdleScanAngleMultiplier => 1.7f;
    protected override float IdleScanSpeedMultiplier => 1.5f;
    protected override float BodySwayAngleMultiplier => 2f;
    protected override bool FreezeRotationWhenWatched => true;

    protected override void OnMovementSoundChanged(bool isMoving)
    {
        AudioManager.Instance?.SetWeepingAngelMoving(transform, isMoving);
    }
}
