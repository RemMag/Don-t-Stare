using ColbyO.VNTG.CRT;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Builds the VHS image layers and keeps static subtle until a nearby threat or horror event.</summary>
[DisallowMultipleComponent]
public sealed class VhsOverlayController : MonoBehaviour
{
    private const string StaticPreferenceKey = "DontStare.VhsStaticIntensity";

    [Header("Overlay Strength")]
    [SerializeField, Range(0f, 0.08f)] private float nearbyStaticOpacity = 0.025f;
    [SerializeField, Range(0f, 0.4f)] private float eventStaticOpacity = 0.12f;
    [SerializeField, Range(0f, 0.12f)] private float scanlineOpacity = 0.025f;
    private float recordingHudFramesPerSecond = 8f;
    [SerializeField, Min(1f)] private float nearbyMonsterDistance = 12f;
    [SerializeField, Min(0f)] private float burstHoldDuration = 0.12f;
    [SerializeField, Min(0.05f)] private float burstFadeDuration = 0.55f;
    [SerializeField, Min(0f)] private float overlayFadeSpeed = 8f;

    private CanvasGroup staticGroup;
    private RawImage scanlineImage;
    private RawImage recordingHudImage;
    private Texture2D[] recordingHudFrames;
    private GameObject overlayRoot;
    private CRTSettings vntgSettings;
    private PlayerController player;
    private bool gameplayVisible;
    private bool radarVisible;
    private bool wasWatchingMonster;
    private float staticIntensity = 0.12f;
    private float nearbyThreat;
    private float lastThreatScanTime;
    private float nextProximityCueTime;
    private float burstStartedAt = -100f;
    private float burstStrength;
    private float staticFadeVelocity;
    private float hudFrameTimer;
    private int hudFrameIndex;

