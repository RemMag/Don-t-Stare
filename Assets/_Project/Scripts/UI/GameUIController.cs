using System.Collections;
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HeyHeyThere.PSXHorrorUIFree;

/// <summary>Builds and controls the game's menu, HUD, pause, reset, and result screens.</summary>
[DisallowMultipleComponent]
public sealed partial class GameUIController : MonoBehaviour
{
    [Header("Startup")]
    [SerializeField] private bool showMainMenuOnStart = true;
    [SerializeField] private string nextLevelSceneName = "";

    [Header("PSX Horror UI Kit")]
    [SerializeField] private PixelTheme psxUiTheme;
    [SerializeField] private Sprite[] psxUiSprites;

    [Header("FREEPSXUI Screens")]
    [SerializeField] private bool useFreePsxUi = true;
    [SerializeField] private Texture2D freePsxMainMenu;
    [SerializeField] private Texture2D freePsxQuestion;
    [SerializeField] private Texture2D freePsxTextBlock;

    [Header("VHS Found Footage Overlays")]
    [SerializeField] private Texture2D[] recordingHudFrames;
    [SerializeField, Range(1f, 30f)] private float recordingHudFramesPerSecond = 8f;
    [SerializeField] private Texture2D scanlinesOverlay;
    [SerializeField] private Texture2D vignetteOverlay;
    [SerializeField] private VhsOverlayController.PresentationSettings vhsOverlaySettings =
        new VhsOverlayController.PresentationSettings();

    [Header("Canvas Settings")]
    [SerializeField] private Vector2 canvasReferenceResolution = new Vector2(1920f, 1080f);
    [SerializeField, Range(0f, 1f)] private float canvasWidthHeightMatch = 0.5f;
    [SerializeField] private int canvasSortingOrder = 20;

    [Header("UI Timing")]
    [SerializeField, Range(0f, 1f)] private float menuTitleBaseAlpha = 0.84f;
    [SerializeField, Range(0f, 0.5f)] private float menuTitlePulseAmplitude = 0.1f;
    [SerializeField, Min(0f)] private float menuTitlePulseSpeed = 1.35f;
    [SerializeField, Min(0f)] private float objectiveToastDuration = 2.6f;
    [SerializeField, Min(0.01f)] private float objectiveToastFadeInDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float objectiveToastFadeOutDuration = 0.45f;
    [SerializeField, Min(0f)] private float emergencyFlashPulseDuration = 0.2f;
    [SerializeField, Min(0f)] private float emergencyFlashDeniedDuration = 0.28f;
    [SerializeField, Range(0f, 1f)] private float emergencyFlashPeakOpacity = 0.48f;
    [SerializeField, Min(0f)] private float emergencyFlashHoldDuration = 0.035f;
    [SerializeField, Min(0.01f)] private float emergencyFlashFadeDuration = 0.38f;
    [SerializeField, Min(0.01f)] private float radarTransitionDuration = 0.2f;
    [SerializeField, Min(0.01f)] private float screenFadeOutDuration = 0.28f;
    [SerializeField, Min(0f)] private float screenFadeHoldDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float screenFadeInDuration = 0.42f;

    [Header("Radar Display")]
    [SerializeField, Range(2, 16)] private int radarGridRadius = 8;
    [SerializeField, Min(128f)] private float radarDisplaySize = 760f;
    [SerializeField, Range(0f, 16f)] private float radarGridSpacing = 2f;
    [SerializeField, Range(0.1f, 0.5f)] private float radarContactRadiusRatio = 0.48f;
    [SerializeField, Min(0f)] private float radarSweepDegreesPerSecond = 145f;
    [SerializeField, Range(1f, 90f)] private float radarSweepWidthDegrees = 18f;
    [SerializeField, Min(0.01f)] private float radarMazeRefreshInterval = 0.1f;
    [SerializeField, Min(0.01f)] private float radarContactRefreshInterval = 0.12f;
    [SerializeField, Range(64, 512)] private int radarTextureSize = 256;

    private static bool skipMainMenuOnNextStart;

