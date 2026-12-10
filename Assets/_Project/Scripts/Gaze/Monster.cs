using UnityEngine;
using UnityEngine.AI;

/// <summary>Shared gaze registration, roaming, and player-alert movement for all monsters.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CapsuleCollider))]
public abstract class Monster : MonoBehaviour, IGazeReactive
{
    [Header("Gaze Target")]
    [SerializeField] private Transform gazePoint;
    [SerializeField] private Vector3 gazeOffset = new Vector3(0f, 1f, 0f);
    [SerializeField, Min(0f)] private float gazeRadiusPixels = 18f;
    [SerializeField] private Color gazeFeedbackColor = new Color(0.2f, 0.9f, 0.55f, 1f);

    [Header("Handheld Radar")]
    [SerializeField] private bool radarDetectable = true;
    [SerializeField, Range(0f, 1f)] private float radarSignature = 0.65f;
    [SerializeField, Min(1f)] private float radarDetectionRange = 18f;

    [Header("Roaming and Pursuit")]
    [SerializeField, Min(0f)] private float roamRadius = 4f;
    [SerializeField, Min(0f)] private float roamSpeed = 1.4f;
    [SerializeField, Min(0f)] private float noticeDistance = 28f;
    [SerializeField, Min(0f)] private float pursuitSpeed = 7.2f;
    [SerializeField, Min(0.05f)] private float destinationRefreshInterval = 0.4f;
    [SerializeField, Min(0.05f)] private float perceptionCheckInterval = 0.12f;

    [Header("Hearing and Stealth")]
    [SerializeField, Min(1f)] private float hearingRange = 22f;
    [SerializeField, Range(0f, 1f)] private float minimumNoiseIntensity = 0.08f;
    [SerializeField, Range(0.25f, 2f)] private float hearingSensitivity = 1f;
    [SerializeField, Min(0.1f)] private float investigationDuration = 7f;
    [SerializeField, Min(0f)] private float investigationSearchRadius = 3.5f;
    [SerializeField, Range(0, 5)] private int investigationSearches = 2;
    [SerializeField, Min(0f)] private float hearingObstructionMultiplier = 0.45f;
    [SerializeField, Min(0f)] private float acceptedNoiseInterval = 0.45f;
    [SerializeField, Min(0f)] private float flashDetectionRange = 14f;
    [SerializeField, Range(0f, 2f)] private float flashEventSensitivity = 1f;
    [SerializeField, Min(0.1f)] private float emergencyFlashStunDuration = 1.5f;
    [SerializeField, Min(0f)] private float emergencyFlashStunCooldown = 2.5f;
    [SerializeField, Range(0f, 1f)] private float flashlightSensitivity = 0.65f;
    [SerializeField, Range(0f, 0.5f)] private float flashlightOnNoticeBonus = 0.18f;
    [SerializeField, Range(0f, 1f)] private float flashlightBeamNoticeBonus = 0.55f;

    [Header("Procedural Motion")]
    [SerializeField, Range(0f, 30f)] private float idleScanAngle = 9f;
    [SerializeField, Min(0f)] private float idleScanSpeed = 0.8f;
    [SerializeField, Range(0f, 15f)] private float bodySwayAngle = 3f;
    [SerializeField, Min(0f)] private float bodySwaySpeed = 4f;
    [SerializeField, Min(0f)] private float turnSpeed = 5f;

    private NavMeshAgent navigationAgent;
    private CapsuleCollider playerContactCollider;
    private PlayerController playerInContact;
    private GameManager progressResetManager;
    private Transform playerTarget;
    private PlayerVisibility playerVisibility;
    private NoiseEmitter noiseEmitter;
    private Vector3 roamCenter;
    private Quaternion initialRotation;
    private float nextDestinationTime;
    private float nextPerceptionCheckTime;
    private float animationPhase;
    private bool isPursuing;
    private bool playerIsVisibleAndClose;
    private bool isMovementSoundPlaying;
    private bool warnedAboutMissingNavigation;
    private float difficultySpeedMultiplier = 1f;
    private float difficultyNoticeMultiplier = 1f;
    private float difficultyHearingMultiplier = 1f;
    private float difficultyGazeGraceMultiplier = 1f;
    private float difficultyActivationGazeMultiplier = 1f;
    private float nextFootstepTime;
    private Vector3 investigationPosition;
    private float investigationExpiresAt;
    private float nextAcceptedNoiseTime;
    private int investigationSearchesRemaining;
    private bool isInvestigating;
    private bool hasInvestigationPath;
    private float flashStunnedUntil;
    private float nextFlashStunTime;

