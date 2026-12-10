using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Finds interactable objects at the center of the camera and handles the interact action.</summary>
[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
public sealed class PlayerInteraction : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string interactActionName = "Interact";

    [Header("Interaction Noise")]
    [SerializeField, Range(0f, 1f)] private float interactionNoiseIntensity = 0.35f;

    [Header("Targeting")]
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(0.5f)] private float interactionRange = 2.8f;
    [SerializeField] private LayerMask interactionMask = ~0;

    private readonly List<MonoBehaviour> parentBehaviours = new List<MonoBehaviour>(8);
    private InputAction interactAction;
    private IInteractable currentTarget;
    private PlayerController playerController;
    private GameUIController gameUI;
    private int lastConsumedInteractFrame = -1;

    /// <summary>True when looking at an interactable or on the exact frame an interaction occurred.</summary>
    public bool ShouldSuppressSecondaryUse => currentTarget != null || lastConsumedInteractFrame == Time.frameCount;

    private void Awake()
    {
        if (viewCamera == null) viewCamera = GetComponent<Camera>();
        playerController = GetComponentInParent<PlayerController>();
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
        if (inputActions == null)
        {
            CameraController cameraController = GetComponent<CameraController>();
            if (cameraController != null) inputActions = cameraController.InputActions;
        }
    }

    private void OnEnable()
    {
        interactAction = inputActions != null
            ? inputActions.FindActionMap(actionMapName, false)?.FindAction(interactActionName, false)
            : null;

        if (interactAction == null)
        {
            Debug.LogError($"PlayerInteraction could not find '{actionMapName}/{interactActionName}'. Assign InputSystem_Actions.", this);
            return;
        }

        interactAction.Enable();
    }

    private void Start()
    {
        gameUI = FindFirstObjectByType<GameUIController>();
    }

    private void Update()
    {
        if (viewCamera == null || playerController == null || playerController.UiInputSuppressed ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing))
        {
            SetTarget(null);
            return;
        }

        FindTarget();
        if (currentTarget != null && interactAction != null && interactAction.WasPressedThisFrame())
        {
            IInteractable target = currentTarget;
            lastConsumedInteractFrame = Time.frameCount;
            playerController.MarkInteracting();
            playerController.NoiseEmitter?.EmitNoise(interactionNoiseIntensity);
            target.Interact(playerController);
            SetTarget(null);
        }
    }

    private void FindTarget()
    {
        if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out RaycastHit hit, interactionRange, interactionMask, QueryTriggerInteraction.Collide))
        {
            SetTarget(null);
            return;
        }

        IInteractable found = null;
        parentBehaviours.Clear();
        hit.collider.GetComponentsInParent(true, parentBehaviours);
        for (int i = 0; i < parentBehaviours.Count; i++)
        {
            found = parentBehaviours[i] as IInteractable;
            if (found != null) break;
        }

        SetTarget(found);
    }

    private void SetTarget(IInteractable target)
    {
        if (object.ReferenceEquals(currentTarget, target)) return;
        currentTarget = target;
        gameUI?.SetInteractionPrompt(currentTarget != null ? currentTarget.InteractionPrompt : null);
    }

    private void OnDisable()
    {
        interactAction?.Disable();
        SetTarget(null);
    }
}