    private GameManager gameManager;
    private Canvas canvas;
    private GameObject hudPanel;
    private GameObject mainMenuPanel;
    private GameObject settingsPanel;
    private GameObject pausePanel;
    private GameObject inventoryPanel;
    private GameObject briefingPanel;
    private GameObject creditsPanel;
    private GameObject resetPanel;
    private GameObject gameOverPanel;
    private GameObject levelCompletePanel;
    private GameObject quitConfirmPanel;
    private GameObject quitReturnPanel;
    private bool quitWasPlaying;
    private GameObject settingsReturnPanel;
    private GameObject briefingReturnPanel;
    private TMP_Text pauseCheckpointText;
    private TMP_Text difficultyLabel;
    private Button difficultyButton;
    private TMP_Text runTimerText;
    private TMP_Text objectiveText;
    private TMP_Text interactionPromptText;
    private GameObject objectiveToastRoot;
    private GameObject interactionPromptRoot;
    private TMP_Text menuTitleText;
    private TMP_FontAsset freePsxFont;
    private Button fullscreenModeButton;
    private PixelBar flashlightBatteryBar;
    private Slider musicSlider;
    private Slider effectsSlider;
    private Slider mouseSensitivitySlider;
    private Slider staticIntensitySlider;
    private TMP_Text staticIntensityLabel;
    private CanvasGroup flashlightBatteryCanvasGroup;
    private TMP_Text flashlightBatteryLabel;
    private Image flashlightBatteryFill;
    private CanvasGroup objectiveToastGroup;
    private TMP_Text inventoryOrbValue;
    private TMP_Text inventoryFlashlightValue;
    private TMP_Text inventoryCheckpointValue;
    private string lastInventoryCheckpointName;
    private CanvasGroup screenFadeGroup;
    private bool mainMenuVisible;
    private bool startRunAfterBriefing;
    private ProceduralMazeController mazeController;
    private PlayerController playerController;
    private CameraController cameraController;
    private Camera retroDisplayCamera;
    private RawImage retroImage;
    private RenderTexture retroTexture;
    private VhsOverlayController vhsOverlay;
    private HandheldRadar handheldRadar;
    private EmergencyFlashDevice emergencyFlashDevice;
    private TMP_Text emergencyFlashChargesText;
    private Image emergencyFlashOverlay;
    private Coroutine emergencyFlashOverlayTransition;
    private float emergencyFlashDeniedUntil;
    private float emergencyFlashPulseUntil;
    private int lastDisplayedEmergencyFlashCharges = -1;
    private GameObject radarPanel;
    private CanvasGroup radarCanvasGroup;
    private CanvasGroup radarEffectGroup;
    private RectTransform radarDisplayRect;
    private RectTransform radarGridRect;
    private RectTransform radarPlayerMarker;
    private RectTransform radarFacingCone;
    private RectTransform radarContactRoot;
    private RectTransform radarSweep;
    private TMP_Text radarStatusText;
    private TMP_Text radarRangeText;
    private Image[] radarStaticBands;
    private Image[,] radarTiles;
    private Image[,,] radarWallEdges;
    private readonly System.Collections.Generic.List<Image> radarBlips =
        new System.Collections.Generic.List<Image>();
    private Texture2D radarDiskTexture;
    private Texture2D radarFadeTexture;
    private Texture2D radarFacingConeTexture;
    private bool overlayReturnsToPause;
    private bool radarInterfaceOpen;
    private bool radarClosing;
    private Coroutine radarTransition;
    private float nextRadarRefresh;
    private float nextRadarContactsRefresh;
    private float objectiveToastUntil;
    private float objectiveToastStartedAt;
    private int lastNotifiedOrbCount = -1;
    private int lastDisplayedRunSecond = -1;
    private bool inventoryVisible;
    private int lastDisplayedFlashlightBatteryPercent = -1;
    private int lastInventoryOrbCount = -1;
    private int lastInventoryOrbTotal = -1;
    private int lastInventoryBatteryPercent = -1;
    private bool lastInventoryFlashlightState;
    private bool lastDisplayedFlashlightLow;
    private Toggle scanlineToggle;
    private Toggle staticEnabledToggle;
    private Toggle cameraShakeToggle;
    private TMP_Dropdown displayModeDropdown;
    private Button nightVisionTintButton;
    private InputAction inventoryAction;
    private InputAction cancelAction;
    private InputAction submitAction;
    private InputAction newGameAction;
    private InputAction settingsAction;
    private InputAction restartAction;
    private const string FullscreenPreference = "DontStare.Fullscreen";
    private int RadarGridRadius => Mathf.Max(1, radarGridRadius);
    private int RadarGridSize => RadarGridRadius * 2 + 1;
    private float DefaultStaticIntensity => vhsOverlay != null
        ? vhsOverlay.DefaultStaticIntensity
        : vhsOverlaySettings != null ? vhsOverlaySettings.defaultStaticIntensity : 0f;
    private float MaximumStaticIntensity => vhsOverlay != null
        ? vhsOverlay.MaximumStaticIntensity
        : vhsOverlaySettings != null ? vhsOverlaySettings.maximumStaticIntensity : 0f;

    public bool IsFullscreenRadarOpen => radarInterfaceOpen;

    private bool FreePsxUiEnabled => useFreePsxUi && freePsxMainMenu != null;

    private TMP_FontAsset FreePsxFont
    {
        get
        {
            if (freePsxFont != null) return freePsxFont;
            if (psxUiTheme != null && psxUiTheme.Has("Hint"))
            {
                TMP_Text sample = psxUiTheme.Prefab("Hint").GetComponentInChildren<TMP_Text>(true);
                if (sample != null) freePsxFont = sample.font;
            }

            if (freePsxFont == null && TMP_Settings.defaultFontAsset != null)
                freePsxFont = TMP_Settings.defaultFontAsset;
            return freePsxFont;
        }
    }