    public Vector3 GazePosition => gazePoint != null
        ? gazePoint.position
        : transform.TransformPoint(gazeOffset);

    public float GazeRadiusPixels => gazeRadiusPixels;
    public virtual Color GazeFeedbackColor => gazeFeedbackColor;
    public virtual float GazeProgressNormalized => 0f;
    public virtual bool RadarDetectable => radarDetectable;
    public virtual float RadarSignature => radarSignature;
    public virtual float RadarDetectionRange => radarDetectionRange;
    public bool IsBeingGazedAt { get; private set; }
    public bool IsPursuing => isPursuing;
    public bool IsFlashStunned => Time.time < flashStunnedUntil;

    protected NavMeshAgent NavigationAgent => navigationAgent;
    protected Collider PlayerContactCollider => playerContactCollider;
    protected Transform PlayerTarget => playerTarget;
    protected virtual float PursuitSpeedMultiplier => 1f;
    protected virtual float NoticeDistanceMultiplier => 1f;
    protected virtual float FlashlightSensitivityMultiplier => 1f;
    protected virtual float HearingSensitivityMultiplier => 1f;
    protected virtual float FlashEventSensitivityMultiplier => flashEventSensitivity;
    protected virtual bool RequiresLineOfSightToDetectPlayer => true;
    protected float EffectivePursuitSpeed => pursuitSpeed * PursuitSpeedMultiplier * difficultySpeedMultiplier;
    protected float EffectiveNoticeDistance => noticeDistance * NoticeDistanceMultiplier * difficultyNoticeMultiplier;
    protected float DifficultyGazeGraceMultiplier => difficultyGazeGraceMultiplier;
    protected float DifficultyActivationGazeMultiplier => difficultyActivationGazeMultiplier;
    protected virtual bool CanUseMovementAI => true;
    protected virtual bool ResetsPlayerOnContact => true;
    protected virtual bool FreezeRotationWhenWatched => false;
    protected virtual float PursuitStoppingDistance => 0.45f;
    protected virtual float IdleScanAngleMultiplier => 1f;
    protected virtual float IdleScanSpeedMultiplier => 1f;
    protected virtual float BodySwayAngleMultiplier => 1f;
    protected virtual float BodySwaySpeedMultiplier => 1f;
    protected float EffectiveIdleScanAngle => idleScanAngle * IdleScanAngleMultiplier;
    protected float EffectiveIdleScanSpeed => idleScanSpeed * IdleScanSpeedMultiplier;
    protected float EffectiveBodySwayAngle => bodySwayAngle * BodySwayAngleMultiplier;
    protected float EffectiveBodySwaySpeed => bodySwaySpeed * BodySwaySpeedMultiplier;

