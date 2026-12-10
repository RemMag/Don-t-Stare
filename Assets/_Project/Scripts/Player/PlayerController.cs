using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Moves a grounded player using the New Input System and a CharacterController.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController), typeof(NoiseEmitter), typeof(PlayerVisibility))]
public sealed class PlayerController : MonoBehaviour
{
    public enum PlayerState { Normal, Walking, Running, Crouching, Interacting, Hiding, Dead }

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string moveActionName = "Move";
    [SerializeField] private string sprintActionName = "Sprint";
    [SerializeField] private string crouchActionName = "Crouch";

    [Header("Movement")]
    [SerializeField, Min(0f)] private float movementSpeed = 4f;
    [SerializeField, Min(0.1f)] private float acceleration = 18f;
    [SerializeField, Min(0.1f)] private float deceleration = 24f;
    [SerializeField, Min(1f)] private float sprintSpeedMultiplier = 1.7f;
    [SerializeField, Range(0.2f, 1f)] private float crouchSpeedMultiplier = 0.55f;
    [SerializeField, Range(0.3f, 1f)] private float crouchHeightMultiplier = 0.55f;
    [SerializeField, Min(0.1f)] private float maximumStamina = 5f;
    [SerializeField, Min(0.1f)] private float staminaDrainPerSecond = 1f;
    [SerializeField, Min(0.1f)] private float staminaRegenerationPerSecond = 0.8f;
    [SerializeField, Min(0f)] private float staminaRegenerationDelay = 0.75f;
    [SerializeField] private float gravity = -20f;
    [SerializeField, Min(0.05f)] private float footstepInterval = 0.42f;
    [SerializeField, Min(1f)] private float crouchedFootstepIntervalMultiplier = 1.35f;

    [Header("Fall Recovery")]
    [SerializeField, Min(1f)] private float fallRecoveryHeight = 8f;
    [SerializeField, Min(0f)] private float floorProbeStartHeight = 5f;
    [SerializeField, Min(0.1f)] private float floorProbeDistance = 12f;

    [Header("Footstep Surface Detection")]
    [SerializeField, Min(0f)] private float surfaceProbeHeight = 0.28f;
    [SerializeField, Min(0.1f)] private float surfaceProbeDistance = 0.75f;

    private CharacterController characterController;
    private CameraController cachedCameraController;
    private NoiseEmitter noiseEmitter;
    private InputAction moveAction;
    private InputAction sprintAction;
    private InputAction crouchAction;
    private float verticalVelocity;
    private Vector3 checkpointPosition;
    private Vector3 runStartPosition;
    private Quaternion checkpointRotation;
    private Quaternion runStartRotation;
    private GameManager subscribedGameManager;
    private float footstepTimer;
    private float currentStamina;
    private float regenerationDelayRemaining;
    private bool staminaDepleted;
    private bool uiInputSuppressed;
    private Vector3 horizontalVelocity;
    private float standingHeight;
    private Vector3 standingCenter;
    private bool isCrouching;
    private bool isHiding;
    private bool isDead;
    private float interactingUntil;
    private readonly Collider[] standCheckBuffer = new Collider[12];

    public float StaminaNormalized => maximumStamina > 0f
        ? Mathf.Clamp01(currentStamina / maximumStamina)
        : 0f;
    public Vector3 RespawnPosition => checkpointPosition;
    public bool UiInputSuppressed => uiInputSuppressed;
    public bool IsSprinting { get; private set; }
    public bool IsCrouching => isCrouching;
    public NoiseEmitter NoiseEmitter => noiseEmitter;
    public PlayerState CurrentState { get; private set; } = PlayerState.Normal;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        cachedCameraController = FindFirstObjectByType<CameraController>();
        noiseEmitter = GetComponent<NoiseEmitter>();
        standingHeight = characterController.height;
        standingCenter = characterController.center;
        checkpointPosition = transform.position;
        checkpointRotation = transform.rotation;
        currentStamina = maximumStamina;

