using ColbyO.VNTG.CRT;
using ColbyO.VNTG.PSX;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Builds the recording HUD and procedural static layers for the game's found-footage look.</summary>
[DisallowMultipleComponent]
public sealed class VhsOverlayController : MonoBehaviour
{
    public const string StaticIntensityPreferenceKey = "DontStare.VhsStaticIntensity";
    public const string StaticEnabledPreferenceKey = "DontStare.VhsStaticEnabled";
    public const string ScanlinesPreferenceKey = "DontStare.CRTScanlines";
    public const string NightVisionIntensityPreferenceKey = "DontStare.NightVisionIntensity";
    public const string NightVisionGrainPreferenceKey = "DontStare.NightVisionGrain";
    public const string NightVisionInterferencePreferenceKey = "DontStare.NightVisionInterference";
    public const string NightVisionFlickerPreferenceKey = "DontStare.NightVisionFlicker";
    public const string NightVisionTintPreferenceKey = "DontStare.NightVisionTintPreset";
    private const string StaticIntensityPreferenceVersionKey = "DontStare.VhsStaticIntensityVersion";
    private const int StaticIntensityPreferenceVersion = 6;

    /// <summary>Inspector settings for VHS layers, threat cues, and the CRT post-processing profile.</summary>
    [System.Serializable]
    public sealed class PresentationSettings
    {
        [Header("Overlay Strength")]
        [Range(0f, 1f)] public float vignetteOpacity = 0.14f;
        [Range(0f, 1f)] public float nearbyStaticOpacity = 0.9f;
        [Range(0f, 1f)] public float eventStaticOpacity = 1f;
        [Range(0f, 0.12f)] public float scanlineOpacity = 0.005f;
        [Range(0f, 1f)] public float defaultStaticIntensity = 1f;
        [Range(0f, 1f)] public float maximumStaticIntensity = 1f;

        [Header("PS1 Scene Rendering")]
        // More color steps preserve the maze's deliberately dim ambient light;
        // 32 steps quantizes the unlit surfaces around the flashlight to black.
        [Range(8f, 64f)] public float psxColorPrecision = 64f;
        [Range(0f, 1f)] public float psxDitherScale = 0.05f;
        [Range(0f, 1f)] public float psxDitherThreshold = 0.72f;
        [Range(0f, 0.1f)] public float psxFogDensity = 0f;
        public Color psxFogColor = new Color(0.012f, 0.02f, 0.018f, 1f);

        [Header("Procedural Static")]
        public bool staticEffectsEnabledByDefault = true;
        [Range(1, 24)] public int staticFramesPerSecond = 12;
        [Range(0f, 0.12f)] public float staticPixelDensity = 0.1f;
        [Range(1, 12)] public int staticPixelBlockSize = 1;
        [Range(0f, 1f)] public float horizontalBandOpacity = 0.72f;
        [Range(0f, 32f)] public float horizontalTearMaxOffsetPixels = 12f;
        [Range(0f, 1f)] public float pursuitStaticStrength = 0.72f;
        [Range(0f, 1f)] public float detectionBurstStrength = 0.62f;

        [Header("Threat Feedback")]
        [Min(1f)] public float nearbyMonsterDistance = 12f;
        [Min(0.05f)] public float nearbyThreatScanInterval = 0.18f;
        [Min(0f)] public float nearbyThreatFadeSpeed = 2.5f;
        [Range(0f, 1f)] public float proximityCueThreshold = 0.4f;
        [Min(0.1f)] public float proximityCueMinimumInterval = 2.5f;
        [Min(0.1f)] public float proximityCueMaximumInterval = 5f;
        [Range(0f, 1f)] public float resetBurstStrength = 1f;
        [Range(0f, 1f)] public float watchedMonsterBurstStrength = 0.45f;

        [Header("Overlay Animation")]
        [Min(0f)] public float burstHoldDuration = 0.12f;
        [Min(0.05f)] public float burstFadeDuration = 0.55f;
        [Min(0f)] public float overlayFadeSpeed = 8f;
        [Min(0f)] public float staticFadeSpeed = 2f;
        [Min(0.01f)] public float staticFadeInDuration = 0.1f;
        [Min(0.01f)] public float staticFadeOutDuration = 0.28f;
        [Min(0.001f)] public float minimumStaticOpacity = 0.72f;
        [Min(0f)] public float staticResponseOpacity = 0.002f;
        [Min(0f)] public float interferenceResponseAmplitude = 0.0008f;
        [Range(0f, 1f)] public float gameOverBurstStrength = 0.75f;

        [Header("CRT Noise")]
        [Min(0f)] public float noiseScale = 0.24f;
        [Min(0f)] public float noiseOffsetX = 0.015f;
        [Min(0f)] public float noiseOffsetY = 0.015f;
        [Min(0f)] public float noiseSpeed = 0.08f;
        [Min(0f)] public float baseNoiseFade = 0.0004f;
        [Min(0f)] public float interferenceFrequency = 36f;
        [Min(0f)] public float baseInterferenceAmplitude = 0.0004f;
        [Range(0f, 1f)] public float vhsSmear = 0.98f;

        [Header("Camcorder Night Vision")]
        [Min(0.01f)] public float nightVisionTransitionDuration = 0.18f;
        [Range(0.2f, 1f)] public float nightVisionIntensity = 0.72f;
        [Range(0f, 1f)] public float nightVisionGrain = 0.38f;
        [Range(0f, 1f)] public float nightVisionInterference = 0.55f;
        public bool nightVisionFlickerEnabled = true;
        public Color nightVisionTintColor = new Color(0.08f, 1f, 0.12f, 1f);

        [Header("Canvas Sorting")]
        [Min(0)] public int fallbackSortingOrder = 21;
        [Min(0)] public int overlaySortingOrderOffset = 1;
    }

    private float recordingHudFramesPerSecond = 8f;
    private const int StaticTextureWidth = 480;
    private const int StaticTextureHeight = 270;
    private readonly System.Random staticRandom = new System.Random();

