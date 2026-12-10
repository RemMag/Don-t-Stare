using UnityEngine;

/// <summary>Resets player progress immediately when Medusa is watched.</summary>
public sealed class Medusa : Monster
{
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.Demon|Idle1");
    private static readonly int WalkAnimation = Animator.StringToHash("Base Layer.Demon|Walk2");

    private Animator[] importedAnimators = new Animator[0];
    private bool resetRequestedForCurrentGaze;

    public override Color GazeFeedbackColor => new Color(1f, 0.12f, 0.16f, 1f);
    public override float RadarSignature => 0.3f;
    public override float RadarDetectionRange => 15f;
    protected override float FlashlightSensitivityMultiplier => 1.25f;
    protected override float FlashEventSensitivityMultiplier => 0.75f;
    protected override float PursuitSpeedMultiplier => 1.2f;
    protected override float HearingSensitivityMultiplier => 0.8f;
    protected override float NoticeDistanceMultiplier => 1.17f;
    protected override float IdleScanAngleMultiplier => 1.6f;
    protected override float IdleScanSpeedMultiplier => 0.7f;

    protected override void Start()
    {
        base.Start();
        importedAnimators = GetComponentsInChildren<Animator>(true);
        SetLocomotionAnimation(false);
    }

    protected override void Update()
    {
        base.Update();

        bool isWalking = NavigationAgent != null && NavigationAgent.enabled && NavigationAgent.isOnNavMesh &&
                         !NavigationAgent.isStopped && NavigationAgent.velocity.sqrMagnitude > 0.04f &&
                         !IsBeingGazedAt &&
                         (GameManager.Instance == null ||
                          GameManager.Instance.CurrentState == GameManager.GameState.Playing);
        SetLocomotionAnimation(isWalking);
    }

    private void SetLocomotionAnimation(bool isWalking)
    {
        int desiredState = isWalking ? WalkAnimation : IdleAnimation;
        for (int i = 0; i < importedAnimators.Length; i++)
        {
            Animator animator = importedAnimators[i];
            if (animator == null || !animator.enabled || animator.runtimeAnimatorController == null ||
                !animator.HasState(0, desiredState))
            {
                continue;
            }

            animator.applyRootMotion = false;
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            bool stateMatches = current.fullPathHash == desiredState;
            if (animator.IsInTransition(0))
            {
                stateMatches &= animator.GetNextAnimatorStateInfo(0).fullPathHash == desiredState;
            }

            if (!stateMatches)
            {
                animator.Play(desiredState, 0, 0f);
            }
        }
    }

    public override void OnGaze()
    {
        base.OnGaze();
        if (resetRequestedForCurrentGaze)
        {
            return;
        }

        resetRequestedForCurrentGaze = RequestProgressReset();
        if (resetRequestedForCurrentGaze)
        {
            AudioManager.Instance?.PlayMedusaEncounter(transform.position);
        }
    }

    public override void OnGazeLost()
    {
        base.OnGazeLost();

        // Keep the hazard from repeatedly resetting during the same continuous gaze
        // while the player is in the short reset animation.
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Resetting)
        {
            resetRequestedForCurrentGaze = false;
        }
    }

    protected override void OnProgressResetHandled()
    {
        resetRequestedForCurrentGaze = false;
    }
}
