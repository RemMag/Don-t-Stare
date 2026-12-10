using UnityEngine;

/// <summary>Builds and animates a lightweight low-poly player rig for walking and running.</summary>
[DisallowMultipleComponent]
public sealed class PlayerLocomotionAnimator : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField, Min(0.1f)] private float walkCycleSpeed = 7.5f;
    [SerializeField, Min(0.1f)] private float runCycleSpeed = 11f;
    [SerializeField, Range(0f, 60f)] private float walkSwingDegrees = 24f;
    [SerializeField, Range(0f, 70f)] private float runSwingDegrees = 43f;
    [SerializeField, Min(0f)] private float walkBodyBob = 0.035f;
    [SerializeField, Min(0f)] private float runBodyBob = 0.065f;

    private PlayerController playerController;
    private Transform characterRoot;
    private Transform upperBody;
    private Transform leftArm;
    private Transform rightArm;
    private Transform leftLeg;
    private Transform rightLeg;
    private Transform firstPersonLeftArm;
    private Transform firstPersonRightArm;
    private Vector3 upperBodyRestPosition;
    private Material clothingMaterial;
    private Material pantsMaterial;
    private Material skinMaterial;
    private Material bootMaterial;
    private float gaitPhase;
    private float gaitAmount;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        HidePlaceholderVisual();
        BuildCharacterRig();
    }

    private void LateUpdate()
    {
        if (playerController == null || upperBody == null) return;

        GameManager manager = GameManager.Instance;
        bool gameplayActive = manager == null || manager.CurrentState == GameManager.GameState.Playing;
        PlayerController.PlayerState state = gameplayActive
            ? playerController.CurrentState
            : PlayerController.PlayerState.Normal;
        bool walking = state == PlayerController.PlayerState.Walking;
        bool running = state == PlayerController.PlayerState.Running;
        bool crouching = state == PlayerController.PlayerState.Crouching;
        float targetGait = walking || running || crouching ? 1f : 0f;
        gaitAmount = Mathf.MoveTowards(gaitAmount, targetGait, Time.deltaTime * (targetGait > gaitAmount ? 8f : 10f));

        if (gaitAmount > 0.001f)
        {
            float cycleSpeed = running ? runCycleSpeed : crouching ? walkCycleSpeed * 0.62f : walkCycleSpeed;
            gaitPhase += Time.deltaTime * cycleSpeed;
        }

        float swing = running ? runSwingDegrees : crouching ? walkSwingDegrees * 0.35f : walkSwingDegrees;
        float stride = Mathf.Sin(gaitPhase) * swing * gaitAmount;
        float bob = Mathf.Abs(Mathf.Sin(gaitPhase)) *
                    (running ? runBodyBob : walkBodyBob) * gaitAmount;
        float lean = running ? 7f : walking ? 2.5f : crouching ? 16f : 0f;

        leftLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-stride * 0.8f, 0f, 0f);
        rightArm.localRotation = Quaternion.Euler(stride * 0.8f, 0f, 0f);
        AnimateFirstPersonArms(stride, bob, gaitAmount);
        upperBody.localPosition = upperBodyRestPosition + Vector3.up * bob;
        upperBody.localRotation = Quaternion.Euler(lean * gaitAmount, 0f, 0f);

        if (crouching)
            upperBody.localPosition += Vector3.down * 0.16f;
    }

    private void HidePlaceholderVisual()
    {
        Transform placeholder = transform.Find("PlayerVisual");
        if (placeholder == null) return;

        Renderer[] renderers = placeholder.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;
    }

    private void BuildCharacterRig()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;

        clothingMaterial = CreateMaterial(shader, new Color(0.19f, 0.24f, 0.22f), "Player Coat");
        pantsMaterial = CreateMaterial(shader, new Color(0.11f, 0.14f, 0.15f), "Player Trousers");
        skinMaterial = CreateMaterial(shader, new Color(0.43f, 0.38f, 0.32f), "Player Skin");
        bootMaterial = CreateMaterial(shader, new Color(0.07f, 0.075f, 0.07f), "Player Boots");

        GameObject rootObject = new GameObject("Animated Player Visual");
        characterRoot = rootObject.transform;
        characterRoot.SetParent(transform, false);
        characterRoot.localPosition = Vector3.zero;
        characterRoot.localRotation = Quaternion.identity;
        SetLayerRecursively(characterRoot, gameObject.layer);

        GameObject upperBodyObject = new GameObject("Upper Body Pivot");
        upperBody = upperBodyObject.transform;
        upperBody.SetParent(characterRoot, false);
        upperBody.localPosition = new Vector3(0f, 0.82f, 0f);
        upperBodyRestPosition = upperBody.localPosition;

        CreatePart(upperBody, PrimitiveType.Capsule, "Jacket", new Vector3(0f, 0.34f, 0f),
            new Vector3(0.34f, 0.4f, 0.23f), clothingMaterial);
        CreatePart(upperBody, PrimitiveType.Capsule, "Neck", new Vector3(0f, 0.76f, 0f),
            new Vector3(0.11f, 0.12f, 0.11f), skinMaterial);
        CreatePart(upperBody, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.95f, 0f),
            new Vector3(0.23f, 0.27f, 0.23f), skinMaterial);

        leftArm = CreateLimbPivot(upperBody, "Left Arm Pivot", new Vector3(-0.3f, 0.56f, 0f));
        CreatePart(leftArm, PrimitiveType.Capsule, "Left Sleeve", new Vector3(0f, -0.23f, 0f),
            new Vector3(0.13f, 0.29f, 0.13f), clothingMaterial);
        CreatePart(leftArm, PrimitiveType.Sphere, "Left Hand", new Vector3(0f, -0.53f, 0f),
            new Vector3(0.12f, 0.13f, 0.12f), skinMaterial);

        rightArm = CreateLimbPivot(upperBody, "Right Arm Pivot", new Vector3(0.3f, 0.56f, 0f));
        CreatePart(rightArm, PrimitiveType.Capsule, "Right Sleeve", new Vector3(0f, -0.23f, 0f),
            new Vector3(0.13f, 0.29f, 0.13f), clothingMaterial);
        CreatePart(rightArm, PrimitiveType.Sphere, "Right Hand", new Vector3(0f, -0.53f, 0f),
            new Vector3(0.12f, 0.13f, 0.12f), skinMaterial);

        leftLeg = CreateLimbPivot(characterRoot, "Left Leg Pivot", new Vector3(-0.14f, 0.82f, 0f));
        CreatePart(leftLeg, PrimitiveType.Capsule, "Left Trousers", new Vector3(0f, -0.25f, 0f),
            new Vector3(0.15f, 0.31f, 0.15f), pantsMaterial);
        CreatePart(leftLeg, PrimitiveType.Cube, "Left Boot", new Vector3(0f, -0.62f, 0.055f),
            new Vector3(0.16f, 0.12f, 0.28f), bootMaterial);

        rightLeg = CreateLimbPivot(characterRoot, "Right Leg Pivot", new Vector3(0.14f, 0.82f, 0f));
        CreatePart(rightLeg, PrimitiveType.Capsule, "Right Trousers", new Vector3(0f, -0.25f, 0f),
            new Vector3(0.15f, 0.31f, 0.15f), pantsMaterial);
        CreatePart(rightLeg, PrimitiveType.Cube, "Right Boot", new Vector3(0f, -0.62f, 0.055f),
            new Vector3(0.16f, 0.12f, 0.28f), bootMaterial);

        BuildFirstPersonArms();
    }

    private void BuildFirstPersonArms()
    {
        CameraController cameraController = FindFirstObjectByType<CameraController>();
        if (cameraController == null) return;

        firstPersonLeftArm = CreateLimbPivot(cameraController.transform,
            "First Person Left Sleeve", new Vector3(-0.37f, -0.39f, 0.72f));
        firstPersonLeftArm.localRotation = Quaternion.Euler(0f, 0f, -38f);
        CreatePart(firstPersonLeftArm, PrimitiveType.Capsule, "Left Forearm",
            new Vector3(0f, -0.17f, 0f), new Vector3(0.105f, 0.28f, 0.105f), clothingMaterial);
        CreatePart(firstPersonLeftArm, PrimitiveType.Sphere, "Left Hand",
            new Vector3(0f, -0.43f, 0.02f), new Vector3(0.105f, 0.11f, 0.105f), skinMaterial);

        firstPersonRightArm = CreateLimbPivot(cameraController.transform,
            "First Person Right Sleeve", new Vector3(0.37f, -0.39f, 0.72f));
        firstPersonRightArm.localRotation = Quaternion.Euler(0f, 0f, 38f);
        CreatePart(firstPersonRightArm, PrimitiveType.Capsule, "Right Forearm",
            new Vector3(0f, -0.17f, 0f), new Vector3(0.105f, 0.28f, 0.105f), clothingMaterial);
        CreatePart(firstPersonRightArm, PrimitiveType.Sphere, "Right Hand",
            new Vector3(0f, -0.43f, 0.02f), new Vector3(0.105f, 0.11f, 0.105f), skinMaterial);

        SetLayerRecursively(firstPersonLeftArm, gameObject.layer);
        SetLayerRecursively(firstPersonRightArm, gameObject.layer);
    }

    private void AnimateFirstPersonArms(float stride, float bob, float amount)
    {
        if (firstPersonLeftArm == null || firstPersonRightArm == null) return;

        float sway = Mathf.Sin(gaitPhase) * amount;
        firstPersonLeftArm.localPosition = new Vector3(-0.37f - sway * 0.025f,
            -0.39f + bob * 0.8f, 0.72f);
        firstPersonRightArm.localPosition = new Vector3(0.37f + sway * 0.025f,
            -0.39f + bob * 0.8f, 0.72f);
        firstPersonLeftArm.localRotation = Quaternion.Euler(stride * 0.12f, 0f, -38f - stride * 0.18f);
        firstPersonRightArm.localRotation = Quaternion.Euler(-stride * 0.12f, 0f, 38f + stride * 0.18f);
    }

    private static Transform CreateLimbPivot(Transform parent, string objectName, Vector3 localPosition)
    {
        GameObject pivot = new GameObject(objectName);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = localPosition;
        return pivot.transform;
    }

    private static void CreatePart(Transform parent, PrimitiveType shape, string objectName,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = objectName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null) partCollider.enabled = false;
        Renderer partRenderer = part.GetComponent<Renderer>();
        if (partRenderer != null) partRenderer.sharedMaterial = material;
    }

    private static Material CreateMaterial(Shader shader, Color color, string materialName)
    {
        return new Material(shader) { name = materialName, color = color };
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
            SetLayerRecursively(root.GetChild(i), layer);
    }

    private void OnDestroy()
    {
        DestroyMaterial(clothingMaterial);
        DestroyMaterial(pantsMaterial);
        DestroyMaterial(skinMaterial);
        DestroyMaterial(bootMaterial);
    }

    private static void DestroyMaterial(Material material)
    {
        if (material == null) return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
    }
}