    private PresentationSettings settings = new PresentationSettings();
    private CanvasGroup staticGroup;
    private RawImage scanlineImage;
    private RawImage recordingHudImage;
    private TMP_Text nightVisionLowBatteryWarning;
    private Texture2D[] recordingHudFrames;
    private Texture2D proceduralStaticTexture;
    private Color32[] proceduralStaticPixels;
    private GameObject staticOverlayObject;
    private readonly TearBand[] tearBands = new TearBand[2];
    private GameObject overlayRoot;
    private CRTSettings vntgSettings;
    private ColorAdjustments nightVisionColorAdjustments;
    private FilmGrain nightVisionFilmGrain;
    private Vignette nightVisionVignette;
    private bool nightVisionEnabled;
    private bool nightVisionSettingsCached;
    private CanvasGroup overlayCanvasGroup;
    private float nightVisionBlend;
    private float lastNightVisionBattery = 1f;
    private float nightVisionIntensity;
    private float nightVisionGrain;
    private float nightVisionInterference;
    private bool nightVisionFlickerEnabled;
    private int nightVisionTintPreset;
    private Color nightVisionBaseTintColor;
    private float nightVisionLowBatteryThreshold = 0.15f;
    private bool originalColorAdjustmentsActive;
    private bool originalSaturationOverride;
    private bool originalContrastOverride;
    private bool originalExposureOverride;
    private bool originalColorFilterOverride;
    private float originalSaturation;
    private float originalContrast;
    private float originalPostExposure;
    private Color originalColorFilter;
    private bool originalFilmGrainActive;
    private bool originalFilmGrainOverride;
    private float originalFilmGrainIntensity;
    private bool originalVignetteActive;
    private bool originalVignetteIntensityOverride;
    private bool originalVignetteSmoothnessOverride;
    private float originalVignetteIntensity;
    private float originalVignetteSmoothness;
    private GameManager subscribedGameManager;
    private PlayerController player;
    private bool gameplayVisible;
    private bool radarVisible;
    private bool wasWatchingMonster;
    private bool wasMonsterPursuing;
    private bool staticEffectsEnabled = true;
    private float staticIntensity;
    private float nearbyThreat;
    private float lastThreatScanTime;
    private float nextProximityCueTime;
    private float burstStartedAt = -100f;
    private float burstStrength;
    private float staticFadeVelocity;
    private float hudFrameTimer;
    private float nextStaticFrameTime;
    private float nextTearUpdateTime;
    private int hudFrameIndex;

    private sealed class TearBand
    {
        public RawImage image;
        public RectTransform rect;
        public CanvasGroup group;
    }

    public float DefaultStaticIntensity => settings.defaultStaticIntensity;
    public float MaximumStaticIntensity => settings.maximumStaticIntensity;
    public bool StaticEffectsEnabled => staticEffectsEnabled;
    public int NightVisionTintPreset => nightVisionTintPreset;
    public Color NightVisionTintColor => settings.nightVisionTintColor;