    protected virtual void Awake()
    {
        roamCenter = transform.position;
        initialRotation = transform.rotation;
        animationPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    protected virtual void OnEnable()
    {
        GazeRegistry.Register(this);
        if (ResetsPlayerOnContact)
        {
            EnsurePlayerContactCollider();
        }
        EnsureNavigationAgent();
        ConnectPlayerStealthSystems();
        SubscribeToProgressReset();
    }

    protected virtual void Start()
    {
        ConnectPlayerStealthSystems();
        SubscribeToProgressReset();
        if (navigationAgent != null && !navigationAgent.isOnNavMesh)
        {
            PlaceAgentOnNearestNavMesh();
        }

        nextDestinationTime = Time.time + Random.Range(0.2f, 1f);
    }

    protected virtual void Update()
    {
        if (navigationAgent == null || !navigationAgent.enabled || !CanUseMovementAI)
        {
            SetNavigationStopped(true);
            SetMovementSound(false);
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            SetNavigationStopped(true);
            SetMovementSound(false);
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.IsPlayerRespawnProtected)
        {
            SetNavigationStopped(true);
            SetMovementSound(false);
            return;
        }

        if (!navigationAgent.isOnNavMesh)
        {
            SetMovementSound(false);
            if (Time.time >= nextDestinationTime)
            {
                PlaceAgentOnNearestNavMesh();
                nextDestinationTime = Time.time + 1f;
            }

            return;
        }

        if (IsFlashStunned)
        {
            SetNavigationStopped(true);
            navigationAgent.velocity = Vector3.zero;
            SetMovementSound(false);
            return;
        }

        if (IsBeingGazedAt)
        {
            SetNavigationStopped(true);
            navigationAgent.velocity = Vector3.zero;
            SetMovementSound(false);
            return;
        }

        SetNavigationStopped(false);
        if (Time.time >= nextPerceptionCheckTime)
        {
            playerIsVisibleAndClose = IsPlayerCloseEnoughToPursue();
            nextPerceptionCheckTime = Time.time + perceptionCheckInterval / difficultySpeedMultiplier;
        }

        bool shouldPursue = playerIsVisibleAndClose;
        if (shouldPursue != isPursuing)
        {
            isPursuing = shouldPursue;
            navigationAgent.ResetPath();
            nextDestinationTime = 0f;
            if (isPursuing)
            {
                isInvestigating = false;
                hasInvestigationPath = false;
                AudioManager.Instance?.PlayMonsterDetection(transform.position, this);
            }
        }

        if (isPursuing)
        {
            isInvestigating = false;
            hasInvestigationPath = false;
        }
        else if (isInvestigating && Time.time >= investigationExpiresAt)
        {
            isInvestigating = false;
            hasInvestigationPath = false;
            if (navigationAgent.hasPath) navigationAgent.ResetPath();
            nextDestinationTime = 0f;
        }

        if (Time.time >= nextDestinationTime)
        {
            if (isPursuing && playerTarget != null)
            {
                navigationAgent.stoppingDistance = PursuitStoppingDistance;
                navigationAgent.speed = EffectivePursuitSpeed;
                navigationAgent.SetDestination(playerTarget.position);
                nextDestinationTime = Time.time + destinationRefreshInterval / difficultySpeedMultiplier;
            }
            else if (isInvestigating)
            {
                navigationAgent.stoppingDistance = 0.45f;
                navigationAgent.speed = roamSpeed * difficultySpeedMultiplier;
                if (!hasInvestigationPath)
                {
                    if (NavMesh.SamplePosition(investigationPosition, out NavMeshHit heardLocation,
                            hearingRange, navigationAgent.areaMask))
                    {
                        hasInvestigationPath = navigationAgent.SetDestination(heardLocation.position);
                    }

                    nextDestinationTime = Time.time + destinationRefreshInterval;
                }
                else if (!navigationAgent.pathPending &&
                         (!navigationAgent.hasPath || navigationAgent.remainingDistance <= navigationAgent.stoppingDistance))
                {
                    if (investigationSearchesRemaining > 0)
                    {
                        investigationSearchesRemaining--;
                        ChooseInvestigationSearchPoint();
                    }
                    else
                    {
                        nextDestinationTime = investigationExpiresAt;
                    }
                }
                else
                {
                    nextDestinationTime = Time.time + destinationRefreshInterval;
                }
            }
            else if (!navigationAgent.pathPending &&
                     (!navigationAgent.hasPath || navigationAgent.remainingDistance <= navigationAgent.stoppingDistance))
            {
                navigationAgent.stoppingDistance = 0.45f;
                navigationAgent.speed = roamSpeed * difficultySpeedMultiplier;
                ChooseRoamDestination();
            }
            else
            {
                nextDestinationTime = Time.time + destinationRefreshInterval / difficultySpeedMultiplier;
            }
        }

        SetMovementSound(navigationAgent.velocity.sqrMagnitude > 0.04f);
        UpdateMonsterFootsteps();
    }

    protected virtual void OnDisable()
    {
        playerInContact = null;
        if (progressResetManager != null)
        {
            progressResetManager.ProgressReset -= HandlePlayerProgressReset;
            progressResetManager = null;
        }
        DisconnectNoiseEmitter();
        GazeRegistry.Unregister(this);
        if (IsBeingGazedAt)
        {
            OnGazeLost();
        }

        SetNavigationStopped(true);
        SetMovementSound(false);
    }

    protected virtual void LateUpdate()
    {
        GameManager currentGameManager = GameManager.Instance;
        if (IsFlashStunned || navigationAgent == null || !navigationAgent.enabled || !CanUseMovementAI ||
            (currentGameManager != null &&
             (currentGameManager.CurrentState != GameManager.GameState.Playing ||
              currentGameManager.IsPlayerRespawnProtected)))
        {
            return;
        }

        if (IsBeingGazedAt && FreezeRotationWhenWatched)
        {
            return;
        }

        bool moving = navigationAgent.isOnNavMesh && navigationAgent.velocity.sqrMagnitude > 0.04f;
        Vector3 facingDirection = Vector3.zero;
        if (IsBeingGazedAt && playerTarget != null)
        {
            facingDirection = playerTarget.position - transform.position;
        }
        else if (moving)
        {
            facingDirection = navigationAgent.desiredVelocity;
        }

        facingDirection.y = 0f;
        Quaternion baseFacing = facingDirection.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(facingDirection.normalized, Vector3.up)
            : initialRotation;

        float idleScan = moving || IsBeingGazedAt
            ? 0f
            : Mathf.Sin(Time.time * EffectiveIdleScanSpeed + animationPhase) * EffectiveIdleScanAngle;
        float sway = Mathf.Sin(Time.time * EffectiveBodySwaySpeed + animationPhase) * EffectiveBodySwayAngle;
        Quaternion animatedRotation = baseFacing * Quaternion.Euler(0f, idleScan, moving ? sway : sway * 0.35f);
        transform.rotation = Quaternion.Slerp(transform.rotation, animatedRotation, turnSpeed * Time.deltaTime);
    }

    public virtual void OnGaze()
    {
        IsBeingGazedAt = true;
    }

    public virtual void OnGazeLost()
    {
        IsBeingGazedAt = false;
    }

    /// <summary>Raises movement pressure as additional monster waves arrive.</summary>
    public void SetDifficultyTier(int tier)
    {
        SetDifficultyTier(tier, GameManager.DifficultyLevel.Medium);
    }

    /// <summary>Applies the selected run difficulty plus escalating monster-wave pressure.</summary>
    public void SetDifficultyTier(int tier, GameManager.DifficultyLevel difficulty)
    {
        float baseSpeedMultiplier;
        switch (difficulty)
        {
            case GameManager.DifficultyLevel.Easy:
                baseSpeedMultiplier = 0.85f;
                difficultyNoticeMultiplier = 0.85f;
                difficultyHearingMultiplier = 0.8f;
                difficultyGazeGraceMultiplier = 1.15f;
                difficultyActivationGazeMultiplier = 0.85f;
                break;
            case GameManager.DifficultyLevel.Hard:
                baseSpeedMultiplier = 1.3f;
                difficultyNoticeMultiplier = 1.22f;
                difficultyHearingMultiplier = 1.3f;
                difficultyGazeGraceMultiplier = 0.75f;
                difficultyActivationGazeMultiplier = 1.25f;
                break;
            default:
                baseSpeedMultiplier = 1f;
                difficultyNoticeMultiplier = 1f;
                difficultyHearingMultiplier = 1f;
                difficultyGazeGraceMultiplier = 1f;
                difficultyActivationGazeMultiplier = 1f;
                break;
        }

        difficultySpeedMultiplier = baseSpeedMultiplier *
            (1f + Mathf.Clamp(tier, 0, 10) * 0.12f);
        if (navigationAgent != null && navigationAgent.enabled)
        {
            navigationAgent.speed = isPursuing
                ? EffectivePursuitSpeed
                : roamSpeed * difficultySpeedMultiplier;
        }
    }

    /// <summary>Asks the game manager to reset progress without coupling this monster to the PlayerController.</summary>
    protected bool RequestProgressReset()
    {
        return GameManager.Instance != null &&
               GameManager.Instance.RequestProgressReset(transform.position);
    }

    /// <summary>Requests the shared checkpoint reset when the player physically touches this monster.</summary>
    public void NotifyPlayerTouched(PlayerController player)
    {
        if (!ResetsPlayerOnContact || IsFlashStunned || player == null || playerInContact == player || !RequestProgressReset())
        {
            return;
        }

        playerInContact = player;
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        NotifyPlayerTouched(FindPlayer(other));
    }

    protected virtual void OnTriggerStay(Collider other)
    {
        PlayerController player = FindPlayer(other);
        if (player != null && playerInContact != player)
        {
            NotifyPlayerTouched(player);
        }
    }

    protected virtual void OnTriggerExit(Collider other)
    {
        PlayerController player = FindPlayer(other);
        if (player != null && playerInContact == player)
        {
            playerInContact = null;
        }
    }

    private static PlayerController FindPlayer(Collider other)
    {
        if (other == null) return null;
        PlayerController player = other.GetComponent<PlayerController>();
        return player != null ? player : other.GetComponentInParent<PlayerController>();
    }

    private void SubscribeToProgressReset()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || progressResetManager == manager)
        {
            return;
        }