    /// <summary>Builds the interface and connects the manager's state and checkpoint events.</summary>
    private void Awake()
    {
        gameManager = GameManager.Instance;
        SetFullscreenMode(PlayerPrefs.GetInt(FullscreenPreference, 1));
        BuildInterface();

        if (gameManager != null)
        {
            gameManager.StateChanged += HandleStateChanged;
            gameManager.CheckpointReached += HandleCheckpointReached;
        }
    }

    /// <summary>Finds gameplay components, configures device input, and chooses the startup screen.</summary>
    private void Start()
    {
        playerController = Object.FindFirstObjectByType<PlayerController>();
        if (AudioManager.Instance != null)
        {
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(AudioManager.Instance.EffectsVolume);
        }

        cameraController = Object.FindFirstObjectByType<CameraController>();
        if (cameraController != null)
        {
            mouseSensitivitySlider?.SetValueWithoutNotify(cameraController.MouseSensitivityNormalized);
            cameraShakeToggle?.SetIsOnWithoutNotify(cameraController.CameraShakeEnabled);
        }
        ConfigureInputActions();
        if (playerController != null)
        {
            handheldRadar = playerController.GetComponent<HandheldRadar>();
            if (handheldRadar == null) handheldRadar = playerController.gameObject.AddComponent<HandheldRadar>();
            handheldRadar.Configure(cameraController != null ? cameraController.InputActions : null);
            handheldRadar.ActiveChanged += HandleRadarActiveChanged;

            emergencyFlashDevice = playerController.GetComponent<EmergencyFlashDevice>();
            if (emergencyFlashDevice == null)
                emergencyFlashDevice = playerController.gameObject.AddComponent<EmergencyFlashDevice>();
            emergencyFlashDevice.Configure(cameraController != null ? cameraController.InputActions : null);
            emergencyFlashDevice.ChargesChanged += HandleEmergencyFlashChargesChanged;
            emergencyFlashDevice.Activated += HandleEmergencyFlashActivated;
            emergencyFlashDevice.ActivationDenied += HandleEmergencyFlashDenied;
            RefreshEmergencyFlashIndicator();
        }

        bool skipMenu = skipMainMenuOnNextStart;
        skipMainMenuOnNextStart = false;
        if (showMainMenuOnStart && !skipMenu)
        {
            BeginNewAttempt();
            gameManager?.SetPaused(true);
            ShowMainMenu();
        }
        else
        {
            mainMenuVisible = false;
            BeginNewAttempt();
            RefreshPanels();
        }

        RefreshRadar();
    }

    /// <summary>Processes UI input and updates the small number of displays that animate during play.</summary>
    private void Update()
    {
        RefreshFlashlightBattery();
        RefreshEmergencyFlashIndicator();
        if (mainMenuVisible && menuTitleText != null)
        {
            Color titleColor = menuTitleText.color;
            titleColor.a = Mathf.Clamp01(menuTitleBaseAlpha +
                Mathf.Sin(Time.unscaledTime * menuTitlePulseSpeed) * menuTitlePulseAmplitude);
            menuTitleText.color = titleColor;
        }
        HandleEscapeInput();
        HandleInventoryInput();
        HandleMenuKeyboardInput();
        if (inventoryVisible)
        {
            RefreshInventory();
        }

        RefreshRadar();
        RefreshObjectiveToast();
        RefreshRunTimer();
    }

    /// <summary>Unsubscribes events, stops UI transitions, and releases temporary rendering resources.</summary>
    private void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.StateChanged -= HandleStateChanged;
            gameManager.CheckpointReached -= HandleCheckpointReached;
        }

        if (mazeController != null)
        {
            mazeController.OrbCountChanged -= HandleOrbCountChanged;
            mazeController.MonsterIntroduced -= HandleMonsterIntroduced;
        }

        if (handheldRadar != null)
            handheldRadar.ActiveChanged -= HandleRadarActiveChanged;

        if (emergencyFlashDevice != null)
        {
            emergencyFlashDevice.ChargesChanged -= HandleEmergencyFlashChargesChanged;
            emergencyFlashDevice.Activated -= HandleEmergencyFlashActivated;
            emergencyFlashDevice.ActivationDenied -= HandleEmergencyFlashDenied;
        }

        inventoryAction?.Disable();
        cancelAction?.Disable();
        submitAction?.Disable();
        newGameAction?.Disable();
        settingsAction?.Disable();
        restartAction?.Disable();

        if (radarTransition != null)
            StopCoroutine(radarTransition);
        if (emergencyFlashOverlayTransition != null)
            StopCoroutine(emergencyFlashOverlayTransition);

        if (radarDiskTexture != null) Destroy(radarDiskTexture);
        if (radarFadeTexture != null) Destroy(radarFadeTexture);
        if (radarFacingConeTexture != null) Destroy(radarFacingConeTexture);

        if (cameraController != null && cameraController.GetComponent<Camera>() != null)
        {
            cameraController.GetComponent<Camera>().targetTexture = null;
        }

        if (retroTexture != null)
        {
            retroTexture.Release();
            Destroy(retroTexture);
        }

    }

}