    /// <summary>Creates the non-interactive overlays and animated recording HUD.</summary>
    public void Build(Transform canvasRoot, Texture2D[] hudFrames, float hudFramesPerSecond,
        Texture2D scanlines, Texture2D vignette, RenderTexture gameplayImage,
        PresentationSettings overlaySettings)
    {
        if (canvasRoot == null || hudFrames == null || scanlines == null || vignette == null)
        {
            Debug.LogWarning("VHS overlays need the assigned HUD, scanline, and vignette textures.", this);
            return;
        }

        settings = overlaySettings ?? new PresentationSettings();
        nightVisionBaseTintColor = settings.nightVisionTintColor;
        settings.maximumStaticIntensity = Mathf.Clamp01(settings.maximumStaticIntensity);
        settings.defaultStaticIntensity = Mathf.Clamp(
            settings.defaultStaticIntensity, 0f, settings.maximumStaticIntensity);
        settings.nearbyMonsterDistance = Mathf.Max(1f, settings.nearbyMonsterDistance);
        settings.nearbyThreatScanInterval = Mathf.Max(0.05f, settings.nearbyThreatScanInterval);
        settings.burstFadeDuration = Mathf.Max(0.05f, settings.burstFadeDuration);
        settings.staticFadeInDuration = Mathf.Max(0.01f, settings.staticFadeInDuration);
        settings.staticFadeOutDuration = Mathf.Max(0.01f, settings.staticFadeOutDuration);
        settings.staticFramesPerSecond = Mathf.Clamp(settings.staticFramesPerSecond, 1, 24);
        settings.staticPixelDensity = Mathf.Clamp(settings.staticPixelDensity, 0f, 0.12f);
        settings.staticPixelBlockSize = Mathf.Clamp(settings.staticPixelBlockSize, 1, 12);
        settings.nightVisionTransitionDuration = Mathf.Max(0.01f, settings.nightVisionTransitionDuration);

        recordingHudFrames = System.Array.FindAll(hudFrames, frame => frame != null);
        if (recordingHudFrames.Length == 0)
        {
            Debug.LogWarning("The LESED recording HUD frame list is empty.", this);
            return;
        }
        recordingHudFramesPerSecond = Mathf.Clamp(hudFramesPerSecond, 1f, 30f);

        if (overlayRoot != null) Destroy(overlayRoot);
        if (proceduralStaticTexture != null) Destroy(proceduralStaticTexture);
        overlayRoot = new GameObject("VHS Found Footage", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        overlayRoot.transform.SetParent(canvasRoot, false);
        RectTransform rootRect = overlayRoot.GetComponent<RectTransform>();
        Stretch(rootRect);
        Canvas overlayCanvas = overlayRoot.GetComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        Canvas parentCanvas = canvasRoot.GetComponent<Canvas>();
        overlayCanvas.sortingOrder = parentCanvas != null
            ? parentCanvas.sortingOrder + settings.overlaySortingOrderOffset
            : settings.fallbackSortingOrder;
        overlayCanvasGroup = overlayRoot.GetComponent<CanvasGroup>();
        overlayCanvasGroup.alpha = 0f;
        overlayCanvasGroup.interactable = false;
        overlayCanvasGroup.blocksRaycasts = false;

        CreateOverlay("Vignette", vignette, overlayRoot.transform, settings.vignetteOpacity);
        scanlineImage = CreateOverlay("Scanlines", scanlines, overlayRoot.transform, settings.scanlineOpacity);
        proceduralStaticTexture = new Texture2D(StaticTextureWidth, StaticTextureHeight,
            TextureFormat.RGBA32, false)
        {
            name = "Procedural VHS Static",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        proceduralStaticPixels = new Color32[StaticTextureWidth * StaticTextureHeight];
        RawImage staticImage = CreateOverlay("Procedural Static", proceduralStaticTexture,
            overlayRoot.transform, 1f, out staticGroup);
        staticOverlayObject = staticImage.gameObject;
        GenerateProceduralStaticFrame(0f);
        // Do not flash a full-strength noise texture for the first frame before
        // the saved static setting has been applied.
        staticGroup.alpha = 0f;
        if (gameplayImage != null)
            BuildTearBands(gameplayImage);
        recordingHudImage = CreateOverlay("Recording HUD", recordingHudFrames[0], overlayRoot.transform, 1f);
        BuildNightVisionBatteryWarning(overlayRoot.transform);

        overlayRoot.transform.SetAsLastSibling();
        // Migrate saved values to the current procedural-static intensity scale.
        bool migrateStaticPreference = PlayerPrefs.GetInt(StaticIntensityPreferenceVersionKey, 0) <
                                       StaticIntensityPreferenceVersion;
        staticIntensity = migrateStaticPreference
            ? settings.defaultStaticIntensity
            : Mathf.Clamp(
                PlayerPrefs.GetFloat(StaticIntensityPreferenceKey, settings.defaultStaticIntensity),
                0f,
                settings.maximumStaticIntensity);
        staticEffectsEnabled = PlayerPrefs.GetInt(StaticEnabledPreferenceKey,
            settings.staticEffectsEnabledByDefault ? 1 : 0) == 1;
        nightVisionIntensity = Mathf.Clamp01(PlayerPrefs.GetFloat(
            NightVisionIntensityPreferenceKey, settings.nightVisionIntensity));
        nightVisionGrain = Mathf.Clamp01(PlayerPrefs.GetFloat(
            NightVisionGrainPreferenceKey, settings.nightVisionGrain));
        nightVisionInterference = Mathf.Clamp01(PlayerPrefs.GetFloat(
            NightVisionInterferencePreferenceKey, settings.nightVisionInterference));
        nightVisionFlickerEnabled = PlayerPrefs.GetInt(NightVisionFlickerPreferenceKey,
            settings.nightVisionFlickerEnabled ? 1 : 0) == 1;
        nightVisionTintPreset = Mathf.Clamp(PlayerPrefs.GetInt(NightVisionTintPreferenceKey, 0), 0, 2);
        settings.nightVisionTintColor = GetNightVisionTintForPreset(nightVisionTintPreset);
        PlayerPrefs.SetFloat(StaticIntensityPreferenceKey, staticIntensity);
        PlayerPrefs.SetInt(StaticIntensityPreferenceVersionKey, StaticIntensityPreferenceVersion);
        PlayerPrefs.Save();
        player = FindFirstObjectByType<PlayerController>();
        ConfigureVntgProfile();
        SetGameplayVisible(false);
        SetStaticEnabled(staticEffectsEnabled, false);
        SetScanlinesEnabled(PlayerPrefs.GetInt(ScanlinesPreferenceKey, 1) == 1);
    }

    /// <summary>Releases the runtime-generated static texture when the controller is destroyed.</summary>
    private void OnDestroy()
    {
        if (proceduralStaticTexture != null)
            Destroy(proceduralStaticTexture);
    }

    /// <summary>Subscribes to game-state changes so reset and game-over events can trigger visual bursts.</summary>
    private void OnEnable()
    {
        SubscribeToGameManager();
    }

    private void Start()
    {
        // The scene GameManager may initialize after this runtime-built UI object.
        SubscribeToGameManager();
    }

    private void SubscribeToGameManager()
    {
        GameManager manager = GameManager.Instance;
        if (manager == subscribedGameManager) return;
        if (subscribedGameManager != null)
            subscribedGameManager.StateChanged -= HandleGameStateChanged;
        subscribedGameManager = manager;
        if (subscribedGameManager != null)
            subscribedGameManager.StateChanged += HandleGameStateChanged;
    }

    /// <summary>Removes the game-state event subscription when this overlay is disabled.</summary>
    private void OnDisable()
    {
        if (subscribedGameManager != null)
            subscribedGameManager.StateChanged -= HandleGameStateChanged;
        subscribedGameManager = null;
    }

    /// <summary>Animates visible overlays and scans nearby threats only while an overlay is being shown.</summary>
    private void Update()
    {
        UpdateRecordingHudAnimation();
        UpdateNightVisionVolumeTransition();
        UpdateOverlayVisibility();
        if (staticGroup == null) return;

        bool overlayVisible = radarVisible || (gameplayVisible && nightVisionEnabled);
        if (!overlayVisible)
        {
            nearbyThreat = 0f;
            wasWatchingMonster = false;
            wasMonsterPursuing = false;
        }
        else if (Time.unscaledTime >= lastThreatScanTime)
        {
            lastThreatScanTime = Time.unscaledTime + settings.nearbyThreatScanInterval;
            ScanForNearbyThreat();
        }

        float burst = GetBurstEnvelope();
        float staticActivity = Mathf.Max(nearbyThreat, burst);
        UpdateNightVisionInterference(staticActivity);
        UpdateTearBands(staticActivity);
        if (overlayVisible && staticEffectsEnabled && staticIntensity > 0f &&
            Time.unscaledTime >= nextStaticFrameTime)
        {
            float dynamicFrameRate = Mathf.Lerp(settings.staticFramesPerSecond, 24f, staticActivity);
            nextStaticFrameTime = Time.unscaledTime + 1f / dynamicFrameRate;
            GenerateProceduralStaticFrame(staticActivity);
        }
        float targetOpacity = 0f;
        if (overlayVisible && staticEffectsEnabled && staticIntensity > 0f)
        {
            float explorationOpacity = Mathf.Lerp(settings.minimumStaticOpacity,
                settings.nearbyStaticOpacity, nearbyThreat);
            targetOpacity = Mathf.Max(explorationOpacity, settings.eventStaticOpacity * burstStrength * burst);
            targetOpacity *= staticIntensity;
        }

        float fadeDuration = targetOpacity > staticGroup.alpha
            ? settings.staticFadeInDuration
            : settings.staticFadeOutDuration;
        staticGroup.alpha = Mathf.SmoothDamp(staticGroup.alpha, targetOpacity,
            ref staticFadeVelocity, fadeDuration,
            Mathf.Infinity, Time.unscaledDeltaTime);
    }

    /// <summary>Builds one low-resolution frame of sparse monochrome analog noise in memory.</summary>
    private void GenerateProceduralStaticFrame(float activity)
    {
        if (proceduralStaticTexture == null || proceduralStaticPixels == null) return;

        System.Array.Clear(proceduralStaticPixels, 0, proceduralStaticPixels.Length);
        int blockSize = settings.staticPixelBlockSize;
        int gridWidth = Mathf.CeilToInt((float)StaticTextureWidth / blockSize);
        int gridHeight = Mathf.CeilToInt((float)StaticTextureHeight / blockSize);
        float density = Mathf.Min(settings.staticPixelDensity * Mathf.Lerp(1f, 2.2f, activity), 0.18f);

        // Scatter chunky grayscale blocks across a transparent field.
        for (int gridY = 0; gridY < gridHeight; gridY++)
        {
            for (int gridX = 0; gridX < gridWidth; gridX++)
            {
                if (staticRandom.NextDouble() < density)
                    FillStaticBlock(gridX * blockSize, gridY * blockSize, blockSize,
                        ChooseStaticShade(), (byte)staticRandom.Next(145, 256));
            }
        }

        // Cluster extra blocks into uneven patches instead of covering the
        // whole screen with uniform grain.
        int patchCount = staticRandom.Next(5, 11) + Mathf.RoundToInt(activity * 8f);
        for (int patch = 0; patch < patchCount; patch++)
        {
            int patchX = staticRandom.Next(0, gridWidth);
            int patchY = staticRandom.Next(0, gridHeight);
            int patchWidth = staticRandom.Next(3, 12);
            int patchHeight = staticRandom.Next(2, 7);
            for (int y = patchY; y < Mathf.Min(gridHeight, patchY + patchHeight); y++)
            {
                for (int x = patchX; x < Mathf.Min(gridWidth, patchX + patchWidth); x++)
                {
                    if (staticRandom.NextDouble() < 0.48d)
                        FillStaticBlock(x * blockSize, y * blockSize, blockSize,
                            ChooseStaticShade(), (byte)staticRandom.Next(155, 256));
                }
            }
        }

        AddHorizontalInterferenceBands(blockSize, activity);

        proceduralStaticTexture.SetPixels32(proceduralStaticPixels);
        proceduralStaticTexture.Apply(false, false);
    }

    private byte ChooseStaticShade()
    {
        switch (staticRandom.Next(0, 5))
        {
            case 0: return (byte)staticRandom.Next(10, 65);
            case 1: return (byte)staticRandom.Next(190, 256);
            default: return (byte)staticRandom.Next(75, 190);
        }
    }

    private void FillStaticBlock(int x, int y, int size, byte shade, byte alpha)
    {
        Color32 pixel = new Color32(shade, shade, shade, alpha);
        int maxY = Mathf.Min(StaticTextureHeight, y + size);
        int maxX = Mathf.Min(StaticTextureWidth, x + size);
        for (int pixelY = y; pixelY < maxY; pixelY++)
        {
            int row = pixelY * StaticTextureWidth;
            for (int pixelX = x; pixelX < maxX; pixelX++)
                proceduralStaticPixels[row + pixelX] = pixel;
        }
    }

    private void AddHorizontalInterferenceBands(int blockSize, float activity)
    {
        int bandCount = staticRandom.Next(1, 4) + Mathf.RoundToInt(activity * 3f);
        for (int band = 0; band < bandCount; band++)
        {
            int startY = staticRandom.Next(0, StaticTextureHeight);
            int height = blockSize * staticRandom.Next(1, 3);
            int startX = staticRandom.Next(0, StaticTextureWidth / 2);
            int width = staticRandom.Next(StaticTextureWidth / 4, StaticTextureWidth + 1);
            byte shade = (byte)staticRandom.Next(80, 240);
            float bandStrength = settings.horizontalBandOpacity * Mathf.Lerp(0.65f, 1f, activity);
            byte alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(25f, 180f, bandStrength));
            int endX = Mathf.Min(StaticTextureWidth, startX + width);
            int endY = Mathf.Min(StaticTextureHeight, startY + height);
            for (int y = startY; y < endY; y++)
            {
                int row = y * StaticTextureWidth;
                for (int x = startX; x < endX; x++)
                {
                    if (staticRandom.NextDouble() < 0.72d)
                        proceduralStaticPixels[row + x] = new Color32(shade, shade, shade, alpha);
                }
            }
        }
    }

    private void BuildTearBands(Texture source)
    {
        for (int i = 0; i < tearBands.Length; i++)
        {
            GameObject bandObject = new GameObject("Analog Tear Band " + i,
                typeof(RectTransform), typeof(RawImage), typeof(CanvasGroup));
            bandObject.transform.SetParent(overlayRoot.transform, false);
            RectTransform rect = bandObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.52f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            RawImage image = bandObject.GetComponent<RawImage>();
            image.texture = source;
            image.raycastTarget = false;
            CanvasGroup group = bandObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            bandObject.SetActive(false);
            tearBands[i] = new TearBand { image = image, rect = rect, group = group };
        }
    }

    /// <summary>Briefly offsets narrow scene strips when static signals a pursuit or horror event.</summary>
    private void UpdateTearBands(float activity)
    {
        bool nightVisionTear = nightVisionEnabled && nightVisionInterference > 0f;
        bool regularTear = staticEffectsEnabled && staticIntensity > 0f;
        bool shouldTear = (regularTear || nightVisionTear) && activity >= 0.58f;
        if (!shouldTear)
        {
            for (int i = 0; i < tearBands.Length; i++)
            {
                if (tearBands[i] == null) continue;
                tearBands[i].group.alpha = 0f;
                tearBands[i].image.gameObject.SetActive(false);
            }
            return;
        }

        if (Time.unscaledTime >= nextTearUpdateTime)
        {
            nextTearUpdateTime = Time.unscaledTime + staticRandom.Next(6, 17) * 0.01f;
            for (int i = 0; i < tearBands.Length; i++)
            {
                TearBand band = tearBands[i];
                if (band == null) continue;
                float y = staticRandom.Next(10, 90) * 0.01f;
                float height = staticRandom.Next(1, 4) * 0.006f;
                band.rect.anchorMin = new Vector2(0f, y);
                band.rect.anchorMax = new Vector2(1f, Mathf.Min(1f, y + height));
                band.rect.offsetMin = Vector2.zero;
                band.rect.offsetMax = Vector2.zero;
                band.rect.anchoredPosition = new Vector2(
                    (float)(staticRandom.NextDouble() * 2d - 1d) * settings.horizontalTearMaxOffsetPixels,
                    0f);
                band.image.uvRect = new Rect(0f, y, 1f, height);
                float strength = regularTear ? staticIntensity : 0f;
                if (nightVisionTear)
                    strength = Mathf.Max(strength, nightVisionInterference * 0.8f);
                band.group.alpha = Mathf.Clamp01(strength * activity * 0.55f);
                band.image.gameObject.SetActive(true);
            }
        }
    }

    /// <summary>Shows the camcorder layers only during night vision, while keeping radar overlays available.</summary>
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
        UpdateOverlayVisibility();
    }

