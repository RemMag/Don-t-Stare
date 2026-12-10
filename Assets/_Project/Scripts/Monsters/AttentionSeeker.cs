using UnityEngine;

/// <summary>Moves aside after the player maintains gaze for the configured duration.</summary>
public sealed class AttentionSeeker : Monster
{
    [Header("Activation")]
    [SerializeField, Min(0.01f)] private float requiredGazeSeconds = 1.5f;
    [SerializeField] private Collider[] blockingColliders;

    [Header("Move Aside")]
    [SerializeField] private Transform openPosition;
    [SerializeField, Min(0f)] private float moveAsideDistance = 2f;
    [SerializeField, Min(0.01f)] private float moveAsideSpeed = 2.5f;

    private static readonly int MutantIdleAnimation = Animator.StringToHash("Base Layer.idle1");
    private static readonly int MutantWalkAnimation = Animator.StringToHash("Base Layer.walk2");
    private static readonly int MutantRunAnimation = Animator.StringToHash("Base Layer.run1");
    private static readonly int MutantRageAnimation = Animator.StringToHash("Base Layer.rage");

    private Animator[] importedAnimators = System.Array.Empty<Animator>();
    private float gazeDuration;
    private bool isActivated;
    private bool isMovingAside;
    private Vector3 destination;

    protected override bool CanUseMovementAI => !isActivated && !isMovingAside;
    protected override bool ResetsPlayerOnContact => false;
    protected override float PursuitStoppingDistance => 1.45f;
    public override float GazeProgressNormalized => GazeProgress;
    public override Color GazeFeedbackColor => isActivated
        ? new Color(0.45f, 0.55f, 0.5f, 0.7f)
        : Color.Lerp(new Color(0.95f, 0.74f, 0.25f, 1f), new Color(0.25f, 0.92f, 0.55f, 1f), GazeProgress);
    public override float RadarSignature => 0.92f;
    public override float RadarDetectionRange => 23f;
    protected override float PursuitSpeedMultiplier => 1.05f;
    protected override float HearingSensitivityMultiplier => 0.8f;
    protected override float FlashlightSensitivityMultiplier => 0.8f;
    protected override float FlashEventSensitivityMultiplier => 1.2f;
    protected override float NoticeDistanceMultiplier => 0.83f;
    protected override float IdleScanAngleMultiplier => 0.65f;
    protected override float IdleScanSpeedMultiplier => 0.7f;

    private float EffectiveRequiredGazeSeconds => requiredGazeSeconds * DifficultyActivationGazeMultiplier;

    public float GazeProgress => EffectiveRequiredGazeSeconds <= 0f
        ? 1f
        : Mathf.Clamp01(gazeDuration / EffectiveRequiredGazeSeconds);

    public bool IsActivated => isActivated;

    protected override void Start()
    {
        base.Start();
        importedAnimators = GetComponentsInChildren<Animator>(true);
        PlayMutantState(MutantIdleAnimation);
    }

    public override void OnGaze()
    {
        base.OnGaze();
        if (isActivated)
        {
            return;
        }

        gazeDuration += Time.deltaTime;
        if (gazeDuration >= EffectiveRequiredGazeSeconds)
        {
            ActivateAndMoveAside();
        }
    }

    public override void OnGazeLost()
    {
        base.OnGazeLost();
        if (!isActivated)
        {
            gazeDuration = 0f;
        }
    }

    protected override void Update()
    {
        base.Update();

        if (!isMovingAside)
        {
            bool moving = !isActivated && NavigationAgent != null && NavigationAgent.enabled &&
                          NavigationAgent.isOnNavMesh && !NavigationAgent.isStopped &&
                          NavigationAgent.velocity.sqrMagnitude > 0.04f && !IsBeingGazedAt &&
                          (GameManager.Instance == null ||
                           GameManager.Instance.CurrentState == GameManager.GameState.Playing);
            PlayMutantState(moving ? (IsPursuing ? MutantRunAnimation : MutantWalkAnimation) : MutantIdleAnimation);
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        PlayMutantState(MutantWalkAnimation);
        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveAsideSpeed * Time.deltaTime);

        if ((transform.position - destination).sqrMagnitude <= 0.0001f)
        {
            isMovingAside = false;
            PlayMutantState(MutantIdleAnimation);
            if (NavigationAgent != null && !NavigationAgent.enabled)
            {
                NavigationAgent.enabled = true;
                Vector3 navMeshPosition = transform.position - Vector3.up * NavigationAgent.baseOffset;
                if (NavigationAgent.Warp(navMeshPosition) && NavigationAgent.isOnNavMesh)
                {
                    NavigationAgent.isStopped = true;
                }
            }
        }
    }

    private void PlayMutantState(int desiredState)
    {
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

    private void ActivateAndMoveAside()
    {
        isActivated = true;
        gazeDuration = EffectiveRequiredGazeSeconds;
        AudioManager.Instance?.PlayAttentionSeekerActivation(transform.position);
        PlayMutantState(MutantRageAnimation);

        Collider[] allColliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < allColliders.Length; i++)
        {
            if (allColliders[i] != null)
            {
                allColliders[i].enabled = false;
            }
        }

        if (blockingColliders != null)
        {
            for (int i = 0; i < blockingColliders.Length; i++)
            {
                if (blockingColliders[i] != null)
                {
                    blockingColliders[i].enabled = false;
                }
            }
        }

        destination = ResolveMoveAsideDestination();
        isMovingAside = (destination - transform.position).sqrMagnitude > 0.0001f;
        if (isMovingAside && NavigationAgent != null && NavigationAgent.enabled)
        {
            NavigationAgent.enabled = false;
        }
    }

    private Vector3 ResolveMoveAsideDestination()
    {
        if (openPosition != null)
        {
            return openPosition.position;
        }

        Vector3[] candidates =
        {
            transform.right,
            -transform.right,
            -transform.forward,
            transform.forward
        };

        float step = Mathf.Max(0.5f, moveAsideDistance);
        for (int i = 0; i < candidates.Length; i++)
        {
            Vector3 direction = candidates[i];
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) continue;
            direction.Normalize();

            if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, direction, step,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return transform.position + direction * step;
            }
        }

        return transform.position + transform.right * (step * 0.5f);
    }
}