        if (progressResetManager != null)
        {
            progressResetManager.ProgressReset -= HandlePlayerProgressReset;
        }

        progressResetManager = manager;
        progressResetManager.ProgressReset += HandlePlayerProgressReset;
    }

    private void HandlePlayerProgressReset()
    {
        playerInContact = null;
        isPursuing = false;
        playerIsVisibleAndClose = false;
        isInvestigating = false;
        hasInvestigationPath = false;
        investigationSearchesRemaining = 0;
        nextPerceptionCheckTime = Time.time + 0.5f;
        nextDestinationTime = Time.time + 0.5f;

        if (navigationAgent != null && navigationAgent.enabled && navigationAgent.isOnNavMesh)
        {
            navigationAgent.ResetPath();
            navigationAgent.isStopped = true;
        }

        SetMovementSound(false);
        OnProgressResetHandled();
    }

    /// <summary>Hook for subclasses to clear per-encounter gaze timers after a checkpoint reset.</summary>
    protected virtual void OnProgressResetHandled()
    {
    }

    private void EnsurePlayerContactCollider()
    {
        CapsuleCollider body = GetComponent<CapsuleCollider>();
        CapsuleCollider[] capsules = GetComponents<CapsuleCollider>();
        for (int i = 0; i < capsules.Length; i++)
        {
            if (capsules[i] != body && capsules[i].isTrigger)
            {
                playerContactCollider = capsules[i];
                break;
            }
        }

        if (playerContactCollider == null && body != null && body.isTrigger)
        {
            playerContactCollider = body;
        }

        if (playerContactCollider == null)
        {
            playerContactCollider = gameObject.AddComponent<CapsuleCollider>();
        }

        if (body != null && playerContactCollider != body)
        {
            playerContactCollider.center = body.center;
            playerContactCollider.radius = body.radius;
            playerContactCollider.height = body.height;
            playerContactCollider.direction = body.direction;
        }

        playerContactCollider.isTrigger = true;
        playerContactCollider.enabled = true;
    }

    /// <summary>Called only when this monster's navigation starts or stops.</summary>
    protected virtual void OnMovementSoundChanged(bool isMoving)
    {
    }

    private void EnsureNavigationAgent()
    {
        navigationAgent = GetComponent<NavMeshAgent>();
        if (navigationAgent == null)
        {
            navigationAgent = gameObject.AddComponent<NavMeshAgent>();
        }

        navigationAgent.updatePosition = true;
        navigationAgent.updateRotation = false;
        navigationAgent.speed = roamSpeed * difficultySpeedMultiplier;
        navigationAgent.acceleration = 16f;
        navigationAgent.angularSpeed = 360f;
        navigationAgent.stoppingDistance = 0.45f;
        navigationAgent.autoBraking = true;

        Physics.SyncTransforms();
        Collider bodyCollider = GetComponent<Collider>();
        if (bodyCollider == null)
        {
            bodyCollider = GetComponentInChildren<Collider>();
        }

        if (bodyCollider != null && bodyCollider.bounds.size.y > 0.01f)
        {
            navigationAgent.radius = Mathf.Max(0.2f, Mathf.Min(bodyCollider.bounds.extents.x, bodyCollider.bounds.extents.z));
            navigationAgent.height = Mathf.Max(1f, bodyCollider.bounds.size.y);
            navigationAgent.baseOffset = Mathf.Max(0f, transform.position.y - bodyCollider.bounds.min.y);
        }
    }

    private void PlaceAgentOnNearestNavMesh()
    {
        if (navigationAgent == null || !navigationAgent.enabled)
        {
            return;
        }

        float sampleDistance = Mathf.Max(2f, navigationAgent.height * 1.5f);
        Vector3 navMeshPosition = transform.position - Vector3.up * navigationAgent.baseOffset;
        if (NavMesh.SamplePosition(navMeshPosition, out NavMeshHit hit, sampleDistance, navigationAgent.areaMask))
        {
            if (navigationAgent.Warp(hit.position))
            {
                roamCenter = hit.position + Vector3.up * navigationAgent.baseOffset;
            }
        }
        else if (!warnedAboutMissingNavigation)
        {
            Debug.LogWarning(
                $"{name} could not find a NavMesh. Run Tools > Don't Stare! > Setup Monster Navigation and bake the level.", this);
            warnedAboutMissingNavigation = true;
        }
    }

    private bool IsPlayerCloseEnoughToPursue()
    {
        if (playerTarget == null || EffectiveNoticeDistance <= 0f)
        {
            return false;
        }

        float noticeRange = EffectiveNoticeDistance;
        if (playerVisibility != null)
        {
            float stanceExposure = Mathf.Clamp(playerVisibility.ExposureMultiplier, 0.35f, 1.5f);
            float lightBonus = 0f;
            if (playerVisibility.FlashlightIsOn)
                lightBonus += flashlightSensitivity * flashlightOnNoticeBonus * FlashlightSensitivityMultiplier;
            if (playerVisibility.IsIlluminating(transform))
                lightBonus += flashlightSensitivity * flashlightBeamNoticeBonus * FlashlightSensitivityMultiplier;
            noticeRange *= stanceExposure * (1f + Mathf.Clamp(lightBonus, 0f, 0.35f));
        }

        Vector3 offset = playerTarget.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > noticeRange * noticeRange)
        {
            return false;
        }

        if (!RequiresLineOfSightToDetectPlayer)
        {
            return true;
        }

        Vector3 eyePosition = GazePosition;
        Vector3 playerLookPoint = playerTarget.position + Vector3.up * 1.2f;
        Vector3 sightLine = playerLookPoint - eyePosition;
        if (!Physics.Raycast(
            eyePosition,
            sightLine.normalized,
            out RaycastHit hit,
            sightLine.magnitude,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget);
    }

    private void ConnectPlayerStealthSystems()
    {
        if (noiseEmitter != null)
            noiseEmitter.NoiseEmitted -= HandleNoiseHeard;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        playerTarget = player != null ? player.transform : null;
        playerVisibility = player != null ? player.GetComponent<PlayerVisibility>() : null;
        noiseEmitter = player != null ? player.GetComponent<NoiseEmitter>() : null;
        if (noiseEmitter != null)
            noiseEmitter.NoiseEmitted += HandleNoiseHeard;
    }

    private void DisconnectNoiseEmitter()
    {
        if (noiseEmitter != null)
            noiseEmitter.NoiseEmitted -= HandleNoiseHeard;
    }

    private void HandleNoiseHeard(Vector3 sourcePosition, float intensity)
    {
        if (isPursuing || intensity < minimumNoiseIntensity ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing) ||
            Time.time < nextAcceptedNoiseTime)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, sourcePosition);
        float audibleRange = hearingRange * intensity * hearingSensitivity * HearingSensitivityMultiplier *
                             difficultyHearingMultiplier;
        Vector3 sourceEarPosition = sourcePosition + Vector3.up * 0.75f;
        Vector3 listenerPosition = GazePosition;
        if (Physics.Linecast(sourceEarPosition, listenerPosition, out RaycastHit obstruction,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            obstruction.transform != transform && !obstruction.transform.IsChildOf(transform))
        {
            audibleRange *= hearingObstructionMultiplier;
        }

        if (distance > audibleRange) return;

        nextAcceptedNoiseTime = Time.time + acceptedNoiseInterval;
        BeginInvestigation(sourcePosition);
    }

    /// <summary>Investigates a visible emergency flash when close enough and not occluded.</summary>
    public bool NoticeEmergencyFlash(Vector3 flashPosition, Vector3 approximatePosition, float deviceRange,
        Vector3 beamDirection, float beamAngle)
    {
        if (!isActiveAndEnabled || FlashEventSensitivityMultiplier <= 0f ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing))
        {
            return false;
        }

        Vector3 offset = GazePosition - flashPosition;
        float distance = offset.magnitude;
        float detectionRange = Mathf.Min(deviceRange,
            flashDetectionRange * FlashEventSensitivityMultiplier * difficultyHearingMultiplier);
        if (distance > detectionRange || distance <= 0.01f ||
            Vector3.Angle(beamDirection, offset) > beamAngle * 0.5f)
            return false;

        if (Physics.Raycast(flashPosition, offset / distance, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            hit.transform != transform && !hit.transform.IsChildOf(transform))
        {
            return false;
        }

        if (isPursuing)
        {
            if (Time.time >= nextFlashStunTime)
                StunFromEmergencyFlash();
            return true;
        }

        nextAcceptedNoiseTime = Time.time + acceptedNoiseInterval;
        BeginInvestigation(approximatePosition);
        return true;
    }

    private void StunFromEmergencyFlash()
    {
        flashStunnedUntil = Time.time + emergencyFlashStunDuration;
        nextFlashStunTime = flashStunnedUntil + emergencyFlashStunCooldown;
        isInvestigating = false;
        hasInvestigationPath = false;
        nextDestinationTime = 0f;
        if (navigationAgent != null && navigationAgent.enabled && navigationAgent.isOnNavMesh)
        {
            navigationAgent.ResetPath();
            SetNavigationStopped(true);
        }
        SetMovementSound(false);
    }

    private void BeginInvestigation(Vector3 position)
    {
        investigationPosition = position;
        investigationExpiresAt = Time.time + investigationDuration;
        investigationSearchesRemaining = investigationSearches;
        isInvestigating = true;
        hasInvestigationPath = false;
        nextDestinationTime = 0f;
        if (navigationAgent != null && navigationAgent.enabled && navigationAgent.isOnNavMesh &&
            !IsBeingGazedAt)
        {
            navigationAgent.ResetPath();
        }
    }

    private void ChooseInvestigationSearchPoint()
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * investigationSearchRadius;
            Vector3 candidate = investigationPosition + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, navigationAgent.areaMask) &&
                navigationAgent.SetDestination(hit.position))
            {
                nextDestinationTime = Time.time + destinationRefreshInterval;
                return;
            }
        }

        nextDestinationTime = Time.time + destinationRefreshInterval;
    }

    private void ChooseRoamDestination()
    {
        nextDestinationTime = Time.time + Random.Range(1.2f, 2.8f) / difficultySpeedMultiplier;
        if (roamRadius <= 0f)
        {
            return;
        }

        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * roamRadius;
            Vector3 candidate = roamCenter + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, navigationAgent.areaMask) &&
                navigationAgent.SetDestination(hit.position))
            {
                return;
            }
        }
    }

    private void SetNavigationStopped(bool stopped)
    {
        if (navigationAgent != null && navigationAgent.enabled && navigationAgent.isOnNavMesh)
        {
            navigationAgent.isStopped = stopped;
        }
    }

    private void SetMovementSound(bool isMoving)
    {
        if (isMovementSoundPlaying == isMoving)
        {
            return;
        }

        isMovementSoundPlaying = isMoving;
        OnMovementSoundChanged(isMoving);
    }

    private void UpdateMonsterFootsteps()
    {
        float speed = navigationAgent.velocity.magnitude;
        if (speed < 0.2f)
        {
            nextFootstepTime = Mathf.Min(nextFootstepTime, Time.time + 0.12f);
            return;
        }

        if (Time.time < nextFootstepTime) return;
        AudioManager.Instance?.PlayMonsterFootstep(transform.position, this, isPursuing);
        float interval = Mathf.Clamp(0.75f / Mathf.Max(0.1f, speed), 0.2f, 0.58f);
        nextFootstepTime = Time.time + interval;
    }
}