    /// <summary>Shows scanner scanlines without leaving the camcorder recording frame visible.</summary>
    public void SetRadarVisible(bool visible)
    {
        radarVisible = visible;
        if (recordingHudImage != null)
            recordingHudImage.gameObject.SetActive(!visible && gameplayVisible && nightVisionEnabled);
        UpdateOverlayVisibility();
    }

    private void UpdateOverlayVisibility()
    {
        if (overlayRoot == null || overlayCanvasGroup == null) return;
        bool shouldShow = radarVisible || (gameplayVisible && nightVisionEnabled);
        if (shouldShow && !overlayRoot.activeSelf)
            overlayRoot.SetActive(true);

        float duration = Mathf.Max(0.01f, settings.nightVisionTransitionDuration);
        overlayCanvasGroup.alpha = Mathf.MoveTowards(overlayCanvasGroup.alpha,
            shouldShow ? 1f : 0f, Time.unscaledDeltaTime / duration);
        if (!shouldShow && overlayCanvasGroup.alpha <= 0.001f && overlayRoot.activeSelf)
            overlayRoot.SetActive(false);
    }

    /// <summary>Applies a green, grainy camcorder night-vision look to the gameplay camera.</summary>
    public bool SetNightVisionEnabled(bool enabled)
    {
        if (nightVisionEnabled == enabled) return true;

        if (enabled && !nightVisionSettingsCached && TryGetNightVisionSettings())
        {
            CacheNightVisionSettings();
        }

        nightVisionEnabled = enabled;
        if (enabled && recordingHudFrames != null && recordingHudFrames.Length > 0)
        {
            hudFrameIndex = 0;
            hudFrameTimer = 0f;
            if (recordingHudImage != null)
                recordingHudImage.texture = recordingHudFrames[0];
        }
        if (nightVisionLowBatteryWarning != null)
            nightVisionLowBatteryWarning.gameObject.SetActive(enabled &&
                lastNightVisionBattery <= nightVisionLowBatteryThreshold && lastNightVisionBattery > 0f);
        UpdateOverlayVisibility();
        if (enabled) TriggerBurst(0.18f);
        return true;
    }

