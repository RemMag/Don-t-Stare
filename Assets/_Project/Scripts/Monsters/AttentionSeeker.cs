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

    private float gazeDuration;
    private bool isActivated;
    private bool isMovingAside;
    private Vector3 destination;

    protected override bool CanUseMovementAI => !isActivated && !isMovingAside;
    public override float RadarSignature => 0.92f;
    public override float RadarDetectionRange => 23f;
    protected override float PursuitSpeedMultiplier => 1.05f;
    protected override float HearingSensitivityMultiplier => 0.8f;
    protected override float FlashlightSensitivityMultiplier => 0.8f;
    protected override float FlashEventSensitivityMultiplier => 1.2f;
    protected override float NoticeDistanceMultiplier => 0.83f;
    protected override float IdleScanAngleMultiplier => 0.65f;
    protected override float IdleScanSpeedMultiplier => 0.7f;

    public float GazeProgress => requiredGazeSeconds <= 0f
        ? 1f
        : Mathf.Clamp01(gazeDuration / requiredGazeSeconds);

    public bool IsActivated => isActivated;

    public override void OnGaze()
    {
        base.OnGaze();
        if (isActivated)
        {
            return;
        }

        gazeDuration += Time.deltaTime;
        if (gazeDuration >= requiredGazeSeconds)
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

        if (!isMovingAside ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing))
        {
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveAsideSpeed * Time.deltaTime);

        if ((transform.position - destination).sqrMagnitude <= 0.0001f)
        {
            isMovingAside = false;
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

    private void ActivateAndMoveAside()
    {
        isActivated = true;
        gazeDuration = requiredGazeSeconds;
        AudioManager.Instance?.PlayAttentionSeekerActivation(transform.position);

        if (blockingColliders == null || blockingColliders.Length == 0)
        {
            blockingColliders = GetComponentsInChildren<Collider>();
        }

        for (int i = 0; i < blockingColliders.Length; i++)
        {
            if (blockingColliders[i] != null && blockingColliders[i] != PlayerContactCollider)
            {
                blockingColliders[i].enabled = false;
            }
        }

        destination = openPosition != null
            ? openPosition.position
            : transform.position + transform.right * moveAsideDistance;
        isMovingAside = (destination - transform.position).sqrMagnitude > 0.0001f;
        if (isMovingAside && NavigationAgent != null && NavigationAgent.enabled)
        {
            NavigationAgent.enabled = false;
        }
    }
}