    /// <summary>Creates the non-interactive overlays and animated recording HUD.</summary>
    public void Build(Transform canvasRoot, Texture2D[] hudFrames, float hudFramesPerSecond,
        Texture2D scanlines, Texture2D staticNoise, Texture2D vignette)
    {
        if (canvasRoot == null || hudFrames == null || scanlines == null ||
            staticNoise == null || vignette == null)
        {
            Debug.LogWarning("VHS overlays need the assigned LESED texture assets.", this);
            return;
        }

        recordingHudFrames = System.Array.FindAll(hudFrames, frame => frame != null);
        if (recordingHudFrames.Length == 0)
        {
            Debug.LogWarning("The LESED recording HUD frame list is empty.", this);
            return;
        }
        recordingHudFramesPerSecond = Mathf.Clamp(hudFramesPerSecond, 1f, 30f);

        if (overlayRoot != null) Destroy(overlayRoot);
        overlayRoot = new GameObject("VHS Found Footage", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        overlayRoot.transform.SetParent(canvasRoot, false);
        RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
        Stretch(rootRect);
        Canvas overlayCanvas = overlayRoot.GetComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        Canvas parentCanvas = canvasRoot.GetComponent<Canvas>();
        overlayCanvas.sortingOrder = parentCanvas != null ? parentCanvas.sortingOrder + 1 : 21;
        CanvasGroup rootGroup = overlayRoot.GetComponent<CanvasGroup>();
        rootGroup.interactable = false;
        rootGroup.blocksRaycasts = false;

        CreateOverlay("Vignette", vignette, overlayRoot.transform, 0.14f);
        scanlineImage = CreateOverlay("Scanlines", scanlines, overlayRoot.transform, scanlineOpacity);
        CreateOverlay("Static Light", staticNoise, overlayRoot.transform, 1f, out staticGroup);
        recordingHudImage = CreateOverlay("Recording HUD", recordingHudFrames[0], overlayRoot.transform, 1f);

        overlayRoot.transform.SetAsLastSibling();
        // Keep values saved by older, much stronger builds inside the new safe range.
        staticIntensity = Mathf.Clamp(PlayerPrefs.GetFloat(StaticPreferenceKey, 0.12f), 0f, 0.25f);
        PlayerPrefs.SetFloat(StaticPreferenceKey, staticIntensity);
        player = FindFirstObjectByType<PlayerController>();
        ConfigureVntgProfile();
        SetGameplayVisible(false);
        SetScanlinesEnabled(PlayerPrefs.GetInt("DontStare.CRTScanlines", 1) == 1);
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= HandleGameStateChanged;
    }

    private void Update()
    {
        UpdateRecordingHudAnimation();
        if (staticGroup == null) return;

        if (Time.unscaledTime >= lastThreatScanTime)
        {
            lastThreatScanTime = Time.unscaledTime + 0.18f;
            ScanForNearbyThreat();
        }

        float burst = GetBurstEnvelope();
        float targetOpacity = 0f;
        if ((gameplayVisible || radarVisible) && staticIntensity > 0f)
        {
            float explorationOpacity = Mathf.Lerp(0.0015f, nearbyStaticOpacity, nearbyThreat);
            targetOpacity = Mathf.Max(explorationOpacity, eventStaticOpacity * burstStrength * burst);
            targetOpacity *= staticIntensity;
        }

        staticGroup.alpha = Mathf.SmoothDamp(staticGroup.alpha, targetOpacity,
            ref staticFadeVelocity, 1f / Mathf.Max(0.1f, overlayFadeSpeed),
            Mathf.Infinity, Time.unscaledDeltaTime);
        UpdateVntgNoise(burst);
    }

    /// <summary>Shows the overlay layers only while gameplay or the brief reset effect is visible.</summary>
    public void SetGameplayVisible(bool visible)
    {
        if (visible && !gameplayVisible && recordingHudFrames != null && recordingHudFrames.Length > 0)
        {
            hudFrameIndex = 0;
            hudFrameTimer = 0f;
            if (recordingHudImage != null)
                recordingHudImage.texture = recordingHudFrames[0];
        }

        gameplayVisible = visible;
        if (overlayRoot != null)
            overlayRoot.SetActive(visible || radarVisible);
    }

    /// <summary>Shows VHS scanlines over the scanner and hides the regular camera HUD.</summary>
    public void SetRadarVisible(bool visible)
    {
        radarVisible = visible;
        if (recordingHudImage != null)
            recordingHudImage.gameObject.SetActive(!visible);
        if (overlayRoot != null)
            overlayRoot.SetActive(gameplayVisible || radarVisible);
    }

    /// <summary>Sets and persists the player's preferred static amount. Zero disables all static.</summary>
    public void SetStaticIntensity(float value)
    {
        staticIntensity = Mathf.Clamp(value, 0f, 0.25f);
        PlayerPrefs.SetFloat(StaticPreferenceKey, staticIntensity);
        PlayerPrefs.Save();
        if (staticIntensity <= 0f && staticGroup != null)
            staticGroup.alpha = 0f;
    }

    /// <summary>Toggles the LESED scanline layer without changing its original texture.</summary>
    public void SetScanlinesEnabled(bool enabled)
    {
        if (scanlineImage != null)
            scanlineImage.gameObject.SetActive(enabled);
    }

    private void HandleGameStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Resetting)
            TriggerBurst(1f);
        else if (state == GameManager.GameState.GameOver)
            TriggerBurst(0.75f);
    }

    private void TriggerBurst(float strength)
    {
        burstStartedAt = Time.unscaledTime;
        burstStrength = Mathf.Max(burstStrength * GetBurstEnvelope(), Mathf.Clamp01(strength));
    }

    private float GetBurstEnvelope()
    {
        if (burstStrength <= 0f) return 0f;
        float elapsed = Time.unscaledTime - burstStartedAt;
        if (elapsed <= burstHoldDuration) return 1f;
        float fade = Mathf.Clamp01((elapsed - burstHoldDuration) / burstFadeDuration);
        float envelope = 1f - Mathf.SmoothStep(0f, 1f, fade);
        if (envelope <= 0.001f) burstStrength = 0f;
        return envelope;
    }

    private void ScanForNearbyThreat()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            nearbyThreat = Mathf.MoveTowards(nearbyThreat, 0f, Time.unscaledDeltaTime * 2f);
            return;
        }

        float nearestDistance = nearbyMonsterDistance;
        bool watchingMonster = false;
        for (int index = 0; index < GazeRegistry.Count; index++)
        {
            if (!(GazeRegistry.GetAt(index) is Monster monster) || monster == null || !monster.isActiveAndEnabled)
                continue;

            float distance = Vector3.Distance(player.transform.position, monster.GazePosition);
            if (distance < nearestDistance) nearestDistance = distance;
            watchingMonster |= monster.IsBeingGazedAt;
        }

        float targetThreat = Mathf.Clamp01(1f - nearestDistance / nearbyMonsterDistance);
        nearbyThreat = Mathf.MoveTowards(nearbyThreat, targetThreat, Time.unscaledDeltaTime * 2.5f);
        bool gameplayActive = GameManager.Instance == null ||
                              GameManager.Instance.CurrentState == GameManager.GameState.Playing;
        if (gameplayVisible && !radarVisible && gameplayActive && targetThreat >= 0.4f &&
            Time.unscaledTime >= nextProximityCueTime)
        {
            AudioManager.Instance?.PlayCameraProximityCue(
                player.transform.position + Vector3.up * 1.5f, targetThreat);
            nextProximityCueTime = Time.unscaledTime + Mathf.Lerp(5f, 2.5f, targetThreat);
        }

        if (watchingMonster && !wasWatchingMonster)
            TriggerBurst(0.45f);
        wasWatchingMonster = watchingMonster;
    }

    private void ConfigureVntgProfile()
    {
        Volume volume = FindFirstObjectByType<Volume>();
        if (volume == null) return;

        VolumeProfile runtimeProfile = volume.profile;
        if (runtimeProfile == null) return;
        if (!runtimeProfile.TryGet(out vntgSettings))
            vntgSettings = runtimeProfile.Add<CRTSettings>(true);
        if (vntgSettings == null) return;

        vntgSettings.Enabled.value = true;
        vntgSettings.EnableNoise.value = true;
        vntgSettings.NoiseScale.value = 0.24f;
        vntgSettings.NoiseRBGOffsetX.value = 0.015f;
        vntgSettings.NoiseRBGOffsetY.value = 0.015f;
        vntgSettings.NoiseSpeed.value = 0.08f;
        vntgSettings.NoiseFade.value = 0.008f;

        vntgSettings.EnableScanlines.value = false;
        vntgSettings.EnableVignette.value = false;
        vntgSettings.EnableGlitch.value = false;
        vntgSettings.EnableTrackerLine.value = false;
        vntgSettings.EnableSignalInterference.value = true;
        vntgSettings.InterferenceFrequency.value = 36f;
        vntgSettings.InterferenceAmplitude.value = 0.004f;
        vntgSettings.EnableChromaticAberration.value = false;
        vntgSettings.EnableScreenBend.value = false;
        vntgSettings.EnableInterlacedRendering.value = false;
        vntgSettings.EnableClampColor.value = false;
        vntgSettings.EnableColorAdjustment.value = false;
        vntgSettings.EnableSubPixels.value = false;
        vntgSettings.EnableUnsharp.value = false;
        vntgSettings.EnableVhs.value = true;
        // VNTG maps this setting in reverse: values near one produce the least smear.
        vntgSettings.VhsSmear.value = 0.98f;
    }

    private void UpdateVntgNoise(float burst)
    {
        if (vntgSettings == null) return;

        float eventLevel = Mathf.Max(nearbyThreat, burst);
        float noiseFade = Mathf.Lerp(0f, 0.012f, eventLevel) * staticIntensity;
        vntgSettings.EnableNoise.value = staticIntensity > 0f;
        vntgSettings.NoiseFade.value = noiseFade;
        vntgSettings.EnableSignalInterference.value = staticIntensity > 0f;
        vntgSettings.InterferenceAmplitude.value =
            Mathf.Lerp(0f, 0.008f, eventLevel) * staticIntensity;
    }

    private void UpdateRecordingHudAnimation()
    {
        if (!gameplayVisible || recordingHudImage == null || recordingHudFrames == null ||
            recordingHudFrames.Length < 2)
            return;

        hudFrameTimer += Time.unscaledDeltaTime * recordingHudFramesPerSecond;
        int framesToAdvance = Mathf.FloorToInt(hudFrameTimer);
        if (framesToAdvance <= 0) return;

        hudFrameTimer -= framesToAdvance;
        hudFrameIndex = (hudFrameIndex + framesToAdvance) % recordingHudFrames.Length;
        recordingHudImage.texture = recordingHudFrames[hudFrameIndex];
    }

    private static RawImage CreateOverlay(string objectName, Texture2D texture, Transform parent,
        float opacity)
    {
        return CreateOverlay(objectName, texture, parent, opacity, out _);
    }

    private static RawImage CreateOverlay(string objectName, Texture2D texture, Transform parent,
        float opacity, out CanvasGroup group)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        Stretch(rect);
        AspectRatioFitter fitter = imageObject.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = texture.height > 0 ? (float)texture.width / texture.height : 16f / 9f;

        RawImage image = imageObject.GetComponent<RawImage>();
        image.texture = texture;
        image.color = new Color(1f, 1f, 1f, opacity);
        image.raycastTarget = false;
        group = imageObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

}