    private void UpdateNightVisionVolumeTransition()
    {
        float duration = Mathf.Max(0.01f, settings.nightVisionTransitionDuration);
        nightVisionBlend = Mathf.MoveTowards(nightVisionBlend, nightVisionEnabled ? 1f : 0f,
            Time.unscaledDeltaTime / duration);
        if (!nightVisionSettingsCached) return;
        if (nightVisionBlend <= 0.001f)
        {
            RestoreNightVisionSettings();
            return;
        }

        float blend = nightVisionBlend;
        nightVisionColorAdjustments.active = true;
        nightVisionColorAdjustments.saturation.overrideState = true;
        nightVisionColorAdjustments.saturation.value = Mathf.Lerp(originalSaturation, -100f, blend);
        nightVisionColorAdjustments.contrast.overrideState = true;
        nightVisionColorAdjustments.contrast.value = Mathf.Lerp(originalContrast,
            Mathf.Lerp(8f, 26f, nightVisionIntensity), blend);
        nightVisionColorAdjustments.postExposure.overrideState = true;
        nightVisionColorAdjustments.postExposure.value = Mathf.Lerp(originalPostExposure,
            Mathf.Lerp(0.15f, 0.65f, nightVisionIntensity), blend);
        nightVisionColorAdjustments.colorFilter.overrideState = true;
        nightVisionColorAdjustments.colorFilter.value = Color.Lerp(originalColorFilter,
            settings.nightVisionTintColor, blend);

        nightVisionFilmGrain.active = true;
        nightVisionFilmGrain.intensity.overrideState = true;
        nightVisionFilmGrain.intensity.value = Mathf.Lerp(originalFilmGrainIntensity,
            nightVisionGrain * 0.42f, blend);
        nightVisionVignette.active = true;
        nightVisionVignette.intensity.overrideState = true;
        nightVisionVignette.intensity.value = Mathf.Lerp(originalVignetteIntensity, 0.24f, blend);
        nightVisionVignette.smoothness.overrideState = true;
        nightVisionVignette.smoothness.value = Mathf.Lerp(originalVignetteSmoothness, 0.38f, blend);
    }

