using UnityEngine;

/// <summary>Draws a fixed first-person reticle and finds the visible target nearest its center.</summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class GazeReticle : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(1f)] private float reticleRadiusPixels = 18f;
    [SerializeField] private LayerMask occlusionMask = ~0;

    [Header("Appearance")]
    [SerializeField] private Color idleColor = Color.white;
    [SerializeField, Min(0.1f)] private float colorTransitionSpeed = 12f;

    private const int TextureSize = 64;
    private Texture2D reticleTexture;
    private Texture2D progressPixelTexture;
    private IGazeReactive currentTarget;
    private Color displayedColor = Color.white;
    private CameraController cameraController;
    private float currentTargetProgress;

    public IGazeReactive CurrentTarget => currentTarget;

    private float ResolutionScale => Screen.height > 0 ? Mathf.Max(0.5f, Screen.height / 1080f) : 1f;

    private void Awake()
    {
        if (viewCamera == null)
        {
            viewCamera = GetComponent<Camera>();
        }
        cameraController = GetComponent<CameraController>();

        displayedColor = idleColor;
        reticleTexture = CreateRingTexture();
        progressPixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "Reticle Progress Bar",
            hideFlags = HideFlags.HideAndDontSave
        };
        progressPixelTexture.SetPixel(0, 0, Color.white);
        progressPixelTexture.Apply(false, true);
    }

    private void LateUpdate()
    {
        if (viewCamera == null)
        {
            return;
        }

        if ((GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing) ||
            (cameraController != null && cameraController.UiPointerRequested))
        {
            if (IsTargetAlive(currentTarget))
            {
                currentTarget.OnGazeLost();
            }

            currentTarget = null;
            UpdateDisplayedColor();
            return;
        }

        IGazeReactive nextTarget = FindBestTarget();
        if (!object.ReferenceEquals(currentTarget, nextTarget))
        {
            if (IsTargetAlive(currentTarget))
            {
                currentTarget.OnGazeLost();
            }

            currentTarget = nextTarget;
        }

        if (IsTargetAlive(currentTarget))
        {
            currentTarget.OnGaze();
            currentTargetProgress = currentTarget is Monster monster ? monster.GazeProgressNormalized : 0f;
        }
        else
        {
            currentTargetProgress = 0f;
        }

        UpdateDisplayedColor();
    }

    private void UpdateDisplayedColor()
    {
        Color targetColor = IsTargetAlive(currentTarget)
            ? currentTarget.GazeFeedbackColor
            : idleColor;
        float blend = 1f - Mathf.Exp(-colorTransitionSpeed * Time.unscaledDeltaTime);
        displayedColor = Color.Lerp(displayedColor, targetColor, blend);
    }

    private IGazeReactive FindBestTarget()
    {
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        float closestDistanceSquared = float.PositiveInfinity;
        IGazeReactive bestTarget = null;

        for (int i = 0; i < GazeRegistry.Count; i++)
        {
            IGazeReactive candidate = GazeRegistry.GetAt(i);
            if (!IsTargetAlive(candidate))
            {
                continue;
            }

            Vector3 worldPosition = candidate.GazePosition;
            Vector3 screenPosition = viewCamera.WorldToScreenPoint(worldPosition);
            if (viewCamera.targetTexture != null)
            {
                screenPosition.x *= (float)Screen.width / viewCamera.targetTexture.width;
                screenPosition.y *= (float)Screen.height / viewCamera.targetTexture.height;
            }
            if (screenPosition.z <= 0f ||
                screenPosition.x < 0f || screenPosition.x > Screen.width ||
                screenPosition.y < 0f || screenPosition.y > Screen.height)
            {
                continue;
            }

            float allowedRadius = (reticleRadiusPixels + Mathf.Max(0f, candidate.GazeRadiusPixels)) * ResolutionScale;
            Vector2 screenPoint = new Vector2(screenPosition.x, screenPosition.y);
            float distanceSquared = (screenPoint - screenCenter).sqrMagnitude;
            if (distanceSquared > allowedRadius * allowedRadius || distanceSquared >= closestDistanceSquared)
            {
                continue;
            }

            if (!HasLineOfSight(candidate, worldPosition))
            {
                continue;
            }

            closestDistanceSquared = distanceSquared;
            bestTarget = candidate;
        }

        return bestTarget;
    }

    private bool HasLineOfSight(IGazeReactive target, Vector3 worldPosition)
    {
        Vector3 direction = worldPosition - viewCamera.transform.position;
        float distance = direction.magnitude;
        if (distance <= 0.001f)
        {
            return true;
        }

        if (!Physics.Raycast(
                viewCamera.transform.position,
                direction / distance,
                out RaycastHit hit,
                distance,
                occlusionMask,
                QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        Component targetComponent = target as Component;
        return targetComponent != null &&
               (hit.transform == targetComponent.transform || hit.transform.IsChildOf(targetComponent.transform));
    }

    private static bool IsTargetAlive(IGazeReactive target)
    {
        Behaviour behaviour = target as Behaviour;
        return behaviour != null && behaviour.isActiveAndEnabled;
    }

    private void OnGUI()
    {
        if (Event.current == null || Event.current.type != EventType.Repaint)
        {
            return;
        }

        if (reticleTexture == null ||
            (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing) ||
            (cameraController != null && cameraController.UiPointerRequested))
        {
            return;
        }

        float scale = ResolutionScale;
        float diameter = reticleRadiusPixels * 2f * scale;
        Rect reticleRect = new Rect(
            (Screen.width - diameter) * 0.5f,
            (Screen.height - diameter) * 0.5f,
            diameter,
            diameter);

        Color previousColor = GUI.color;
        GUI.color = displayedColor;
        GUI.DrawTexture(reticleRect, reticleTexture);

        if (currentTargetProgress > 0.001f && currentTargetProgress < 0.999f && progressPixelTexture != null)
        {
            float barWidth = 52f * scale;
            float barHeight = 5f * scale;
            float barX = (Screen.width - barWidth) * 0.5f;
            float barY = reticleRect.yMax + 8f * scale;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(barX - 1f, barY - 1f, barWidth + 2f, barHeight + 2f), progressPixelTexture);
            GUI.color = displayedColor;
            GUI.DrawTexture(new Rect(barX, barY, barWidth * Mathf.Clamp01(currentTargetProgress), barHeight), progressPixelTexture);
        }

        GUI.color = previousColor;
    }

    private static Texture2D CreateRingTexture()
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            name = "Retro Eye Piece Reticle",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[TextureSize * TextureSize];
        Vector2 center = new Vector2(TextureSize * 0.5f, TextureSize * 0.5f);
        float outerRadius = TextureSize * 0.41f;
        float innerRadius = TextureSize * 0.25f;
        float smallRingRadius = TextureSize * 0.12f;

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 point = new Vector2(x + 0.5f - center.x, y + 0.5f - center.y);
                float radius = point.magnitude;
                float angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
                byte alpha = 0;

                float outerDistance = Mathf.Abs(radius - outerRadius);
                float cardinalDistance = Mathf.Min(
                    Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(angle, 0f)),
                        Mathf.Abs(Mathf.DeltaAngle(angle, 90f))),
                    Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(angle, 180f)),
                        Mathf.Abs(Mathf.DeltaAngle(angle, -90f))));
                if (cardinalDistance > 7f && outerDistance < 1.25f)
                    alpha = 190;

                float innerDistance = Mathf.Abs(radius - innerRadius);
                if (innerDistance < 1.1f)
                    alpha = 135;

                float smallDistance = Mathf.Abs(radius - smallRingRadius);
                if (smallDistance < 1.1f)
                    alpha = 105;

                float directionX = Mathf.Abs(point.x);
                float directionY = Mathf.Abs(point.y);
                if ((directionX < 1.1f && radius > innerRadius && radius < outerRadius + 2f) ||
                    (directionY < 1.1f && radius > innerRadius && radius < outerRadius + 2f))
                    alpha = 220;

                if (radius < 1.6f)
                    alpha = 185;

                pixels[y * TextureSize + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void OnDisable()
    {
        if (IsTargetAlive(currentTarget))
        {
            currentTarget.OnGazeLost();
        }

        currentTarget = null;
    }

    private void OnDestroy()
    {
        if (reticleTexture != null)
        {
            Destroy(reticleTexture);
        }

        if (progressPixelTexture != null)
        {
            Destroy(progressPixelTexture);
        }
    }
}