        if (GetComponent<PlayerLocomotionAnimator>() == null)
            gameObject.AddComponent<PlayerLocomotionAnimator>();
    }

    private void OnEnable()
    {
        SubscribeToGameManager();

        moveAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(moveActionName, false)
            : null;
        sprintAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(sprintActionName, false)
            : null;
        crouchAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(crouchActionName, false)
            : null;

        if (moveAction == null)
        {
            Debug.LogError(
                $"PlayerController could not find '{actionMapName}/{moveActionName}'. " +
                "Assign the project's InputSystem_Actions asset in the Inspector.", this);
            return;
        }

        moveAction.Enable();
        sprintAction?.Enable();
        crouchAction?.Enable();
    }

    private void Start()
    {
        SubscribeToGameManager();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        sprintAction?.Disable();
        crouchAction?.Disable();
        if (subscribedGameManager != null)
        {
            subscribedGameManager.ProgressReset -= HandleProgressReset;
            subscribedGameManager = null;
        }
    }

    private void Update()
    {
        bool gameplayActive = GameManager.Instance == null ||
                              GameManager.Instance.CurrentState == GameManager.GameState.Playing;
        if (gameplayActive && !isDead && transform.position.y < -fallRecoveryHeight)
        {
            RespawnAtCheckpoint();
            return;
        }

        if (isDead || isHiding || uiInputSuppressed ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing))
        {
            horizontalVelocity = Vector3.zero;
            IsSprinting = false;
            return;
        }

        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        UpdateCrouch(crouchAction != null && crouchAction.IsPressed());
        UpdateStamina(!isCrouching && sprintAction != null && sprintAction.IsPressed() && input.sqrMagnitude > 0.01f);
        Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;
        moveDirection.y = 0f;

        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        float currentMoveSpeed = movementSpeed;
        if (IsSprinting) currentMoveSpeed *= sprintSpeedMultiplier;
        if (isCrouching) currentMoveSpeed *= crouchSpeedMultiplier;
        Vector3 desiredVelocity = moveDirection * currentMoveSpeed;
        float speedChange = moveDirection.sqrMagnitude > 0.001f ? acceleration : deceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desiredVelocity, speedChange * Time.deltaTime);
        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

        if (Time.time >= interactingUntil)
        {
            CurrentState = isCrouching ? PlayerState.Crouching :
                IsSprinting ? PlayerState.Running :
                horizontalVelocity.sqrMagnitude > 0.04f ? PlayerState.Walking : PlayerState.Normal;
        }

        if (characterController.isGrounded && moveDirection.sqrMagnitude > 0.01f)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                AudioManager manager = AudioManager.Instance;
                if (manager != null)
                {
                    manager.PlayPlayerFootstep(DetectFootstepSurface(), IsSprinting, isCrouching);
                }

                float relativeSpeed = movementSpeed > 0f
                    ? Mathf.Clamp(horizontalVelocity.magnitude / movementSpeed, 0.65f, sprintSpeedMultiplier)
                    : 1f;
                footstepTimer = footstepInterval / relativeSpeed;
                if (isCrouching) footstepTimer *= crouchedFootstepIntervalMultiplier;
                noiseEmitter?.EmitFootstep(IsSprinting, isCrouching);
            }
        }
        else
        {
            footstepTimer = 0f;
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider == null) return;
        Monster monster = hit.collider.GetComponent<Monster>();
        if (monster == null) monster = hit.collider.GetComponentInParent<Monster>();
        monster?.NotifyPlayerTouched(this);
    }

    private AudioManager.FootstepSurface DetectFootstepSurface()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * surfaceProbeHeight;
        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, surfaceProbeDistance, ~0,
                QueryTriggerInteraction.Ignore))
        {
            return AudioManager.FootstepSurface.Stone;
        }

        Renderer surfaceRenderer = hit.collider.GetComponent<Renderer>();
        if (surfaceRenderer == null) surfaceRenderer = hit.collider.GetComponentInParent<Renderer>();
        if (surfaceRenderer == null || surfaceRenderer.sharedMaterial == null)
            return AudioManager.FootstepSurface.Stone;

        string materialName = surfaceRenderer.sharedMaterial.name.ToLowerInvariant();
        if (materialName.Contains("metal")) return AudioManager.FootstepSurface.Metal;
        if (materialName.Contains("wood")) return AudioManager.FootstepSurface.Wood;
        return AudioManager.FootstepSurface.Stone;
    }

    /// <summary>Sets the position and facing direction used after a hazard reset.</summary>
    public void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        checkpointPosition = position;
        checkpointRotation = rotation;
    }

    /// <summary>Sets a checkpoint from a scene transform.</summary>
    public void SetCheckpoint(Transform checkpoint)
    {
        if (checkpoint != null)
        {
            SetCheckpoint(checkpoint.position, checkpoint.rotation);
        }
    }

    /// <summary>Moves the player to a newly generated run's start and makes it the first respawn point.</summary>
    public void BeginNewRun(Vector3 position, Quaternion rotation)
    {
        checkpointPosition = position;
        runStartPosition = position;
        checkpointRotation = rotation;
        runStartRotation = rotation;
        verticalVelocity = 0f;
        horizontalVelocity = Vector3.zero;
        footstepTimer = 0f;
        currentStamina = maximumStamina;
        regenerationDelayRemaining = 0f;
        staminaDepleted = false;
        IsSprinting = false;
        isCrouching = false;
        isHiding = false;
        isDead = false;
        CurrentState = PlayerState.Normal;
        characterController.height = standingHeight;
        characterController.center = standingCenter;

        characterController.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        characterController.enabled = true;
        Physics.SyncTransforms();
        if (cachedCameraController == null) cachedCameraController = FindFirstObjectByType<CameraController>();
        cachedCameraController?.SyncLookToTarget();
    }

    /// <summary>Marks a brief interaction state for UI and gameplay systems.</summary>
    public void MarkInteracting(float duration = 0.25f)
    {
        interactingUntil = Time.time + Mathf.Max(0f, duration);
        CurrentState = PlayerState.Interacting;
    }

    /// <summary>Allows safe room or hiding systems to suspend normal movement.</summary>
    public void SetHiding(bool hiding)
    {
        isHiding = hiding;
        if (hiding)
        {
            horizontalVelocity = Vector3.zero;
            IsSprinting = false;
            CurrentState = PlayerState.Hiding;
        }
    }

    /// <summary>Allows a death system to permanently disable movement until a new run begins.</summary>
    public void SetDead(bool dead)
    {
        isDead = dead;
        if (dead)
        {
            horizontalVelocity = Vector3.zero;
            IsSprinting = false;
            CurrentState = PlayerState.Dead;
        }
    }

    /// <summary>Prevents movement while the player is using an in-game UI overlay.</summary>
    public void SetUiInputSuppressed(bool suppressed)
    {
        uiInputSuppressed = suppressed;
        if (suppressed)
        {
            horizontalVelocity = Vector3.zero;
            IsSprinting = false;
        }
    }

    private void UpdateCrouch(bool crouchRequested)
    {
        bool shouldCrouch = crouchRequested || !CanStandUp();
        if (isCrouching == shouldCrouch) return;

        isCrouching = shouldCrouch;
        if (isCrouching)
        {
            characterController.height = Mathf.Max(characterController.radius * 2f, standingHeight * crouchHeightMultiplier);
            characterController.center = standingCenter - Vector3.up * ((standingHeight - characterController.height) * 0.5f);
        }
        else
        {
            characterController.height = standingHeight;
            characterController.center = standingCenter;
        }
    }

    private bool CanStandUp()
    {
        if (!isCrouching) return true;
        float radius = characterController.radius * 0.95f;
        Vector3 worldCenter = transform.TransformPoint(standingCenter);
        float halfSegment = Mathf.Max(0f, standingHeight * 0.5f - radius);
        Vector3 bottom = worldCenter - Vector3.up * halfSegment;
        Vector3 top = worldCenter + Vector3.up * halfSegment;
        int hitCount = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, standCheckBuffer,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            if (standCheckBuffer[i] != null && standCheckBuffer[i] != characterController)
                return false;
        }

        return true;
    }

    private void UpdateStamina(bool sprintRequested)
    {
        if (sprintRequested && !staminaDepleted && currentStamina > 0f)
        {
            IsSprinting = true;
            currentStamina = Mathf.Max(0f, currentStamina - staminaDrainPerSecond * Time.deltaTime);
            regenerationDelayRemaining = staminaRegenerationDelay;
            if (currentStamina <= 0f)
            {
                staminaDepleted = true;
                IsSprinting = false;
            }

            return;
        }

        IsSprinting = false;
        regenerationDelayRemaining = Mathf.Max(0f, regenerationDelayRemaining - Time.deltaTime);
        if (regenerationDelayRemaining <= 0f)
        {
            currentStamina = Mathf.Min(maximumStamina,
                currentStamina + staminaRegenerationPerSecond * Time.deltaTime);
            if (staminaDepleted && currentStamina >= maximumStamina * 0.2f)
            {
                staminaDepleted = false;
            }
        }
    }

    private void SubscribeToGameManager()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || subscribedGameManager == manager)
        {
            return;
        }

        if (subscribedGameManager != null)
        {
            subscribedGameManager.ProgressReset -= HandleProgressReset;
        }

        subscribedGameManager = manager;
        subscribedGameManager.ProgressReset += HandleProgressReset;
    }

    private void HandleProgressReset()
    {
        RespawnAtRandomMapPosition();
    }

    private void RespawnAtRandomMapPosition()
    {
        ProceduralMazeController mazeController = FindFirstObjectByType<ProceduralMazeController>();
        if (mazeController != null && mazeController.TryGetRandomCaughtRespawnPoint(
                transform.position, out Vector3 destination, out Quaternion rotation))
        {
            RespawnAtPosition(destination, rotation, false);
            return;
        }

        RespawnAtCheckpoint();
    }

    private void RespawnAtCheckpoint()
    {
        RespawnAtPosition(checkpointPosition, checkpointRotation, true);
    }

    private void RespawnAtPosition(Vector3 destination, Quaternion rotation, bool updateCheckpoint)
    {
        isCrouching = false;
        isHiding = false;
        IsSprinting = false;
        characterController.height = standingHeight;
        characterController.center = standingCenter;
        CurrentState = PlayerState.Normal;

        characterController.enabled = false;
        if (!SnapToFloor(ref destination))
        {
            destination = updateCheckpoint ? runStartPosition : checkpointPosition;
            rotation = updateCheckpoint ? runStartRotation : checkpointRotation;
            SnapToFloor(ref destination);
        }

        if (updateCheckpoint)
        {
            checkpointPosition = destination;
            checkpointRotation = rotation;
        }

        transform.SetPositionAndRotation(destination, rotation);
        verticalVelocity = 0f;
        horizontalVelocity = Vector3.zero;
        characterController.enabled = true;
        Physics.SyncTransforms();
        if (cachedCameraController == null) cachedCameraController = FindFirstObjectByType<CameraController>();
        cachedCameraController?.SyncLookToTarget();
        cachedCameraController?.AddCameraShake(1f);
        GameManager.Instance?.RegisterRespawnSafetyZone(this, destination);
    }

    private bool SnapToFloor(ref Vector3 position)
    {
        Physics.SyncTransforms();
        Vector3 rayOrigin = new Vector3(position.x, position.y + floorProbeStartHeight, position.z);
        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, floorProbeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        position.y = hit.point.y + Mathf.Max(0.1f, characterController.skinWidth);
        return true;
    }
}