    private void BuildNightVisionBatteryWarning(Transform parent)
    {
        GameObject labelObject = new GameObject("Night Vision Low Battery Warning",
            typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(1f, 1f);
        labelRect.anchoredPosition = new Vector2(-110f, -112f);
        labelRect.sizeDelta = new Vector2(210f, 28f);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        if (label.font == null)
            label.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.text = "NV BATTERY LOW";
        label.fontSize = 17f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Right;
        label.color = new Color(1f, 0.65f, 0.25f, 1f);
        label.outlineColor = Color.black;
        label.outlineWidth = 0.2f;
        label.raycastTarget = false;
        nightVisionLowBatteryWarning = label;
        nightVisionLowBatteryWarning.gameObject.SetActive(false);
    }

    /// <summary>Shows a small warning only while night vision is active and charge is low.</summary>
    public void SetNightVisionBattery(float normalizedCharge, float lowBatteryThreshold = 0.15f)
    {
        lastNightVisionBattery = Mathf.Clamp01(normalizedCharge);
        nightVisionLowBatteryThreshold = Mathf.Clamp01(lowBatteryThreshold);
        if (nightVisionLowBatteryWarning != null)
            nightVisionLowBatteryWarning.gameObject.SetActive(nightVisionEnabled &&
                lastNightVisionBattery > 0f && lastNightVisionBattery <= nightVisionLowBatteryThreshold);
    }

    /// <summary>Persists and applies the camcorder image amplification preference.</summary>
    public void SetNightVisionIntensity(float value)
    {
        nightVisionIntensity = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(NightVisionIntensityPreferenceKey, nightVisionIntensity);
        PlayerPrefs.Save();
        ApplyNightVisionSettings();
    }

    /// <summary>Persists and applies the night-vision electronic grain preference.</summary>
    public void SetNightVisionGrain(float value)
    {
        nightVisionGrain = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(NightVisionGrainPreferenceKey, nightVisionGrain);
        PlayerPrefs.Save();
        ApplyNightVisionSettings();
    }

    /// <summary>Persists the amount of threat-driven screen interference.</summary>
    public void SetNightVisionInterference(float value)
    {
        nightVisionInterference = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(NightVisionInterferencePreferenceKey, nightVisionInterference);
        PlayerPrefs.Save();
    }

    /// <summary>Persists whether monster proximity creates brief image flicker.</summary>
    public void SetNightVisionFlicker(bool enabled)
    {
        nightVisionFlickerEnabled = enabled;
        PlayerPrefs.SetInt(NightVisionFlickerPreferenceKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Applies and saves one of the green phosphor tints from camera settings.</summary>
    public void SetNightVisionTintPreset(int preset)
    {
        nightVisionTintPreset = Mathf.Clamp(preset, 0, 2);
        settings.nightVisionTintColor = GetNightVisionTintForPreset(nightVisionTintPreset);
        PlayerPrefs.SetInt(NightVisionTintPreferenceKey, nightVisionTintPreset);
        PlayerPrefs.Save();
        ApplyNightVisionSettings();
    }

    private Color GetNightVisionTintForPreset(int preset)
    {
        switch (preset)
        {
            case 1:
                return Color.Lerp(nightVisionBaseTintColor, new Color(0.015f, 0.32f, 0.055f, 1f), 0.48f);
            case 2:
                return Color.Lerp(nightVisionBaseTintColor, new Color(0.56f, 1f, 0.66f, 1f), 0.42f);
            default:
                return nightVisionBaseTintColor;
        }
    }

    private void ApplyNightVisionSettings()
    {
        if (nightVisionSettingsCached)
            UpdateNightVisionVolumeTransition();
    }

    private void UpdateNightVisionInterference(float activity)
    {
        if (!nightVisionEnabled || !nightVisionSettingsCached) return;
        float interference = Mathf.Clamp01(activity * nightVisionInterference);
        float flicker = nightVisionFlickerEnabled
            ? (Mathf.PerlinNoise(Time.unscaledTime * 18f, 3.17f) - 0.5f) * 2f * interference * 0.14f
            : 0f;
        nightVisionFilmGrain.intensity.value = Mathf.Clamp01(
            nightVisionGrain * 0.42f + interference * 0.45f + burstStrength * GetBurstEnvelope() * 0.25f);
        nightVisionColorAdjustments.postExposure.value = Mathf.Lerp(0.15f, 0.65f,
            nightVisionIntensity) + flicker;
    }

    private bool TryGetNightVisionSettings()
    {
        Volume volume = FindFirstObjectByType<Volume>();
        if (volume == null) return false;
        VolumeProfile profile = volume.profile;
        if (profile == null) return false;

        if (!profile.TryGet(out nightVisionColorAdjustments))
            nightVisionColorAdjustments = profile.Add<ColorAdjustments>(true);
        if (!profile.TryGet(out nightVisionFilmGrain))
            nightVisionFilmGrain = profile.Add<FilmGrain>(true);
        if (!profile.TryGet(out nightVisionVignette))
            nightVisionVignette = profile.Add<Vignette>(true);

        return nightVisionColorAdjustments != null && nightVisionFilmGrain != null &&
               nightVisionVignette != null;
    }

    private void CacheNightVisionSettings()
    {
        originalColorAdjustmentsActive = nightVisionColorAdjustments.active;
        originalSaturationOverride = nightVisionColorAdjustments.saturation.overrideState;
        originalContrastOverride = nightVisionColorAdjustments.contrast.overrideState;
        originalExposureOverride = nightVisionColorAdjustments.postExposure.overrideState;
        originalColorFilterOverride = nightVisionColorAdjustments.colorFilter.overrideState;
        originalSaturation = nightVisionColorAdjustments.saturation.value;
        originalContrast = nightVisionColorAdjustments.contrast.value;
        originalPostExposure = nightVisionColorAdjustments.postExposure.value;
        originalColorFilter = nightVisionColorAdjustments.colorFilter.value;
        originalFilmGrainActive = nightVisionFilmGrain.active;
        originalFilmGrainOverride = nightVisionFilmGrain.intensity.overrideState;
        originalFilmGrainIntensity = nightVisionFilmGrain.intensity.value;
        originalVignetteActive = nightVisionVignette.active;
        originalVignetteIntensityOverride = nightVisionVignette.intensity.overrideState;
        originalVignetteSmoothnessOverride = nightVisionVignette.smoothness.overrideState;
        originalVignetteIntensity = nightVisionVignette.intensity.value;
        originalVignetteSmoothness = nightVisionVignette.smoothness.value;
        nightVisionSettingsCached = true;
    }

    private void RestoreNightVisionSettings()
    {
        if (!nightVisionSettingsCached) return;

        nightVisionColorAdjustments.active = originalColorAdjustmentsActive;
        nightVisionColorAdjustments.saturation.overrideState = originalSaturationOverride;
        nightVisionColorAdjustments.contrast.overrideState = originalContrastOverride;
        nightVisionColorAdjustments.postExposure.overrideState = originalExposureOverride;
        nightVisionColorAdjustments.colorFilter.overrideState = originalColorFilterOverride;
        nightVisionColorAdjustments.saturation.value = originalSaturation;
        nightVisionColorAdjustments.contrast.value = originalContrast;
        nightVisionColorAdjustments.postExposure.value = originalPostExposure;
        nightVisionColorAdjustments.colorFilter.value = originalColorFilter;
        nightVisionFilmGrain.active = originalFilmGrainActive;
        nightVisionFilmGrain.intensity.overrideState = originalFilmGrainOverride;
        nightVisionFilmGrain.intensity.value = originalFilmGrainIntensity;
        nightVisionVignette.active = originalVignetteActive;
        nightVisionVignette.intensity.overrideState = originalVignetteIntensityOverride;
        nightVisionVignette.smoothness.overrideState = originalVignetteSmoothnessOverride;
        nightVisionVignette.intensity.value = originalVignetteIntensity;
        nightVisionVignette.smoothness.value = originalVignetteSmoothness;
        nightVisionSettingsCached = false;
    }

    /// <summary>Sets and persists the player's preferred static amount. Zero disables all static.</summary>
    public void SetStaticIntensity(float value)
    {
        staticIntensity = Mathf.Clamp(value, 0f, settings.maximumStaticIntensity);
        PlayerPrefs.SetFloat(StaticIntensityPreferenceKey, staticIntensity);
        PlayerPrefs.SetInt(StaticIntensityPreferenceVersionKey, StaticIntensityPreferenceVersion);
        PlayerPrefs.Save();
        if (staticIntensity <= 0f && staticGroup != null)
        {
            staticGroup.alpha = 0f;
            staticFadeVelocity = 0f;
        }
    }

    /// <summary>Enables or disables the static layer and persists the player's choice.</summary>
    public void SetStaticEnabled(bool enabled, bool savePreference = true)
    {
        staticEffectsEnabled = enabled;
        if (savePreference)
        {
            PlayerPrefs.SetInt(StaticEnabledPreferenceKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        if (staticOverlayObject != null)
            staticOverlayObject.SetActive(enabled);
        if (!enabled && staticGroup != null)
        {
            staticGroup.alpha = 0f;
            staticFadeVelocity = 0f;
        }
    }

    /// <summary>Toggles the LESED scanline layer without changing its original texture.</summary>
    public void SetScanlinesEnabled(bool enabled)
    {
        if (scanlineImage != null)
            scanlineImage.gameObject.SetActive(enabled);
    }

    /// <summary>Starts an overlay burst when the game resets or reaches game over.</summary>
    private void HandleGameStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Resetting)
            TriggerBurst(settings.resetBurstStrength);
        else if (state == GameManager.GameState.GameOver)
            TriggerBurst(settings.gameOverBurstStrength);
    }

    /// <summary>Starts or strengthens a temporary static burst.</summary>
    private void TriggerBurst(float strength)
    {
        burstStartedAt = Time.unscaledTime;
        burstStrength = Mathf.Max(burstStrength * GetBurstEnvelope(), Mathf.Clamp01(strength));
    }

    /// <summary>Returns the burst's current hold-and-fade amount.</summary>
    private float GetBurstEnvelope()
    {
        if (burstStrength <= 0f) return 0f;
        float elapsed = Time.unscaledTime - burstStartedAt;
        if (elapsed <= settings.burstHoldDuration) return 1f;
        float fade = Mathf.Clamp01((elapsed - settings.burstHoldDuration) / settings.burstFadeDuration);
        float envelope = 1f - Mathf.SmoothStep(0f, 1f, fade);
        if (envelope <= 0.001f) burstStrength = 0f;
        return envelope;
    }

    /// <summary>Finds the closest registered monster and updates threat-driven overlay feedback.</summary>
    private void ScanForNearbyThreat()
    {
        if (player == null)
        {
            nearbyThreat = Mathf.MoveTowards(nearbyThreat, 0f,
                Time.unscaledDeltaTime * settings.staticFadeSpeed);
            return;
        }

        Vector3 playerPosition = player.transform.position;
        float searchDistance = settings.nearbyMonsterDistance;
        float nearestDistanceSquared = searchDistance * searchDistance;
        bool watchingMonster = false;
        bool monsterPursuing = false;
        for (int index = 0; index < GazeRegistry.Count; index++)
        {
            if (!(GazeRegistry.GetAt(index) is Monster monster) || monster == null || !monster.isActiveAndEnabled)
                continue;

            float distanceSquared = (monster.GazePosition - playerPosition).sqrMagnitude;
            if (distanceSquared < nearestDistanceSquared)
                nearestDistanceSquared = distanceSquared;
            watchingMonster |= monster.IsBeingGazedAt;
            monsterPursuing |= monster.IsPursuing;
        }

        float nearestDistance = Mathf.Sqrt(nearestDistanceSquared);
        float targetThreat = Mathf.Clamp01(1f - nearestDistance / searchDistance);
        if (monsterPursuing)
            targetThreat = Mathf.Max(targetThreat, settings.pursuitStaticStrength);
        nearbyThreat = Mathf.MoveTowards(nearbyThreat, targetThreat,
            Time.unscaledDeltaTime * settings.nearbyThreatFadeSpeed);
        bool gameplayActive = GameManager.Instance == null ||
                              GameManager.Instance.CurrentState == GameManager.GameState.Playing;
        if (gameplayVisible && !radarVisible && gameplayActive &&
            targetThreat >= settings.proximityCueThreshold &&
            Time.unscaledTime >= nextProximityCueTime)
        {
            AudioManager.Instance?.PlayCameraProximityCue(
                playerPosition + Vector3.up * 1.5f, targetThreat);
            nextProximityCueTime = Time.unscaledTime + Mathf.Lerp(
                settings.proximityCueMaximumInterval,
                settings.proximityCueMinimumInterval,
                targetThreat);
        }

        if (watchingMonster && !wasWatchingMonster)
            TriggerBurst(settings.watchedMonsterBurstStrength);
        if (monsterPursuing && !wasMonsterPursuing)
            TriggerBurst(settings.detectionBurstStrength);
        wasWatchingMonster = watchingMonster;
        wasMonsterPursuing = monsterPursuing;
    }

    /// <summary>Configures the runtime CRT volume profile for the VHS presentation.</summary>
    private void ConfigureVntgProfile()
    {
        Volume volume = FindFirstObjectByType<Volume>();
        if (volume == null) return;

        VolumeProfile runtimeProfile;
        try
        {
            runtimeProfile = volume.profile;
        }
        catch (MissingReferenceException exception)
        {
            // A broken serialized volume component must not prevent the menu and
            // gameplay UI from starting. The image overlays remain available;
            // only runtime VNTG modulation is skipped for this session.
            vntgSettings = null;
            Debug.LogWarning(
                "The active Volume Profile contains a missing component reference. " +
                "VHS image overlays will remain active, but VNTG modulation is disabled until the profile is repaired. " +
                exception.Message,
                volume);
            return;
        }

        if (runtimeProfile == null) return;
        if (!runtimeProfile.TryGet(out vntgSettings))
            vntgSettings = runtimeProfile.Add<CRTSettings>(true);
        if (vntgSettings == null) return;

        // The temporal CRT pass can hold old frames and make the flashlight
        // appear to pulse. The recording HUD is drawn by the Canvas overlay.
        vntgSettings.Enabled.value = false;
        vntgSettings.EnableScreenSettings.value = false;
        vntgSettings.EnableNoise.value = false;
        vntgSettings.NoiseScale.value = settings.noiseScale;
        vntgSettings.NoiseRBGOffsetX.value = settings.noiseOffsetX;
        vntgSettings.NoiseRBGOffsetY.value = settings.noiseOffsetY;
        vntgSettings.NoiseSpeed.value = settings.noiseSpeed;
        vntgSettings.NoiseFade.value = settings.baseNoiseFade;

        vntgSettings.EnableScanlines.value = false;
        vntgSettings.EnableVignette.value = false;
        vntgSettings.EnableGlitch.value = false;
        vntgSettings.EnableTrackerLine.value = false;
        vntgSettings.EnableSignalInterference.value = false;
        vntgSettings.InterferenceFrequency.value = settings.interferenceFrequency;
        vntgSettings.InterferenceAmplitude.value = settings.baseInterferenceAmplitude;
        vntgSettings.EnableChromaticAberration.value = false;
        vntgSettings.EnableScreenBend.value = false;
        vntgSettings.EnableInterlacedRendering.value = false;
        vntgSettings.EnableClampColor.value = false;
        vntgSettings.EnableColorAdjustment.value = false;
        vntgSettings.EnableSubPixels.value = false;
        vntgSettings.EnableUnsharp.value = false;
        vntgSettings.EnableVhs.value = false;
        // VNTG maps this setting in reverse: values near one produce the least smear.
        vntgSettings.VhsSmear.value = settings.vhsSmear;

        if (!runtimeProfile.TryGet(out PSXEffectSettings psxSettings))
            psxSettings = runtimeProfile.Add<PSXEffectSettings>(true);
        if (psxSettings != null)
        {
            psxSettings.Enabled.overrideState = true;
            // Keep the PS1 low-resolution look in the camera texture. This
            // post-process pass can reintroduce a screen-space checker pattern.
            psxSettings.Enabled.value = false;
            // The scene is already rendered into a point-filtered texture,
            // so retain that pixel grid and add restrained PS1 color quantization.
            psxSettings.EnablePixelation.value = false;
            psxSettings.PixelResolution.overrideState = true;
            psxSettings.PixelResolution.value = new Vector2(480f, 270f);
            psxSettings.EnableColorPrecision.overrideState = true;
            psxSettings.EnableColorPrecision.value = true;
            psxSettings.ColorPrecision.overrideState = true;
            psxSettings.ColorPrecision.value = Mathf.Clamp(settings.psxColorPrecision, 8f, 64f);
            // The screen-space dither pattern is visible as a grid over bright
            // flashlight surfaces at this game's low render resolution.
            psxSettings.EnableDither.overrideState = true;
            psxSettings.EnableDither.value = false;
            psxSettings.DitherMode.overrideState = true;
            psxSettings.DitherMode.value = PSXDitherMode.Additive;
            psxSettings.DitherScale.overrideState = true;
            psxSettings.DitherScale.value = Mathf.Clamp01(settings.psxDitherScale);
            psxSettings.DitherThreshold.overrideState = true;
            psxSettings.DitherThreshold.value = Mathf.Clamp01(settings.psxDitherThreshold);
            // Keep fog in the maze lighting setup. The full-screen PSX fog pass
            // darkens unlit pixels around the flashlight and makes its beam look
            // like a hard circular cutout.
            psxSettings.EnableFog.overrideState = true;
            psxSettings.EnableFog.value = false;
            psxSettings.FogColor.overrideState = true;
            psxSettings.FogColor.value = settings.psxFogColor;
            psxSettings.FogDensity.overrideState = true;
            psxSettings.FogDensity.value = Mathf.Clamp(settings.psxFogDensity, 0f, 0.1f);
            psxSettings.FogNoiseStrength.overrideState = true;
            psxSettings.FogNoiseStrength.value = 0.035f;
            psxSettings.FogNoiseScale.overrideState = true;
            psxSettings.FogNoiseScale.value = 0.32f;
            psxSettings.FogNoiseStart.overrideState = true;
            psxSettings.FogNoiseStart.value = 0.55f;
        }
    }

    /// <summary>Advances the recording HUD texture while the gameplay overlay is visible.</summary>
    private void UpdateRecordingHudAnimation()
    {
        if (!nightVisionEnabled || !gameplayVisible || radarVisible ||
            recordingHudImage == null || recordingHudFrames == null ||
            recordingHudFrames.Length < 2)
            return;

        hudFrameTimer += Time.unscaledDeltaTime * recordingHudFramesPerSecond;
        int framesToAdvance = Mathf.FloorToInt(hudFrameTimer);
        if (framesToAdvance <= 0) return;

        hudFrameTimer -= framesToAdvance;
        hudFrameIndex = (hudFrameIndex + framesToAdvance) % recordingHudFrames.Length;
        recordingHudImage.texture = recordingHudFrames[hudFrameIndex];
    }

    /// <summary>Creates an overlay image without returning its alpha group.</summary>
    private static RawImage CreateOverlay(string objectName, Texture2D texture, Transform parent,
        float opacity)
    {
        return CreateOverlay(objectName, texture, parent, opacity, out _);
    }

    /// <summary>Creates a non-interactive overlay image and returns its alpha group.</summary>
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

    /// <summary>Stretches a UI rectangle to fill its parent without offsets.</summary>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

}
