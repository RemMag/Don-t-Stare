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
public sealed class GameUIController : MonoBehaviour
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
    [SerializeField] private Texture2D freePsxPauseMenu;
    [SerializeField] private Texture2D freePsxInventory;
    [SerializeField] private Texture2D freePsxOptions;
    [SerializeField] private Texture2D freePsxQuestion;
    [SerializeField] private Texture2D freePsxTextBlock;

    [Header("VHS Found Footage Overlays")]
    [SerializeField] private Texture2D[] recordingHudFrames;
    [SerializeField, Range(1f, 30f)] private float recordingHudFramesPerSecond = 8f;
    [SerializeField] private Texture2D scanlinesOverlay;
    [SerializeField] private Texture2D staticNoiseOverlay;
    [SerializeField] private Texture2D vignetteOverlay;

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
    private Slider staticIntensitySlider;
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
    private RectTransform radarDisplayRect;
    private RectTransform radarGridRect;
    private RectTransform radarPlayerMarker;
    private RectTransform radarContactRoot;
    private RectTransform radarSweep;
    private TMP_Text radarStatusText;
    private TMP_Text radarRangeText;
    private Image[] radarStaticBands;
    private Image[,] radarTiles;
    private bool[,] radarTileKnown;
    private readonly System.Collections.Generic.List<Image> radarBlips =
        new System.Collections.Generic.List<Image>();
    private Texture2D radarDiskTexture;
    private Texture2D radarFadeTexture;
    private bool overlayReturnsToPause;
    private bool radarInterfaceOpen;
    private bool radarClosing;
    private Coroutine radarTransition;
    private float nextRadarRefresh;
    private float nextRadarContactsRefresh;
    private float objectiveToastUntil;
    private float objectiveToastStartedAt;
    private int lastNotifiedOrbCount = -1;
    private bool inventoryVisible;
    private Vector2Int radarGridCenter;
    private bool hasRadarGridCenter;
    private int lastDisplayedFlashlightBatteryPercent = -1;
    private int lastInventoryOrbCount = -1;
    private int lastInventoryOrbTotal = -1;
    private int lastInventoryBatteryPercent = -1;
    private bool lastInventoryFlashlightState;
    private bool lastDisplayedFlashlightLow;
    private Toggle scanlineToggle;
    private TMP_Dropdown displayModeDropdown;
    private const string FullscreenPreference = "DontStare.Fullscreen";
    private const int RadarGridRadius = 8;
    private const int RadarGridSize = RadarGridRadius * 2 + 1;
    private const float RadarSweepDegreesPerSecond = 145f;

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

    private void Start()
    {
        playerController = Object.FindFirstObjectByType<PlayerController>();
        if (AudioManager.Instance != null)
        {
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(AudioManager.Instance.EffectsVolume);
        }

        cameraController = Object.FindFirstObjectByType<CameraController>();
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

    private void Update()
    {
        RefreshFlashlightBattery();
        RefreshEmergencyFlashIndicator();
        if (mainMenuVisible && menuTitleText != null)
        {
            Color titleColor = menuTitleText.color;
            titleColor.a = 0.84f + Mathf.Sin(Time.unscaledTime * 1.35f) * 0.1f;
            menuTitleText.color = titleColor;
        }
        HandleInventoryInput();
        HandleMenuKeyboardInput();
        RefreshInventory();
        RefreshRadar();
        RefreshObjectiveToast();
        RefreshInteractionPromptVisibility();
    }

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
        }

        if (handheldRadar != null)
            handheldRadar.ActiveChanged -= HandleRadarActiveChanged;

        if (emergencyFlashDevice != null)
        {
            emergencyFlashDevice.ChargesChanged -= HandleEmergencyFlashChargesChanged;
            emergencyFlashDevice.Activated -= HandleEmergencyFlashActivated;
            emergencyFlashDevice.ActivationDenied -= HandleEmergencyFlashDenied;
        }

        if (radarTransition != null)
            StopCoroutine(radarTransition);
        if (emergencyFlashOverlayTransition != null)
            StopCoroutine(emergencyFlashOverlayTransition);

        if (radarDiskTexture != null) Destroy(radarDiskTexture);
        if (radarFadeTexture != null) Destroy(radarFadeTexture);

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

    private void BuildInterface()
    {
        CreateCanvas();
        EnsureEventSystem();
        BuildRetroPresentation();

        hudPanel = CreateRect("HUD", canvas.transform);
        StretchToParent(hudPanel.GetComponent<RectTransform>());
        BuildHud(hudPanel.transform);

        radarPanel = CreatePanel("Radar Terminal");
        Image radarBackdrop = radarPanel.GetComponent<Image>();
        if (radarBackdrop != null)
        {
            radarBackdrop.color = new Color(0.006f, 0.012f, 0.009f, 0.98f);
            radarBackdrop.raycastTarget = true;
        }
        radarCanvasGroup = radarPanel.GetComponent<CanvasGroup>();
        if (radarCanvasGroup == null) radarCanvasGroup = radarPanel.AddComponent<CanvasGroup>();
        BuildRadarHud(radarPanel.transform);
        radarCanvasGroup.alpha = 0f;
        radarDisplayRect.localScale = Vector3.one * 0.92f;
        radarPanel.SetActive(false);

        inventoryPanel = CreatePanel("Inventory");
        BuildInventory(inventoryPanel.transform);
        inventoryPanel.SetActive(false);

        mainMenuPanel = CreatePanel("Main Menu");
        BuildMainMenu(mainMenuPanel.transform);

        settingsPanel = CreatePanel("Settings");
        BuildSettings(settingsPanel.transform);

        pausePanel = CreatePanel("Pause Menu");
        BuildPauseMenu(pausePanel.transform);

        briefingPanel = CreatePanel("Survival Briefing");
        BuildBriefing(briefingPanel.transform);

        creditsPanel = CreatePanel("Credits");
        BuildCredits(creditsPanel.transform);

        resetPanel = CreatePanel("Reset Notice");
        BuildMessagePanel(resetPanel.transform, "YOU WERE SEEN", "Returning to your last checkpoint...");

        gameOverPanel = CreatePanel("Game Over");
        BuildGameOver(gameOverPanel.transform);

        levelCompletePanel = CreatePanel("Level Complete");
        BuildLevelComplete(levelCompletePanel.transform);

        quitConfirmPanel = CreatePanel("Quit Confirmation");
        BuildQuitConfirmation(quitConfirmPanel.transform);
        quitConfirmPanel.SetActive(false);

        GameObject fadeObject = CreateRect("Screen Fade", canvas.transform);
        StretchToParent(fadeObject.GetComponent<RectTransform>());
        Image fadeImage = fadeObject.AddComponent<Image>();
        fadeImage.color = Color.black;
        fadeImage.raycastTarget = false;
        screenFadeGroup = fadeObject.AddComponent<CanvasGroup>();
        screenFadeGroup.alpha = 0f;
        screenFadeGroup.interactable = false;
        screenFadeGroup.blocksRaycasts = false;

        RefreshPanels();
    }

    private void BuildRetroPresentation()
    {
        cameraController = Object.FindFirstObjectByType<CameraController>();
        Camera gameplayCamera = cameraController != null ? cameraController.GetComponent<Camera>() : null;
        if (gameplayCamera == null) return;

        if (gameplayCamera.GetComponent<PlayerInteraction>() == null)
        {
            gameplayCamera.gameObject.AddComponent<PlayerInteraction>();
        }

        int width = 480;
        int height = 270;
        retroTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "Retro First Person View",
            filterMode = FilterMode.Point,
            antiAliasing = 1
        };
        retroTexture.Create();
        gameplayCamera.targetTexture = retroTexture;

        // The scene camera now renders to the low-resolution texture. Keep a real
        // screen camera active underneath the overlay so Unity's Game view has a
        // normal display target while the RawImage presents the retro image.
        GameObject displayCameraObject = new GameObject("Retro Display Camera");
        displayCameraObject.transform.SetParent(transform, false);
        retroDisplayCamera = displayCameraObject.AddComponent<Camera>();
        retroDisplayCamera.clearFlags = CameraClearFlags.SolidColor;
        retroDisplayCamera.backgroundColor = Color.black;
        retroDisplayCamera.cullingMask = 0;
        retroDisplayCamera.depth = -100f;
        retroDisplayCamera.allowHDR = false;
        retroDisplayCamera.allowMSAA = false;

        GameObject view = CreateRect("Retro Camera Image", canvas.transform);
        RectTransform viewRect = view.GetComponent<RectTransform>();
        StretchToParent(viewRect);
        AspectRatioFitter aspectFitter = view.AddComponent<AspectRatioFitter>();
        aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectFitter.aspectRatio = 16f / 9f;
        retroImage = view.AddComponent<RawImage>();
        retroImage.texture = retroTexture;
        retroImage.raycastTarget = false;

        if (recordingHudFrames != null && recordingHudFrames.Length > 0 && scanlinesOverlay != null &&
            staticNoiseOverlay != null && vignetteOverlay != null)
        {
            vhsOverlay = GetComponent<VhsOverlayController>();
            if (vhsOverlay == null) vhsOverlay = gameObject.AddComponent<VhsOverlayController>();
            vhsOverlay.Build(canvas.transform, recordingHudFrames, recordingHudFramesPerSecond,
                scanlinesOverlay, staticNoiseOverlay, vignetteOverlay);
            vhsOverlay.SetScanlinesEnabled(PlayerPrefs.GetInt("DontStare.CRTScanlines", 1) == 1);
        }
        else
        {
            Debug.LogWarning("The VHS overlay textures are not assigned. Use Tools > Don't Stare! > Configure VHS Overlays and VNTG CRT.", this);
        }
    }

    private void BuildInventory(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            BuildFreePsxInventory(panel);
            return;
        }

        RectTransform card = CreateCard(panel, 820f, 760f, true);
        CreateLabel(card, "FIELD INVENTORY", 36f, 62f);
        CreateLabel(card, "EQUIPMENT  /  MISSION ITEMS", 16f, 34f,
            color: new Color(0.59f, 0.66f, 0.63f));
        CreateThemeDivider(card);

        RectTransform[] pages = CreateThemeTabs(card, "EQUIPMENT", "OBJECTIVES");
        RectTransform objectiveDetail = MakeThemeRect("ExaminePanel", pages[1]);
        RectTransform equipmentDetail = MakeThemeRect("ExaminePanel", pages[0]);
        LayoutElement objectiveLayout = objectiveDetail.GetComponent<LayoutElement>();
        if (objectiveLayout != null) objectiveLayout.preferredHeight = ScaleUi(160f);
        LayoutElement equipmentLayout = equipmentDetail.GetComponent<LayoutElement>();
        if (equipmentLayout != null) equipmentLayout.preferredHeight = ScaleUi(160f);
        inventoryOrbValue = CreateInventoryRow(objectiveDetail, "SIGNAL ORB", GetThemeSprite("Marks/item"),
            "Progress toward unlocking the exit", "0 / 0");
        inventoryFlashlightValue = CreateInventoryRow(equipmentDetail, "FLASHLIGHT", FindUiSprite("flashlight", true),
            "Illuminates dark areas; battery-powered", "100%");
        CreateButton(card, "CLOSE  [ I ]", CloseInventory);
    }

    private void BuildFreePsxInventory(Transform panel)
    {
        RectTransform art = CreateFreePsxBackdrop(panel, freePsxInventory);

        RectTransform commandSurface = CreateFreePsxRect("Window", art);
        commandSurface.name = "Inventory Commands";
        commandSurface.anchorMin = new Vector2(0.06f, 0.04f);
        commandSurface.anchorMax = new Vector2(0.46f, 0.55f);
        commandSurface.offsetMin = Vector2.zero;
        commandSurface.offsetMax = Vector2.zero;
        CreateFreePsxAnchoredLabel(art, "Inventory Command Title", "FACILITY COMMANDS",
            new Vector2(0.255f, 0.455f), new Vector2(340f, 40f), 22f,
            TextAlignmentOptions.Center);
        CreateFreePsxActionButton(art, "SETTINGS", new Vector2(0.255f, 0.385f),
            new Vector2(320f, 48f), () => OpenSettings(inventoryPanel));
        CreateFreePsxActionButton(art, "RESTART LEVEL", new Vector2(0.255f, 0.285f),
            new Vector2(320f, 48f), RestartLevel);
        CreateFreePsxActionButton(art, "RETURN TO GAME", new Vector2(0.255f, 0.185f),
            new Vector2(320f, 48f), CloseInventory);

        CreateFreePsxAnchoredLabel(art, "Inventory Title", "FIELD INVENTORY",
            new Vector2(0.715f, 0.82f), new Vector2(760f, 58f), 34f,
            TextAlignmentOptions.Center);
        CreateFreePsxAnchoredLabel(art, "Orb Inventory Label", "SIGNAL ORBS RECOVERED",
            new Vector2(0.56f, 0.695f), new Vector2(510f, 44f), 22f);
        inventoryOrbValue = CreateFreePsxAnchoredLabel(art, "Orb Inventory Value", "0 / 0",
            new Vector2(0.865f, 0.695f), new Vector2(210f, 44f), 24f,
            TextAlignmentOptions.Right, new Color(0.9f, 0.28f, 0.18f, 1f));
        CreateFreePsxAnchoredLabel(art, "Flashlight Inventory Label", "FLASHLIGHT BATTERY",
            new Vector2(0.56f, 0.595f), new Vector2(510f, 44f), 22f);
        inventoryFlashlightValue = CreateFreePsxAnchoredLabel(art, "Flashlight Inventory Value", "100%  OFF",
            new Vector2(0.865f, 0.595f), new Vector2(210f, 44f), 24f,
            TextAlignmentOptions.Right, new Color(0.87f, 0.77f, 0.48f, 1f));
        CreateFreePsxAnchoredLabel(art, "Checkpoint Inventory Label", "LAST CHECKPOINT",
            new Vector2(0.56f, 0.495f), new Vector2(510f, 44f), 22f);
        inventoryCheckpointValue = CreateFreePsxAnchoredLabel(art, "Checkpoint Inventory Value",
            gameManager != null ? gameManager.CurrentCheckpointName : "STARTING AREA",
            new Vector2(0.865f, 0.495f), new Vector2(230f, 44f), 18f,
            TextAlignmentOptions.Right, new Color(0.78f, 0.77f, 0.7f, 1f));
        lastInventoryCheckpointName = null;
    }

    private RectTransform[] CreateThemeTabs(Transform parent, params string[] labels)
    {
        if (FreePsxUiEnabled)
        {
            RectTransform[] freePages = new RectTransform[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                freePages[i] = CreateRect(labels[i] + " Page", parent).GetComponent<RectTransform>();
                StretchToParent(freePages[i]);
                freePages[i].gameObject.SetActive(i == 0);
            }

            return freePages;
        }

        RectTransform tabsRect = MakeThemeRect("Tabs", parent);
        tabsRect.name = "PSX Tabs";
        LayoutElement tabsLayout = tabsRect.GetComponent<LayoutElement>();
        if (tabsLayout == null) tabsLayout = tabsRect.gameObject.AddComponent<LayoutElement>();
        tabsLayout.preferredHeight = ScaleUi(320f);
        tabsLayout.flexibleHeight = 1f;

        VerticalLayoutGroup tabsGroup = tabsRect.GetComponent<VerticalLayoutGroup>();
        if (tabsGroup != null)
        {
            tabsGroup.spacing = ScaleUi(6f);
            tabsGroup.childControlHeight = true;
            tabsGroup.childForceExpandHeight = false;
        }

        Transform bar = tabsRect.Find("Bar");
        Transform pages = tabsRect.Find("Pages");
        if (bar == null || pages == null)
            return new[] { tabsRect, tabsRect };

        LayoutElement barLayout = bar.GetComponent<LayoutElement>();
        if (barLayout == null) barLayout = bar.gameObject.AddComponent<LayoutElement>();
        barLayout.preferredHeight = ScaleUi(44f);
        barLayout.flexibleHeight = 0f;
        LayoutElement pagesLayout = pages.GetComponent<LayoutElement>();
        if (pagesLayout == null) pagesLayout = pages.gameObject.AddComponent<LayoutElement>();
        pagesLayout.minHeight = 0f;
        pagesLayout.flexibleHeight = 1f;

        while (bar.childCount < labels.Length)
            Instantiate(bar.GetChild(0).gameObject, bar, false);
        while (pages.childCount < labels.Length)
            Instantiate(pages.GetChild(0).gameObject, pages, false);

        RectTransform[] result = new RectTransform[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            PixelButton tab = bar.GetChild(i).GetComponent<PixelButton>();
            if (tab != null)
            {
                tab.name = labels[i];
                tab.text = labels[i];
                if (tab.label != null)
                {
                    tab.label.fontSize = 18f;
                    tab.label.alignment = TextAlignmentOptions.Center;
                }
            }

            result[i] = pages.GetChild(i).GetComponent<RectTransform>();
            result[i].name = labels[i] + " Page";
            foreach (Transform oldChild in result[i]) Destroy(oldChild.gameObject);
            VerticalLayoutGroup pageLayout = result[i].GetComponent<VerticalLayoutGroup>();
            if (pageLayout == null) pageLayout = result[i].gameObject.AddComponent<VerticalLayoutGroup>();
            pageLayout.padding = new RectOffset(Mathf.RoundToInt(ScaleUi(8f)), Mathf.RoundToInt(ScaleUi(8f)),
                Mathf.RoundToInt(ScaleUi(8f)), Mathf.RoundToInt(ScaleUi(8f)));
            pageLayout.spacing = ScaleUi(8f);
            pageLayout.childAlignment = TextAnchor.MiddleCenter;
            pageLayout.childControlWidth = true;
            pageLayout.childControlHeight = true;
            pageLayout.childForceExpandWidth = true;
            pageLayout.childForceExpandHeight = false;
        }

        PixelTabs tabsController = tabsRect.GetComponent<PixelTabs>();
        if (tabsController != null) tabsController.current = 0;
        return result;
    }

    private TMP_Text CreateInventoryRow(Transform parent, string itemName, Sprite icon,
        string detail, string value)
    {
        GameObject row = CreateRect(itemName + " Inventory Row", parent);
        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.preferredHeight = ScaleUi(100f);
        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
        rowGroup.spacing = ScaleUi(14f);
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        RectTransform slot = MakeThemeRect(itemName == "FLASHLIGHT" ? "ItemSlotEquipped" : "ItemSlotSelected", row.transform);
        slot.name = itemName + " Item Slot";
        LayoutElement slotLayout = slot.GetComponent<LayoutElement>();
        if (slotLayout == null) slotLayout = slot.gameObject.AddComponent<LayoutElement>();
        slotLayout.ignoreLayout = false;
        slotLayout.preferredWidth = ScaleUi(90f);
        slotLayout.preferredHeight = ScaleUi(90f);
        slot.sizeDelta = new Vector2(ScaleUi(90f), ScaleUi(90f));

        GameObject iconObject = CreateRect("Item Icon", slot);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(ScaleUi(12f), ScaleUi(12f));
        iconRect.offsetMax = new Vector2(-ScaleUi(12f), -ScaleUi(12f));
        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        LayoutElement iconLayout = iconObject.AddComponent<LayoutElement>();
        iconLayout.ignoreLayout = true;

        GameObject textColumn = CreateRect("Item Details", row.transform);
        LayoutElement textColumnLayout = textColumn.AddComponent<LayoutElement>();
        textColumnLayout.flexibleWidth = 1f;
        textColumnLayout.preferredWidth = ScaleUi(330f);
        textColumnLayout.preferredHeight = ScaleUi(86f);
        VerticalLayoutGroup textLayout = textColumn.AddComponent<VerticalLayoutGroup>();
        textLayout.childAlignment = TextAnchor.MiddleLeft;
        textLayout.spacing = ScaleUi(3f);
        textLayout.childControlWidth = true;
        textLayout.childControlHeight = true;
        textLayout.childForceExpandWidth = true;
        textLayout.childForceExpandHeight = false;
        CreateLabel(textColumn.transform, itemName, 22f, 32f, TextAlignmentOptions.Left);
        CreateLabel(textColumn.transform, detail, 15f, 28f, TextAlignmentOptions.Left,
            new Color(0.62f, 0.67f, 0.64f, 1f));
        TMP_Text count = CreateLabel(row.transform, value, 18f, 38f,
            TextAlignmentOptions.Right, new Color(0.86f, 0.76f, 0.5f, 1f), "Count");
        LayoutElement countLayout = count.transform.parent.GetComponent<LayoutElement>();
        if (countLayout != null)
        {
            countLayout.preferredWidth = ScaleUi(185f);
            countLayout.flexibleWidth = 0f;
        }
        return count;
    }

    private void CreateThemeDivider(Transform parent)
    {
        RectTransform divider = MakeThemeRect("Separator", parent);
        divider.name = "PSX UI Divider";
        LayoutElement layout = divider.GetComponent<LayoutElement>();
        if (layout == null) layout = divider.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = ScaleUi(8f);
    }

    private void HandleInventoryInput()
    {
        if (radarInterfaceOpen) return;
        if (Keyboard.current == null || !Keyboard.current.iKey.wasPressedThisFrame || gameManager == null) return;
        if (inventoryVisible) { CloseInventory(); return; }
        bool fromPause = gameManager.CurrentState == GameManager.GameState.Paused && pausePanel.activeSelf;
        if (gameManager.CurrentState == GameManager.GameState.Playing || fromPause) OpenInventory(fromPause);
    }

    /// <summary>Offers direct keyboard actions for menu navigation if mouse UI input is unavailable.</summary>
    private void HandleMenuKeyboardInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || (screenFadeGroup != null && screenFadeGroup.blocksRaycasts)) return;

        bool confirmPressed = keyboard.enterKey.wasPressedThisFrame ||
                              keyboard.numpadEnterKey.wasPressedThisFrame;
        if (mainMenuVisible && mainMenuPanel != null && mainMenuPanel.activeSelf)
        {
            if (confirmPressed || keyboard.nKey.wasPressedThisFrame)
                ShowNewGameBriefing();
            else if (keyboard.lKey.wasPressedThisFrame)
                ContinueFromMainMenu();
            else if (keyboard.oKey.wasPressedThisFrame)
                OpenSettings(mainMenuPanel);
            return;
        }

        if (pausePanel != null && pausePanel.activeSelf && gameManager != null &&
            gameManager.CurrentState == GameManager.GameState.Paused)
        {
            if (confirmPressed) ResumeGame();
            else if (keyboard.rKey.wasPressedThisFrame) RestartLevel();
            else if (keyboard.oKey.wasPressedThisFrame) OpenSettings(pausePanel);
        }
    }

    private void OpenInventory(bool fromPause)
    {
        if (radarInterfaceOpen) return;
        overlayReturnsToPause = fromPause;
        inventoryVisible = true;
        if (hudPanel != null) hudPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        vhsOverlay?.SetGameplayVisible(false);
        SetUiPointerMode(true);
        RefreshInventory();
        inventoryPanel.SetActive(true);
    }

    private void CloseInventory()
    {
        inventoryVisible = false;
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
        GameObject returnPanel = overlayReturnsToPause ? pausePanel : hudPanel;
        overlayReturnsToPause = false;
        if (gameManager != null && gameManager.CurrentState == GameManager.GameState.Paused)
            returnPanel = pausePanel;
        if (returnPanel != null) returnPanel.SetActive(true);
        vhsOverlay?.SetGameplayVisible(returnPanel == hudPanel || returnPanel == resetPanel);
        SetUiPointerMode(returnPanel != hudPanel && returnPanel != resetPanel);
    }

    private void SetUiPointerMode(bool enabled)
    {
        if (cameraController == null)
            cameraController = Object.FindFirstObjectByType<CameraController>();
        cameraController?.SetUiPointerMode(enabled);

        if (playerController == null)
            playerController = Object.FindFirstObjectByType<PlayerController>();
        playerController?.SetUiInputSuppressed(enabled);
        handheldRadar?.SetInputSuppressed(enabled);
    }

    /// <summary>Consumes Escape while the fullscreen scanner is open so it does not pause the game.</summary>
    public bool TryHandleEscapeInput()
    {
        if (!radarInterfaceOpen) return false;
        if (handheldRadar != null && handheldRadar.IsActive)
            handheldRadar.Close();
        else
            BeginRadarClose();
        return true;
    }

    private void HandleRadarActiveChanged(bool active)
    {
        if (active)
        {
            if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Playing)
            {
                handheldRadar?.Close();
                return;
            }

            OpenRadarInterface();
            return;
        }

        if (!radarInterfaceOpen) return;
        if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Playing)
            CloseRadarImmediately();
        else
            BeginRadarClose();
    }

    private void OpenRadarInterface()
    {
        if (radarPanel == null || inventoryVisible || mainMenuVisible)
        {
            handheldRadar?.Close();
            return;
        }
        if (radarTransition != null) StopCoroutine(radarTransition);
        radarTransition = null;
        radarInterfaceOpen = true;
        radarClosing = false;
        radarPanel.SetActive(true);
        if (hudPanel != null) hudPanel.SetActive(false);
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (cameraController == null) cameraController = Object.FindFirstObjectByType<CameraController>();
        if (playerController == null) playerController = Object.FindFirstObjectByType<PlayerController>();
        cameraController?.SetUiPointerMode(true);
        playerController?.SetUiInputSuppressed(true);
        vhsOverlay?.SetRadarVisible(true);
        hasRadarGridCenter = false;
        nextRadarRefresh = 0f;
        nextRadarContactsRefresh = 0f;
        RefreshInteractionPromptVisibility();
        radarTransition = StartCoroutine(AnimateRadarInterface(true));
    }

    private void BeginRadarClose()
    {
        if (!radarInterfaceOpen || radarClosing) return;
        if (radarTransition != null) StopCoroutine(radarTransition);
        radarClosing = true;
        radarTransition = StartCoroutine(AnimateRadarInterface(false));
    }

    private IEnumerator AnimateRadarInterface(bool opening)
    {
        const float transitionDuration = 0.2f;
        float startAlpha = radarCanvasGroup != null ? radarCanvasGroup.alpha : 1f;
        Vector3 startScale = radarDisplayRect != null ? radarDisplayRect.localScale : Vector3.one;
        float targetAlpha = opening ? 1f : 0f;
        Vector3 targetScale = opening ? Vector3.one : Vector3.one * 0.92f;
        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            if (radarCanvasGroup != null)
                radarCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, amount);
            if (radarDisplayRect != null)
                radarDisplayRect.localScale = Vector3.Lerp(startScale, targetScale, amount);
            yield return null;
        }

        if (radarCanvasGroup != null) radarCanvasGroup.alpha = targetAlpha;
        if (radarDisplayRect != null) radarDisplayRect.localScale = targetScale;
        radarTransition = null;
        if (!opening) FinishRadarClose();
    }

    private void FinishRadarClose()
    {
        radarInterfaceOpen = false;
        radarClosing = false;
        if (radarPanel != null) radarPanel.SetActive(false);
        vhsOverlay?.SetRadarVisible(false);
        bool gameplayActive = gameManager == null || gameManager.CurrentState == GameManager.GameState.Playing;
        if (gameplayActive)
        {
            if (hudPanel != null) hudPanel.SetActive(true);
            cameraController?.SetUiPointerMode(false);
            playerController?.SetUiInputSuppressed(false);
            handheldRadar?.SetInputSuppressed(false);
        }
        RefreshInteractionPromptVisibility();
    }

    private void CloseRadarImmediately()
    {
        if (radarTransition != null) StopCoroutine(radarTransition);
        radarTransition = null;
        radarInterfaceOpen = false;
        radarClosing = false;
        if (radarCanvasGroup != null) radarCanvasGroup.alpha = 0f;
        if (radarDisplayRect != null) radarDisplayRect.localScale = Vector3.one * 0.92f;
        if (radarPanel != null) radarPanel.SetActive(false);
        vhsOverlay?.SetRadarVisible(false);
        if (handheldRadar != null && handheldRadar.IsActive) handheldRadar.Close();
    }

    private void RefreshInventory()
    {
        if (inventoryOrbValue != null && mazeController != null &&
            (lastInventoryOrbCount != mazeController.CollectedOrbCount ||
             lastInventoryOrbTotal != mazeController.TotalOrbCount))
        {
            lastInventoryOrbCount = mazeController.CollectedOrbCount;
            lastInventoryOrbTotal = mazeController.TotalOrbCount;
            inventoryOrbValue.text = lastInventoryOrbCount + " / " + lastInventoryOrbTotal;
        }

        if (inventoryFlashlightValue != null)
        {
            if (cameraController == null) cameraController = Object.FindFirstObjectByType<CameraController>();
            if (cameraController != null)
            {
                int battery = Mathf.RoundToInt(cameraController.FlashlightBatteryNormalized * 100f);
                bool flashlightIsOn = cameraController.FlashlightIsOn;
                if (battery != lastInventoryBatteryPercent || flashlightIsOn != lastInventoryFlashlightState)
                {
                    lastInventoryBatteryPercent = battery;
                    lastInventoryFlashlightState = flashlightIsOn;
                    inventoryFlashlightValue.text = battery + "%  " + (flashlightIsOn ? "ON" : "OFF");
                }
            }
        }

        if (inventoryCheckpointValue != null)
        {
            string checkpoint = gameManager != null ? gameManager.CurrentCheckpointName : "STARTING AREA";
            if (!string.Equals(lastInventoryCheckpointName, checkpoint, System.StringComparison.Ordinal))
            {
                lastInventoryCheckpointName = checkpoint;
                inventoryCheckpointValue.text = checkpoint.ToUpperInvariant();
            }
        }
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject(
            "Game UI Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        if (psxUiTheme != null && !FreePsxUiEnabled)
        {
            PixelTooltip tooltip = psxUiTheme.Make<PixelTooltip>("Tooltip", canvas.transform);
            if (tooltip != null && tooltip.label != null && tooltip.label.Text != null)
                tooltip.label.Text.fontSize = 16f;
        }
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                legacyModule.enabled = false;
            }

            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        // Imported EventSystems can carry an incomplete UI action asset. Reapply Unity's
        // complete pointer, click, navigation, submit, and cancel bindings for this canvas.
        inputModule.AssignDefaultActions();
    }

    private GameObject CreatePanel(string panelName)
    {
        RectTransform panelRect = MakeThemeRect("Panel", canvas.transform);
        GameObject panel = panelRect.gameObject;
        panel.name = panelName;
        StretchToParent(panelRect);

        Image background = panel.GetComponent<Image>();
        if (background != null)
        {
            background.color = new Color(0.012f, 0.016f, 0.014f, 0.88f);
            background.raycastTarget = !FreePsxUiEnabled;
        }
        return panel;
    }

    private RectTransform MakeThemeRect(string prefabName, Transform parent)
    {
        if (FreePsxUiEnabled)
        {
            return CreateFreePsxRect(prefabName, parent);
        }

        if (psxUiTheme != null && psxUiTheme.Has(prefabName))
            return (RectTransform)psxUiTheme.Make(prefabName, parent).transform;
        return CreateRect(prefabName, parent).GetComponent<RectTransform>();
    }

    private RectTransform CreateFreePsxBackdrop(Transform panel, Texture2D texture)
    {
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.sprite = null;
            panelImage.color = Color.black;
            panelImage.raycastTarget = false;
        }

        RectTransform frame = CreateRect("FREEPSXUI Screen Art", panel).GetComponent<RectTransform>();
        StretchToParent(frame);
        RawImage art = frame.gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.color = Color.white;
        art.raycastTarget = false;
        AspectRatioFitter aspect = frame.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = texture != null && texture.height > 0
            ? (float)texture.width / texture.height
            : 4f / 3f;
        frame.SetAsFirstSibling();
        return frame;
    }

    private Button CreateFreePsxHotspot(Transform parent, string label, Vector2 centerFromTop,
        Vector2 sizeNormalized, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateRect(label + " Hotspot", parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        Vector2 anchor = new Vector2(centerFromTop.x, 1f - centerFromTop.y);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        RectTransform parentRect = parent as RectTransform;
        RawImage artImage = parentRect != null ? parentRect.GetComponent<RawImage>() : null;
        float aspect = artImage != null && artImage.texture != null && artImage.texture.height > 0
            ? (float)artImage.texture.width / artImage.texture.height : 4f / 3f;
        float artWidth = Mathf.Min(1920f, 1080f * aspect);
        float artHeight = Mathf.Min(1080f, 1920f / aspect);
        rect.sizeDelta = new Vector2(artWidth * sizeNormalized.x, artHeight * sizeNormalized.y);

        Image hitTarget = buttonObject.AddComponent<Image>();
        hitTarget.color = Color.clear;
        hitTarget.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = hitTarget;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.clear;
        colors.highlightedColor = new Color(0.8f, 0.12f, 0.07f, 0.28f);
        colors.pressedColor = new Color(0.92f, 0.18f, 0.08f, 0.48f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(action);
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        return button;
    }

    private Button CreateFreePsxActionButton(Transform parent, string label, Vector2 anchor,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        Button button = CreateFreePsxButton(parent, label, action);
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        LayoutElement layout = button.GetComponent<LayoutElement>();
        if (layout != null) layout.ignoreLayout = true;
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 20f;
            text.margin = new Vector4(6f, 2f, 6f, 2f);
        }
        return button;
    }

    private TMP_Text CreateFreePsxAnchoredLabel(Transform parent, string objectName, string value,
        Vector2 anchor, Vector2 size, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Left,
        Color? color = null)
    {
        TMP_Text text = CreateHudText(objectName, parent, value, fontSize);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        text.alignment = alignment;
        return text;
    }

    private RectTransform CreateFreePsxPanelArt(Transform parent, string objectName, Texture2D texture,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject imageObject = CreateRect(objectName, parent);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsFirstSibling();
        RawImage image = imageObject.AddComponent<RawImage>();
        image.texture = texture;
        image.color = Color.white;
        image.raycastTarget = false;
        AspectRatioFitter aspect = imageObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        aspect.aspectRatio = texture != null && texture.height > 0 ? (float)texture.width / texture.height : 4f / 3f;
        return rect;
    }

    private RectTransform CreateFreePsxRect(string objectName, Transform parent)
    {
        RectTransform rect = CreateRect(objectName, parent).GetComponent<RectTransform>();
        Color color;
        bool needsImage = true;
        switch (objectName)
        {
            case "Panel":
            case "Window":
                color = new Color(0.025f, 0.018f, 0.016f, 1f);
                break;
            case "Marks/you":
                color = new Color(0.9f, 0.82f, 0.62f, 1f);
                break;
            case "Marks/item":
            case "Marks/door_locked":
                color = new Color(0.85f, 0.18f, 0.12f, 1f);
                break;
            case "Marks/save":
                color = new Color(0.8f, 0.65f, 0.24f, 1f);
                break;
            case "Marks/door":
                color = new Color(0.65f, 0.78f, 0.58f, 1f);
                break;
            case "MonitorPanel":
            case "ExaminePanel":
            case "DocumentPanel":
            case "DialoguePanel":
                color = new Color(0.045f, 0.035f, 0.03f, 0.94f);
                break;
            case "Separator":
                color = new Color(0.65f, 0.12f, 0.08f, 0.95f);
                break;
            case "ItemSlotEquipped":
                color = new Color(0.3f, 0.22f, 0.11f, 0.95f);
                break;
            case "ItemSlotSelected":
                color = new Color(0.2f, 0.16f, 0.13f, 0.95f);
                break;
            default:
                color = Color.clear;
                needsImage = objectName == "Button" || objectName == "MenuItem" ||
                             objectName == "SaveSlot" || objectName == "FineBar" || objectName == "DangerBar";
                break;
        }

        if (needsImage)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
        }

        return rect;
    }

    private Sprite GetThemeSprite(string prefabName)
    {
        if (FreePsxUiEnabled) return null;
        if (psxUiTheme == null || !psxUiTheme.Has(prefabName)) return null;
        Image image = psxUiTheme.Prefab(prefabName).GetComponent<Image>();
        return image != null ? image.sprite : null;
    }

    private Sprite FindUiSprite(string spriteName, bool preferLarge = false)
    {
        if (FreePsxUiEnabled) return null;
        if (psxUiSprites == null) return null;
        Sprite fallback = null;
        foreach (Sprite sprite in psxUiSprites)
        {
            if (sprite == null || sprite.name != spriteName) continue;
            if ((sprite.rect.width > 32f) == preferLarge) return sprite;
            fallback = sprite;
        }
        return fallback;
    }

    private float UiCoordinateScale => 1f;

    private float ScaleUi(float value) => value;

    private static GameObject CreateRect(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private RectTransform CreateCard(Transform parent, float width, float height, bool fullScreen = false)
    {
        RectTransform rect = MakeThemeRect("Window", parent);
        rect.name = "Window Card";
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (fullScreen)
        {
            rect.anchorMin = new Vector2(0.035f, 0.045f);
            rect.anchorMax = new Vector2(0.965f, 0.955f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            Image cardImage = rect.GetComponent<Image>();
            if (FreePsxUiEnabled && cardImage != null)
            {
                cardImage.color = new Color(0.02f, 0.015f, 0.012f, 0.18f);
                cardImage.raycastTarget = false;
            }
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(ScaleUi(width), ScaleUi(height));
        }

        LayoutElement cardLayout = rect.GetComponent<LayoutElement>();
        if (cardLayout == null) cardLayout = rect.gameObject.AddComponent<LayoutElement>();
        cardLayout.ignoreLayout = true;
        cardLayout.preferredWidth = fullScreen ? 0f : rect.sizeDelta.x;
        cardLayout.preferredHeight = fullScreen ? 0f : rect.sizeDelta.y;

        VerticalLayoutGroup layout = rect.GetComponent<VerticalLayoutGroup>();
        if (FreePsxUiEnabled && layout == null)
        {
            layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        }
        if (layout != null)
        {
            layout.padding = new RectOffset(Mathf.RoundToInt(ScaleUi(34f)), Mathf.RoundToInt(ScaleUi(34f)),
                Mathf.RoundToInt(ScaleUi(30f)), Mathf.RoundToInt(ScaleUi(30f)));
            layout.spacing = ScaleUi(10f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        Transform titleTransform = rect.Find("Title");
        if (titleTransform != null)
        {
            RectTransform titleRect = titleTransform.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -ScaleUi(4f));
            titleRect.sizeDelta = new Vector2(-ScaleUi(18f), ScaleUi(28f));

            LayoutElement titleLayout = titleRect.GetComponent<LayoutElement>();
            if (titleLayout == null) titleLayout = titleRect.gameObject.AddComponent<LayoutElement>();
            titleLayout.ignoreLayout = true;

            RectTransform titleLine = titleRect.Find("Line") as RectTransform;
            if (titleLine != null)
            {
                StretchToParent(titleLine);
                LayoutElement lineLayout = titleLine.GetComponent<LayoutElement>();
                if (lineLayout == null) lineLayout = titleLine.gameObject.AddComponent<LayoutElement>();
                lineLayout.ignoreLayout = true;
            }

            PixelLabel windowTitle = titleTransform.GetComponent<PixelLabel>();
            if (windowTitle != null)
            {
                windowTitle.text = "FACILITY 07";
                TMP_Text titleText = windowTitle.Text;
                RectTransform textRect = titleText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.fontSize = Mathf.Max(14f, 16f * UiCoordinateScale);
            }
        }
        return rect;
    }

    private TMP_Text CreateLabel(
        Transform parent,
        string label,
        float fontSize,
        float preferredHeight,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        Color? color = null,
        string prefabOverride = null)
    {
        string prefabName = prefabOverride ?? (fontSize >= 48f ? "Headline" : fontSize >= 30f ? "Heading" :
            fontSize <= 16f ? "Hint" : "Label");
        RectTransform labelRect = MakeThemeRect(prefabName, parent);
        labelRect.name = label;
        PixelLabel pixelLabel = labelRect.GetComponent<PixelLabel>();
        TMP_Text text;
        if (pixelLabel != null)
        {
            pixelLabel.text = label;
            text = pixelLabel.Text;
        }
        else
        {
            text = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
        }
        text.text = label;
        text.fontSize = Mathf.Max(12f, fontSize * UiCoordinateScale);
        Color labelColor = color ?? new Color(0.9f, 0.94f, 0.92f, 1f);
        if (pixelLabel != null) pixelLabel.color = labelColor;
        else text.color = labelColor;
        if (FreePsxUiEnabled && pixelLabel == null && FreePsxFont != null)
            text.font = FreePsxFont;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;

        LayoutElement layout = labelRect.GetComponent<LayoutElement>();
        if (layout == null) layout = labelRect.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = false;
        layout.preferredHeight = ScaleUi(preferredHeight);
        layout.flexibleWidth = 1f;
        return text;
    }

    private Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        if (FreePsxUiEnabled)
        {
            return CreateFreePsxButton(parent, label, action);
        }

        string buttonPrefab = label.StartsWith("BACK") || label.StartsWith("CLOSE") ? "Button" : "MenuItem";
        RectTransform buttonRect = MakeThemeRect(buttonPrefab, parent);
        buttonRect.name = label + " Menu Item";
        PixelButton pixelButton = buttonRect.GetComponent<PixelButton>();
        if (pixelButton == null) pixelButton = buttonRect.gameObject.AddComponent<PixelButton>();
        pixelButton.text = label;
        if (pixelButton.label != null)
        {
            pixelButton.label.fontSize = 24f;
            pixelButton.label.alignment = TextAlignmentOptions.MidlineLeft;
        }
        if (label.StartsWith("NEXT")) pixelButton.SetIcon(GetThemeSprite("Marks/next"));
        else if (label.StartsWith("REVIEW")) pixelButton.SetIcon(FindUiSprite("note", true));
        Button button = pixelButton;
        button.onClick.AddListener(action);

        LayoutElement layout = buttonRect.GetComponent<LayoutElement>();
        if (layout == null) layout = buttonRect.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = false;
        layout.preferredHeight = ScaleUi(58f);
        buttonRect.gameObject.AddComponent<TooltipArea>().text = "Select: " + label;

        return button;
    }

    private Button CreateFreePsxButton(Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateRect(label + " Button", parent);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        Image face = buttonObject.AddComponent<Image>();
        face.color = new Color(0.12f, 0.055f, 0.04f, 1f);
        face.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = face;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.34f, 0.1f, 0.07f, 1f);
        colors.pressedColor = new Color(0.53f, 0.14f, 0.08f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(action);

        GameObject labelObject = CreateRect("Button Label", buttonObject.transform);
        StretchToParent(labelObject.GetComponent<RectTransform>());
        TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        if (FreePsxFont != null) text.font = FreePsxFont;
        text.fontSize = 24f;
        text.color = new Color(0.92f, 0.87f, 0.76f, 1f);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.margin = new Vector4(20f, 2f, 12f, 2f);
        text.raycastTarget = false;

        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = false;
        layout.preferredHeight = 58f;
        layout.preferredWidth = 520f;
        layout.flexibleWidth = 0f;
        return button;
    }

    private void BuildMainMenu(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            RectTransform art = CreateFreePsxBackdrop(panel, freePsxMainMenu);
            CreateFreePsxAnchoredLabel(art, "Main Menu Game Title", "DON'T STARE!",
                new Vector2(0.5f, 0.88f), new Vector2(680f, 80f), 54f,
                TextAlignmentOptions.Center, new Color(0.15f, 0.055f, 0.045f, 1f));
            CreateFreePsxAnchoredLabel(art, "Main Menu Facility Label", "FACILITY 07  /  SIGNAL LOST",
                new Vector2(0.5f, 0.82f), new Vector2(520f, 34f), 18f,
                TextAlignmentOptions.Center, new Color(0.28f, 0.12f, 0.09f, 1f));
            CreateFreePsxHotspot(art, "NEW GAME", new Vector2(0.31f, 0.335f),
                new Vector2(0.44f, 0.075f), ShowNewGameBriefing);
            CreateFreePsxHotspot(art, "LOAD GAME", new Vector2(0.31f, 0.445f),
                new Vector2(0.44f, 0.075f), ContinueFromMainMenu);
            CreateFreePsxHotspot(art, "OPTIONS", new Vector2(0.31f, 0.56f),
                new Vector2(0.44f, 0.075f), () => OpenSettings(mainMenuPanel));
            CreateFreePsxHotspot(art, "CREDITS", new Vector2(0.31f, 0.68f),
                new Vector2(0.44f, 0.075f), () => FadeToPanel(creditsPanel, true));
            CreateFreePsxHotspot(art, "EXIT GAME", new Vector2(0.31f, 0.81f),
                new Vector2(0.44f, 0.075f), QuitGame);
            return;
        }

        RectTransform card = CreateCard(panel, 620f, 650f, true);
        menuTitleText = CreateLabel(card, "DON'T STARE!", 54f, 88f, color: new Color(0.78f, 0.82f, 0.79f));
        CreateLabel(card, "SIGNAL LOST  /  FACILITY 07", 17f, 42f, color: new Color(0.48f, 0.54f, 0.52f));
        CreateThemeDivider(card);
        CreateButton(card, "NEW GAME", ShowNewGameBriefing);
        CreateButton(card, "SETTINGS", () => OpenSettings(mainMenuPanel));
        CreateButton(card, "CREDITS", () => FadeToPanel(creditsPanel, true));
        CreateButton(card, "QUIT", QuitGame);
        ConfigureCenteredMenuButtons(card, 520f);
    }

    private void BuildSettings(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            BuildFreePsxSettings(panel);
            return;
        }

        RectTransform card = CreateCard(panel, 720f, 740f);
        CreateLabel(card, "FACILITY OPTIONS", 40f, 64f);
        CreateThemeDivider(card);
        RectTransform[] pages = CreateThemeTabs(card, "AUDIO", "DISPLAY");

        CreateLabel(pages[0], "MUSIC LEVEL", 18f, 30f, TextAlignmentOptions.Left);
        musicSlider = CreateSlider(pages[0], 0.35f, SetMusicVolume, true);
        CreateLabel(pages[0], "SOUND AND AMBIENCE", 18f, 30f, TextAlignmentOptions.Left);
        effectsSlider = CreateSlider(pages[0], 0.8f, SetEffectsVolume, true);

        CreateLabel(pages[1], "DISPLAY", 18f, 30f, TextAlignmentOptions.Left);
        scanlineToggle = CreateThemeToggle(pages[1], "CRT SCANLINES", PlayerPrefs.GetInt("DontStare.CRTScanlines", 1) == 1,
            false, null, SetScanlinesEnabled);
        CreateLabel(pages[1], "STATIC EFFECT INTENSITY", 18f, 30f, TextAlignmentOptions.Left);
        staticIntensitySlider = CreateSlider(pages[1], GetStaticIntensityPreference(), SetStaticIntensity, true);
        staticIntensitySlider.maxValue = 0.25f;
        displayModeDropdown = MakeThemeRect("Dropdown", pages[1]).GetComponent<TMP_Dropdown>();
        if (displayModeDropdown != null)
        {
            if (displayModeDropdown.captionText != null) displayModeDropdown.captionText.fontSize = 18f;
            if (displayModeDropdown.itemText != null) displayModeDropdown.itemText.fontSize = 18f;
            displayModeDropdown.ClearOptions();
            displayModeDropdown.AddOptions(new System.Collections.Generic.List<string> { "WINDOWED  /  16:9", "FULLSCREEN  /  16:9" });
            int savedMode = PlayerPrefs.GetInt(FullscreenPreference, 1);
            displayModeDropdown.SetValueWithoutNotify(savedMode);
            SetFullscreenMode(savedMode);
            displayModeDropdown.onValueChanged.AddListener(SetFullscreenMode);
            LayoutElement dropdownLayout = displayModeDropdown.GetComponent<LayoutElement>();
            if (dropdownLayout == null) dropdownLayout = displayModeDropdown.gameObject.AddComponent<LayoutElement>();
            dropdownLayout.preferredHeight = ScaleUi(48f);
        }
        CreateButton(card, "BACK", CloseSettings);
    }

    private void BuildFreePsxSettings(Transform panel)
    {
        RectTransform art = CreateFreePsxBackdrop(panel, freePsxOptions);
        RectTransform settingsSurface = CreateFreePsxRect("Window", art);
        settingsSurface.name = "Settings Content Surface";
        settingsSurface.anchorMin = new Vector2(0.06f, 0.15f);
        settingsSurface.anchorMax = new Vector2(0.95f, 0.84f);
        settingsSurface.offsetMin = Vector2.zero;
        settingsSurface.offsetMax = Vector2.zero;
        CreateFreePsxAnchoredLabel(art, "Settings Music Label", "MUSIC VOLUME",
            new Vector2(0.285f, 0.67f), new Vector2(620f, 50f), 23f,
            TextAlignmentOptions.MidlineLeft);
        musicSlider = CreateSlider(art, 0.35f, SetMusicVolume, true);
        PositionFreePsxControl(musicSlider.GetComponent<RectTransform>(), new Vector2(0.73f, 0.67f),
            new Vector2(560f, 38f));

        CreateFreePsxAnchoredLabel(art, "Settings Effects Label", "EFFECTS VOLUME",
            new Vector2(0.285f, 0.55f), new Vector2(620f, 50f), 23f,
            TextAlignmentOptions.MidlineLeft);
        effectsSlider = CreateSlider(art, 0.8f, SetEffectsVolume, true);
        PositionFreePsxControl(effectsSlider.GetComponent<RectTransform>(), new Vector2(0.73f, 0.55f),
            new Vector2(560f, 38f));

        CreateFreePsxAnchoredLabel(art, "Settings Scanline Label", "CRT SCANLINES",
            new Vector2(0.3f, 0.42f), new Vector2(650f, 54f), 23f,
            TextAlignmentOptions.MidlineLeft);
        scanlineToggle = CreateThemeToggle(art, "ENABLE", PlayerPrefs.GetInt("DontStare.CRTScanlines", 1) == 1,
            false, null, SetScanlinesEnabled);
        PositionFreePsxControl(scanlineToggle.GetComponent<RectTransform>(), new Vector2(0.76f, 0.42f),
            new Vector2(220f, 44f));

        CreateFreePsxAnchoredLabel(art, "Static Intensity Label", "STATIC INTENSITY  /  ZERO TO DISABLE",
            new Vector2(0.3f, 0.29f), new Vector2(650f, 54f), 23f,
            TextAlignmentOptions.MidlineLeft);
        staticIntensitySlider = CreateSlider(art, GetStaticIntensityPreference(), SetStaticIntensity, true);
        staticIntensitySlider.maxValue = 0.25f;
        PositionFreePsxControl(staticIntensitySlider.GetComponent<RectTransform>(), new Vector2(0.76f, 0.29f),
            new Vector2(560f, 38f));

        string fullscreenLabel = PlayerPrefs.GetInt(FullscreenPreference, 1) == 1
            ? "FULLSCREEN  ON" : "FULLSCREEN  OFF";
        fullscreenModeButton = CreateFreePsxActionButton(art, fullscreenLabel,
            new Vector2(0.72f, 0.18f), new Vector2(420f, 50f), ToggleFullscreenMode);
        CreateFreePsxActionButton(art, "BACK", new Vector2(0.9f, 0.08f),
            new Vector2(240f, 48f), CloseSettings);
    }

    private static void PositionFreePsxControl(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        LayoutElement layout = rect.GetComponent<LayoutElement>();
        if (layout != null) layout.ignoreLayout = true;
    }

    private Toggle CreateThemeToggle(Transform parent, string label, bool initialValue, bool radio,
        ToggleGroup group, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        if (FreePsxUiEnabled)
        {
            GameObject toggleObject = CreateRect(label + " Toggle", parent);
            Image background = toggleObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.06f, 0.055f, 0.95f);
            background.raycastTarget = true;
            Toggle freeToggle = toggleObject.AddComponent<Toggle>();
            freeToggle.targetGraphic = background;
            freeToggle.group = group;

            GameObject markObject = CreateRect("Check Mark", toggleObject.transform);
            RectTransform markRect = markObject.GetComponent<RectTransform>();
            markRect.anchorMin = new Vector2(0f, 0.5f);
            markRect.anchorMax = new Vector2(0f, 0.5f);
            markRect.pivot = new Vector2(0f, 0.5f);
            markRect.anchoredPosition = new Vector2(10f, 0f);
            markRect.sizeDelta = new Vector2(22f, 22f);
            Image markImage = markObject.AddComponent<Image>();
            markImage.color = new Color(0.86f, 0.2f, 0.13f, 1f);
            markImage.raycastTarget = false;
            freeToggle.graphic = markImage;

            GameObject labelObject = CreateRect("Toggle Label", toggleObject.transform);
            StretchToParent(labelObject.GetComponent<RectTransform>());
            TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
            if (FreePsxFont != null) text.font = FreePsxFont;
            text.fontSize = 20f;
            text.color = new Color(0.91f, 0.87f, 0.76f, 1f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.margin = new Vector4(44f, 2f, 8f, 2f);
            text.raycastTarget = false;
            freeToggle.SetIsOnWithoutNotify(initialValue);
            if (onChanged != null) freeToggle.onValueChanged.AddListener(onChanged);
            LayoutElement freeLayout = toggleObject.AddComponent<LayoutElement>();
            freeLayout.preferredHeight = 46f;
            freeLayout.preferredWidth = 300f;
            return freeToggle;
        }

        RectTransform toggleRect = MakeThemeRect(radio ? "Radio" : "Checkbox", parent);
        toggleRect.name = label;
        Toggle toggle = toggleRect.GetComponent<Toggle>();
        if (toggle == null) toggle = toggleRect.gameObject.AddComponent<Toggle>();
        toggle.group = group;
        toggle.SetIsOnWithoutNotify(initialValue);
        TMP_Text labelText = toggleRect.Find("Label") != null
            ? toggleRect.Find("Label").GetComponent<TMP_Text>()
            : toggleRect.GetComponentInChildren<TMP_Text>(true);
        if (labelText != null)
        {
            labelText.text = label;
            labelText.fontSize = 18f;
        }
        if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);
        LayoutElement layout = toggleRect.GetComponent<LayoutElement>();
        if (layout == null) layout = toggleRect.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = ScaleUi(36f);
        return toggle;
    }

    private void SetScanlinesEnabled(bool enabled)
    {
        PlayerPrefs.SetInt("DontStare.CRTScanlines", enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (vhsOverlay != null) vhsOverlay.SetScanlinesEnabled(enabled);
    }

    private const string StaticIntensityPreference = "DontStare.VhsStaticIntensity";

    private float GetStaticIntensityPreference() =>
        Mathf.Clamp(PlayerPrefs.GetFloat(StaticIntensityPreference, 0.12f), 0f, 0.25f);

    private void SetStaticIntensity(float intensity)
    {
        intensity = Mathf.Clamp(intensity, 0f, 0.25f);
        PlayerPrefs.SetFloat(StaticIntensityPreference, intensity);
        PlayerPrefs.Save();
        if (vhsOverlay != null) vhsOverlay.SetStaticIntensity(intensity);
    }

    private void SetFullscreenMode(int selection)
    {
        Resolution display = Screen.currentResolution;
        int width = 1920;
        int height = 1080;
        FullScreenMode mode;
        if (selection == 1)
        {
            mode = FullScreenMode.ExclusiveFullScreen;
            if (display.width < width || display.height < height)
            {
                width = display.width;
                height = display.height;
            }
        }
        else
        {
            mode = FullScreenMode.Windowed;
            float fit = Mathf.Min(1f, display.width / 1920f, display.height / 1080f);
            width = Mathf.Max(640, Mathf.RoundToInt(1920f * fit));
            height = Mathf.Max(360, Mathf.RoundToInt(1080f * fit));
        }

        Screen.SetResolution(width, height, mode);
        PlayerPrefs.SetInt(FullscreenPreference, selection);
        PlayerPrefs.Save();
        TMP_Text fullscreenLabel = fullscreenModeButton != null
            ? fullscreenModeButton.GetComponentInChildren<TMP_Text>(true) : null;
        if (fullscreenLabel != null)
            fullscreenLabel.text = selection == 1 ? "FULLSCREEN  ON" : "FULLSCREEN  OFF";
    }

    private void ToggleFullscreenMode()
    {
        int nextMode = PlayerPrefs.GetInt(FullscreenPreference, 1) == 1 ? 0 : 1;
        SetFullscreenMode(nextMode);
    }

    private void BuildPauseMenu(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            RectTransform art = CreateFreePsxBackdrop(panel, freePsxPauseMenu);
            CreateFreePsxAnchoredLabel(art, "Pause Header", "PAUSED  /  FACILITY 07",
                new Vector2(0.3f, 0.88f), new Vector2(700f, 64f), 34f,
                TextAlignmentOptions.Center, new Color(0.86f, 0.79f, 0.66f, 1f));
            CreateFreePsxActionButton(art, "RESUME GAME", new Vector2(0.3f, 0.665f),
                new Vector2(760f, 82f), ResumeGame);
            CreateFreePsxActionButton(art, "FIELD INVENTORY", new Vector2(0.3f, 0.555f),
                new Vector2(760f, 82f), () => OpenInventory(true));
            CreateFreePsxActionButton(art, "OPTIONS", new Vector2(0.3f, 0.435f),
                new Vector2(760f, 82f), () => OpenSettings(pausePanel));
            CreateFreePsxActionButton(art, "MAIN MENU", new Vector2(0.3f, 0.315f),
                new Vector2(760f, 82f), ShowMainMenu);
            pauseCheckpointText = CreateFreePsxAnchoredLabel(art, "Pause Checkpoint", "CHECKPOINT  /  " +
                (gameManager != null ? gameManager.CurrentCheckpointName : "STARTING AREA"),
                new Vector2(0.72f, 0.91f), new Vector2(620f, 42f), 20f,
                TextAlignmentOptions.Center, new Color(0.82f, 0.76f, 0.64f, 1f));
            CreateFreePsxActionButton(art, "RESTART LEVEL", new Vector2(0.67f, 0.09f),
                new Vector2(300f, 48f), RestartLevel);
            CreateFreePsxActionButton(art, "QUIT GAME", new Vector2(0.86f, 0.09f),
                new Vector2(250f, 48f), QuitGame);
            return;
        }

        RectTransform card = CreateCard(panel, 620f, 620f, true);
        CreateLabel(card, "PAUSED", 48f, 90f);
        CreateThemeDivider(card);
        RectTransform checkpointSlot = MakeThemeRect("SaveSlot", card);
        PixelButton checkpointButton = checkpointSlot.GetComponent<PixelButton>();
        if (checkpointButton != null)
        {
            checkpointButton.text = "CURRENT CHECKPOINT  |  " +
                                    (gameManager != null ? gameManager.CurrentCheckpointName : "Starting Area");
            checkpointButton.interactable = false;
            checkpointButton.SetIcon(GetThemeSprite("Marks/save"));
            if (checkpointButton.label != null) checkpointButton.label.fontSize = 18f;
            pauseCheckpointText = checkpointButton.label;
        }
        LayoutElement checkpointLayout = checkpointSlot.GetComponent<LayoutElement>();
        if (checkpointLayout == null) checkpointLayout = checkpointSlot.gameObject.AddComponent<LayoutElement>();
        checkpointLayout.preferredHeight = ScaleUi(52f);
        checkpointLayout.preferredWidth = ScaleUi(520f);
        checkpointLayout.flexibleWidth = 0f;
        CreateButton(card, "RESUME", ResumeGame);
        CreateButton(card, "INVENTORY", () => OpenInventory(true));
        CreateButton(card, "READ SURVIVAL NOTICE", ReviewBriefing);
        CreateButton(card, "SETTINGS", () => OpenSettings(pausePanel));
        CreateButton(card, "RESTART LEVEL", RestartLevel);
        CreateButton(card, "MAIN MENU", ShowMainMenu);
        CreateButton(card, "QUIT GAME", QuitGame);
        ConfigureCenteredMenuButtons(card, 520f);
    }

    private void ConfigureCenteredMenuButtons(RectTransform card, float width)
    {
        VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
        if (layout != null) layout.childForceExpandWidth = false;
        for (int i = 0; i < card.childCount; i++)
        {
            Button button = card.GetChild(i).GetComponent<Button>();
            if (button == null) continue;
            LayoutElement buttonLayout = button.GetComponent<LayoutElement>();
            if (buttonLayout == null) buttonLayout = button.gameObject.AddComponent<LayoutElement>();
            buttonLayout.preferredWidth = ScaleUi(width);
            buttonLayout.flexibleWidth = 0f;
        }
    }

    private void BuildBriefing(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            BuildFreePsxBriefing(panel);
            return;
        }

        RectTransform card = CreateCard(panel, 820f, 820f);
        CreateLabel(card, "SURVIVAL NOTICE", 40f, 64f, color: new Color(0.76f, 0.79f, 0.74f));
        RectTransform document = MakeThemeRect("DocumentPanel", card);
        LayoutElement documentLayout = document.GetComponent<LayoutElement>();
        if (documentLayout == null) documentLayout = document.gameObject.AddComponent<LayoutElement>();
        documentLayout.preferredHeight = ScaleUi(116f);
        TMP_Text noticeText = CreateLabel(document,
            "HOSTILE ENTITIES HAVE BEEN REPORTED INSIDE THIS FACILITY. YOUR OBJECTIVE IS TO FIND THE SIGNAL ORBS AND REACH THE EXIT.",
            19f, 108f, color: new Color(0.63f, 0.68f, 0.64f));
        noticeText.textWrappingMode = TextWrappingModes.Normal;
        CreateScrollDocument(card,
            "Your flashlight helps you see, but it may also expose you. Running is loud. Crouching reduces your noise. " +
            "Listen before entering a corridor. Some entities react when watched; others move when ignored. " +
            "Running will not save you from every encounter.\n\nWASD MOVE  |  MOUSE LOOK  |  SHIFT SPRINT  |  C CROUCH\n" +
            "F FLASHLIGHT  |  E INTERACT  |  Q RADAR  |  I INVENTORY  |  ESC PAUSE", 180f);
        CreateLabel(card,
            "STAY QUIET. WATCH YOUR SURROUNDINGS. DO NOT ASSUME YOU ARE ALONE.",
            16f, 54f, color: new Color(0.63f, 0.27f, 0.25f));
        CreateButton(card, "ENTER THE FACILITY", EnterFacility);
        CreateButton(card, "BACK", ReturnFromBriefing);
    }

    private void BuildFreePsxBriefing(Transform panel)
    {
        RectTransform art = CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform document = CreateFreePsxRect("Window", art);
        document.name = "Survival Notice Surface";
        document.anchorMin = new Vector2(0.08f, 0.035f);
        document.anchorMax = new Vector2(0.92f, 0.965f);
        document.offsetMin = Vector2.zero;
        document.offsetMax = Vector2.zero;
        Outline border = document.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(0.56f, 0.35f, 0.23f, 1f);
        border.effectDistance = new Vector2(2f, 2f);

        CreateFreePsxAnchoredLabel(art, "Survival Notice Title", "SURVIVAL NOTICE",
            new Vector2(0.5f, 0.9f), new Vector2(1180f, 66f), 42f,
            TextAlignmentOptions.Center, new Color(0.87f, 0.84f, 0.75f, 1f));

        TMP_Text objective = CreateFreePsxAnchoredLabel(art, "Survival Notice Objective",
            "HOSTILE ENTITIES HAVE BEEN REPORTED. FIND THE SIGNAL ORBS AND REACH THE EXIT.",
            new Vector2(0.5f, 0.79f), new Vector2(1180f, 68f), 21f,
            TextAlignmentOptions.Center, new Color(0.73f, 0.78f, 0.7f, 1f));
        objective.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text advice = CreateFreePsxAnchoredLabel(art, "Survival Notice Advice",
            "Your flashlight reveals the corridors but drains its battery. Running is loud; crouching is quieter.\n" +
            "Some entities react when watched; others move when ignored. Listen before entering a corridor.",
            new Vector2(0.5f, 0.625f), new Vector2(1180f, 120f), 21f,
            TextAlignmentOptions.Center, new Color(0.82f, 0.78f, 0.69f, 1f));
        advice.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text controls = CreateFreePsxAnchoredLabel(art, "Survival Notice Controls",
            "WASD MOVE  |  MOUSE LOOK  |  SHIFT SPRINT  |  C CROUCH\n" +
            "F FLASHLIGHT  |  E INTERACT  |  Q RADAR  |  I INVENTORY  |  ESC PAUSE",
            new Vector2(0.5f, 0.435f), new Vector2(1220f, 86f), 18f,
            TextAlignmentOptions.Center, new Color(0.77f, 0.75f, 0.68f, 1f));
        controls.textWrappingMode = TextWrappingModes.Normal;

        CreateFreePsxAnchoredLabel(art, "Survival Notice Warning",
            "STAY QUIET. WATCH YOUR SURROUNDINGS. DO NOT ASSUME YOU ARE ALONE.",
            new Vector2(0.5f, 0.285f), new Vector2(1220f, 42f), 17f,
            TextAlignmentOptions.Center, new Color(0.78f, 0.32f, 0.24f, 1f));

        CreateFreePsxActionButton(art, "ENTER THE FACILITY", new Vector2(0.5f, 0.155f),
            new Vector2(500f, 58f), EnterFacility);
        CreateFreePsxActionButton(art, "BACK", new Vector2(0.5f, 0.075f),
            new Vector2(280f, 48f), ReturnFromBriefing);
    }

    private void CreateScrollDocument(Transform parent, string text, float height)
    {
        if (FreePsxUiEnabled)
        {
            TMP_Text documentText = CreateLabel(parent, text, 19f, height, TextAlignmentOptions.Left,
                new Color(0.78f, 0.75f, 0.68f, 1f));
            documentText.textWrappingMode = TextWrappingModes.Normal;
            return;
        }

        RectTransform scrollRect = MakeThemeRect("ScrollView", parent);
        LayoutElement scrollLayout = scrollRect.GetComponent<LayoutElement>();
        if (scrollLayout == null) scrollLayout = scrollRect.gameObject.AddComponent<LayoutElement>();
        scrollLayout.preferredHeight = ScaleUi(height);
        ScrollRect scroll = scrollRect.GetComponent<ScrollRect>();
        if (scroll != null)
        {
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        RectTransform content = scroll != null ? scroll.content : null;
        if (content == null && scrollRect.Find("Viewport/Content") != null)
            content = scrollRect.Find("Viewport/Content").GetComponent<RectTransform>();
        if (content == null) return;
        foreach (Transform oldChild in content) Destroy(oldChild.gameObject);
        VerticalLayoutGroup contentLayout = content.GetComponent<VerticalLayoutGroup>();
        if (contentLayout == null) contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        CreateLabel(content, text, 18f, 320f, TextAlignmentOptions.Left,
            new Color(0.68f, 0.71f, 0.67f));
    }

    private void BuildCredits(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 500f);
        CreateLabel(card, "FIELD RECORD", 40f, 72f, prefabOverride: "Ink");
        RectTransform document = MakeThemeRect("DocumentPanel", card);
        LayoutElement documentLayout = document.GetComponent<LayoutElement>();
        if (documentLayout != null) documentLayout.preferredHeight = ScaleUi(230f);
        CreateScrollDocument(document,
            "DON'T STARE!\n\nA procedural survival horror game.\nBuilt with Unity 6 using industrial, creature, audio, and FREEPSXUI asset packs.",
            200f);
        CreateButton(card, "BACK", () => FadeToPanel(mainMenuPanel, true));
    }

    private void BuildMessagePanel(Transform panel, string heading, string message)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 650f, 300f);
        CreateLabel(card, heading, 42f, 80f);
        RectTransform dialogue = MakeThemeRect("DialoguePanel", card);
        LayoutElement dialogueLayout = dialogue.GetComponent<LayoutElement>();
        if (dialogueLayout != null) dialogueLayout.preferredHeight = ScaleUi(90f);
        CreateLabel(dialogue, message, 22f, 80f, color: new Color(0.68f, 0.76f, 0.74f));
    }

    private void BuildGameOver(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 460f);
        CreateLabel(card, "GAME OVER", 48f, 90f);
        CreateLabel(card, "The maze has claimed you.", 22f, 60f, color: new Color(0.68f, 0.76f, 0.74f));
        CreateButton(card, "RETRY", RestartLevel);
        CreateButton(card, "MAIN MENU", ShowMainMenu);
    }

    private void BuildLevelComplete(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 470f);
        CreateLabel(card, "LEVEL COMPLETE", 42f, 90f);
        CreateLabel(card, "You made it out. Keep moving.", 22f, 60f, color: new Color(0.68f, 0.76f, 0.74f));
        CreateButton(card, "NEXT LEVEL", LoadNextLevel);
        CreateButton(card, "MAIN MENU", ShowMainMenu);
    }

    private void BuildQuitConfirmation(Transform panel)
    {
        if (FreePsxUiEnabled)
        {
            RectTransform art = CreateFreePsxBackdrop(panel, freePsxQuestion);
            CreateFreePsxHotspot(art, "CONFIRM EXIT", new Vector2(0.42f, 0.56f),
                new Vector2(0.22f, 0.1f), QuitGameNow);
            CreateFreePsxHotspot(art, "CANCEL EXIT", new Vector2(0.61f, 0.56f),
                new Vector2(0.22f, 0.1f), CancelQuit);
            return;
        }

        RectTransform card = CreateCard(panel, 620f, 350f);
        CreateLabel(card, "EXIT GAME?", 42f, 76f);
        CreateButton(card, "YES", QuitGameNow);
        CreateButton(card, "NO", CancelQuit);
    }

    private void BuildHud(Transform hud)
    {
        GameObject flashOverlayObject = CreateRect("Emergency Flash Screen Bloom", hud);
        StretchToParent(flashOverlayObject.GetComponent<RectTransform>());
        emergencyFlashOverlay = flashOverlayObject.AddComponent<Image>();
        emergencyFlashOverlay.color = new Color(1f, 1f, 1f, 0f);
        emergencyFlashOverlay.raycastTarget = false;
        flashOverlayObject.transform.SetAsFirstSibling();

        GameObject batteryGroup = CreateRect("Flashlight Battery Indicator", hud);
        RectTransform batteryGroupRect = batteryGroup.GetComponent<RectTransform>();
        SetHudRect(batteryGroupRect, Vector2.zero, Vector2.zero,
            new Vector2(36f, 28f), new Vector2(320f, 56f), TextAlignmentOptions.Left);
        flashlightBatteryCanvasGroup = batteryGroup.AddComponent<CanvasGroup>();
        flashlightBatteryCanvasGroup.alpha = 0f;
        flashlightBatteryCanvasGroup.interactable = false;
        flashlightBatteryCanvasGroup.blocksRaycasts = false;

        RectTransform flashlightIcon = CreateHudMark("Flashlight Icon", batteryGroup.transform, "flashlight", 32f);
        SetHudRect(flashlightIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0f), new Vector2(32f, 32f), TextAlignmentOptions.Center);
        flashlightBatteryLabel = CreateHudText("Flashlight Battery Label", batteryGroup.transform,
            "BATTERY  100%", 18f, "Fine");
        SetHudRect(flashlightBatteryLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(40f, -2f), new Vector2(270f, 26f), TextAlignmentOptions.Left);
        flashlightBatteryLabel.color = Color.white;
        flashlightBatteryBar = CreateThemeBar(batteryGroup.transform, "FineBar", 1f, 270f, 10f);
        SetHudRect(flashlightBatteryBar.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(40f, 0f), new Vector2(270f, 10f), TextAlignmentOptions.Left);
        if (flashlightBatteryBar.fill != null)
        {
            flashlightBatteryFill = flashlightBatteryBar.fill.GetComponent<Image>();
            if (flashlightBatteryFill != null)
                flashlightBatteryFill.color = new Color(0.86f, 0.9f, 0.86f, 1f);
        }

        emergencyFlashChargesText = CreateHudText("Emergency Flash Charges", hud, "FLASH CELL  05", 16f, "Hint");
        SetHudRect(emergencyFlashChargesText.rectTransform, Vector2.zero, Vector2.zero,
            new Vector2(374f, 30f), new Vector2(210f, 24f), TextAlignmentOptions.Left);
        emergencyFlashChargesText.color = new Color(0.52f, 0.82f, 1f, 0.95f);

        if (FreePsxUiEnabled)
        {
            RectTransform promptPanel = CreateFreePsxRect("DialoguePanel", hud);
            promptPanel.name = "Interaction Prompt Panel";
            SetHudRect(promptPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 115f), new Vector2(640f, 50f), TextAlignmentOptions.Center);
            interactionPromptRoot = promptPanel.gameObject;
            interactionPromptText = CreateFreePsxAnchoredLabel(promptPanel, "Interaction Prompt",
                string.Empty, new Vector2(0.5f, 0.5f), new Vector2(600f, 40f), 20f,
                TextAlignmentOptions.Center);
            interactionPromptRoot.SetActive(false);

            RectTransform toastPanel = CreateFreePsxRect("Window", hud);
            toastPanel.name = "Objective Notification Panel";
            SetHudRect(toastPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(800f, 54f), TextAlignmentOptions.Center);
            objectiveToastRoot = toastPanel.gameObject;
            objectiveText = CreateFreePsxAnchoredLabel(toastPanel, "Objective Notification",
                string.Empty, new Vector2(0.5f, 0.5f), new Vector2(780f, 48f), 22f,
                TextAlignmentOptions.Center);
        }
        else
        {
            interactionPromptText = CreateHudText("Interaction Prompt", hud, string.Empty, 20f);
            interactionPromptRoot = GetLabelRoot(interactionPromptText);
            SetHudRect(interactionPromptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 115f), new Vector2(600f, 34f), TextAlignmentOptions.Center);

            objectiveText = CreateHudText("Objective Notification", hud, string.Empty, 22f);
            objectiveToastRoot = GetLabelRoot(objectiveText);
            SetHudRect(objectiveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(700f, 42f), TextAlignmentOptions.Center);
        }

        objectiveToastGroup = objectiveToastRoot.AddComponent<CanvasGroup>();
        objectiveToastGroup.alpha = 0f;
        objectiveToastGroup.interactable = false;
        objectiveToastGroup.blocksRaycasts = false;
        objectiveToastRoot.SetActive(false);

    }

    private void BuildRadarHud(Transform panel)
    {
        const float displaySize = 760f;
        radarDisplayRect = CreateRect("Circular Radar Display", panel).GetComponent<RectTransform>();
        radarDisplayRect.anchorMin = radarDisplayRect.anchorMax = radarDisplayRect.pivot = new Vector2(0.5f, 0.5f);
        radarDisplayRect.anchoredPosition = Vector2.zero;
        radarDisplayRect.sizeDelta = new Vector2(displaySize, displaySize);

        radarDiskTexture = CreateRadarDiskTexture(512);
        radarFadeTexture = CreateRadarFadeTexture(256);
        GameObject diskObject = CreateRect("Radar Phosphor", radarDisplayRect);
        StretchToParent(diskObject.GetComponent<RectTransform>());
        RawImage disk = diskObject.AddComponent<RawImage>();
        disk.texture = radarDiskTexture;
        disk.raycastTarget = false;

        GameObject tiles = CreateRect("Radar Nearby Structure", radarDisplayRect);
        radarGridRect = tiles.GetComponent<RectTransform>();
        StretchToParent(radarGridRect);
        GridLayoutGroup grid = tiles.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = RadarGridSize;
        float radarCellSize = (displaySize - (RadarGridSize - 1) * 2f) / RadarGridSize;
        grid.cellSize = new Vector2(radarCellSize, radarCellSize);
        grid.spacing = new Vector2(2f, 2f);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.startCorner = GridLayoutGroup.Corner.LowerLeft;
        radarTiles = new Image[RadarGridSize, RadarGridSize];
        radarTileKnown = new bool[RadarGridSize, RadarGridSize];
        for (int z = 0; z < RadarGridSize; z++)
        {
            for (int x = 0; x < RadarGridSize; x++)
            {
                GameObject tile = CreateRect("Radar Terrain Cell", tiles.transform);
                Image image = tile.AddComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = false;
                radarTiles[x, z] = image;
            }
        }

        radarContactRoot = CreateRect("Radar Returns", radarDisplayRect).GetComponent<RectTransform>();
        StretchToParent(radarContactRoot);
        radarPlayerMarker = CreateHudText("Player Heading", radarContactRoot, "▲", 34f).rectTransform;
        radarPlayerMarker.anchorMin = radarPlayerMarker.anchorMax = new Vector2(0.5f, 0.5f);
        radarPlayerMarker.pivot = new Vector2(0.5f, 0.5f);
        radarPlayerMarker.anchoredPosition = Vector2.zero;
        radarPlayerMarker.sizeDelta = new Vector2(54f, 54f);
        TMP_Text playerArrow = radarPlayerMarker.GetComponent<TMP_Text>();
        if (playerArrow != null)
        {
            playerArrow.alignment = TextAlignmentOptions.Center;
            playerArrow.color = new Color(0.68f, 1f, 0.74f, 1f);
            playerArrow.raycastTarget = false;
        }

        radarSweep = CreateRadarMarker("Rotating Sweep", radarContactRoot, 3f,
            new Color(0.52f, 1f, 0.58f, 0.38f));
        radarSweep.anchorMin = radarSweep.anchorMax = new Vector2(0.5f, 0.5f);
        radarSweep.pivot = new Vector2(0.5f, 0f);
        radarSweep.sizeDelta = new Vector2(3f, displaySize * 0.48f);
        radarSweep.anchoredPosition = Vector2.zero;

        radarStaticBands = new Image[5];
        for (int i = 0; i < radarStaticBands.Length; i++)
        {
            GameObject band = CreateRect("Radar Interference Line", radarDisplayRect);
            RectTransform bandRect = band.GetComponent<RectTransform>();
            bandRect.anchorMin = new Vector2(0f, 0.5f);
            bandRect.anchorMax = new Vector2(1f, 0.5f);
            bandRect.pivot = new Vector2(0.5f, 0.5f);
            bandRect.sizeDelta = new Vector2(0f, 2f + (i % 2));
            bandRect.anchoredPosition = new Vector2(0f, -150f + i * 72f);
            radarStaticBands[i] = band.AddComponent<Image>();
            radarStaticBands[i].color = new Color(0.44f, 0.88f, 0.5f, 0f);
            radarStaticBands[i].raycastTarget = false;
        }

        GameObject fadeObject = CreateRect("Circular Radar Falloff", radarDisplayRect);
        StretchToParent(fadeObject.GetComponent<RectTransform>());
        RawImage fade = fadeObject.AddComponent<RawImage>();
        fade.texture = radarFadeTexture;
        fade.raycastTarget = false;

        TMP_Text title = CreateHudText("Radar Terminal Title", panel,
            "FIELD SCANNER  //  Q OR ESC TO CLOSE", 30f);
        SetHudRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -54f), new Vector2(1200f, 58f), TextAlignmentOptions.Center);
        title.color = new Color(0.78f, 0.94f, 0.78f, 1f);

        radarStatusText = CreateHudText("Radar Signal Status", panel, "SWEEP INITIALIZING", 18f);
        SetHudRect(radarStatusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -108f), new Vector2(800f, 34f), TextAlignmentOptions.Center);
        radarStatusText.color = new Color(0.5f, 0.84f, 0.56f, 1f);

        radarRangeText = CreateHudText("Radar Range", panel, "RANGE  16.4 M  /  NORTH UP", 16f);
        SetHudRect(radarRangeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 78f), new Vector2(700f, 30f), TextAlignmentOptions.Center);
        radarRangeText.color = new Color(0.46f, 0.68f, 0.48f, 1f);

        TMP_Text legend = CreateHudText("Radar Legend", panel,
            "▲ OPERATOR     ■ SIGNAL ORB     ■ UNRELIABLE THREAT RETURN", 17f);
        SetHudRect(legend.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 42f), new Vector2(1100f, 30f), TextAlignmentOptions.Center);
        legend.color = new Color(0.58f, 0.72f, 0.58f, 1f);
    }

    private static Texture2D CreateRadarDiskTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Runtime Radar Phosphor Disk",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                if (radius > 1f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float alpha = 1f - Mathf.SmoothStep(0.975f, 1f, radius);
                float ring = Mathf.Max(
                    1f - Mathf.Clamp01(Mathf.Abs(radius - 0.94f) / 0.006f),
                    1f - Mathf.Clamp01(Mathf.Abs(radius - 0.62f) / 0.004f));
                float crosshair = Mathf.Max(
                    1f - Mathf.Clamp01(Mathf.Abs(nx) / 0.0035f),
                    1f - Mathf.Clamp01(Mathf.Abs(ny) / 0.0035f));
                float scanline = y % 6 == 0 ? 0.035f : 0f;
                float phosphor = Mathf.Clamp01(0.065f + ring * 0.22f + crosshair * 0.11f + scanline);
                pixels[y * size + x] = new Color(0.012f + phosphor * 0.16f,
                    0.028f + phosphor * 0.38f, 0.018f + phosphor * 0.16f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D CreateRadarFadeTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Runtime Radar Radial Falloff",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.SmoothStep(0.64f, 1f, radius);
                float rim = 1f - Mathf.Clamp01(Mathf.Abs(radius - 0.945f) / 0.009f);
                Color color = Color.Lerp(Color.black, new Color(0.12f, 0.58f, 0.25f), rim);
                pixels[y * size + x] = new Color(color.r, color.g, color.b, Mathf.Max(alpha, rim));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
    private RectTransform CreateRadarMarker(string markerName, Transform parent, float size, Color color)
    {
        GameObject marker = CreateRect(markerName, parent);
        RectTransform rect = marker.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        Image image = marker.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        LayoutElement layout = marker.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
        return rect;
    }

    private void RefreshRadar()
    {
        if (handheldRadar == null)
        {
            if (playerController == null) playerController = Object.FindFirstObjectByType<PlayerController>();
            if (playerController != null) handheldRadar = playerController.GetComponent<HandheldRadar>();
        }

        if (radarPanel == null) return;
        bool visible = radarInterfaceOpen && handheldRadar != null && handheldRadar.IsActive && !inventoryVisible &&
                       gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing;
        if (!visible || radarPanel == null || !radarPanel.activeSelf) return;

        float sweepAngle = Mathf.Repeat(Time.unscaledTime * RadarSweepDegreesPerSecond, 360f);
        if (radarSweep != null)
            radarSweep.localRotation = Quaternion.Euler(0f, 0f, -sweepAngle);

        if (Time.unscaledTime >= nextRadarRefresh)
        {
            nextRadarRefresh = Time.unscaledTime + 0.1f;
            RefreshRadarMaze(sweepAngle);
        }

        if (playerController != null)
            radarPlayerMarker.localRotation = Quaternion.Euler(0f, 0f, -playerController.transform.eulerAngles.y);
        if (Time.unscaledTime >= nextRadarContactsRefresh)
        {
            nextRadarContactsRefresh = Time.unscaledTime + 0.12f;
            RefreshRadarContacts();
        }
    }

    private void RefreshRadarMaze(float sweepAngle)
    {
        if (mazeController == null) mazeController = Object.FindFirstObjectByType<ProceduralMazeController>();
        if (mazeController == null || playerController == null) return;
        Vector2Int center = mazeController.WorldToMazeTile(playerController.transform.position);
        if (!hasRadarGridCenter || center != radarGridCenter)
        {
            radarGridCenter = center;
            hasRadarGridCenter = true;
            for (int z = 0; z < RadarGridSize; z++)
            {
                for (int x = 0; x < RadarGridSize; x++)
                {
                    radarTileKnown[x, z] = false;
                    radarTiles[x, z].color = new Color(0f, 0f, 0f, 0f);
                }
            }
        }

        float radiusInTiles = Mathf.Min(RadarGridRadius,
            handheldRadar != null ? handheldRadar.DisplayRange / mazeController.TileWorldSize : RadarGridRadius);
        float radiusSquared = radiusInTiles * radiusInTiles;
        for (int z = 0; z < RadarGridSize; z++)
        {
            for (int x = 0; x < RadarGridSize; x++)
            {
                int offsetX = x - RadarGridRadius;
                int offsetZ = z - RadarGridRadius;
                float distanceSquared = offsetX * offsetX + offsetZ * offsetZ;
                if (distanceSquared > radiusSquared) continue;

                float angle = Mathf.Atan2(offsetX, offsetZ) * Mathf.Rad2Deg;
                bool underSweep = distanceSquared == 0f ||
                    Mathf.Abs(Mathf.DeltaAngle(angle, sweepAngle)) <= 16f;
                if (!radarTileKnown[x, z] && underSweep)
                {
                    radarTileKnown[x, z] = true;
                    bool walkable = mazeController.IsWalkableTile(center.x + offsetX, center.y + offsetZ);
                    radarTiles[x, z].color = walkable
                        ? new Color(0.035f, 0.12f, 0.06f, 0.52f)
                        : new Color(0.3f, 0.62f, 0.38f, 0.8f);
                }
            }
        }
    }

    private void RefreshRadarContacts()
    {
        IReadOnlyList<HandheldRadar.Contact> contacts = handheldRadar.Contacts;
        while (radarBlips.Count < contacts.Count)
        {
            RectTransform blip = CreateRadarMarker("Radar Signal", radarContactRoot, 8f, Color.white);
            radarBlips.Add(blip.GetComponent<Image>());
        }

        if (playerController == null) return;

        float displayRadius = radarDisplayRect.rect.width * 0.48f;
        for (int i = 0; i < radarBlips.Count; i++)
        {
            bool visible = i < contacts.Count && contacts[i].ExpiresAt > Time.time;
            if (radarBlips[i].gameObject.activeSelf != visible)
                radarBlips[i].gameObject.SetActive(visible);
            if (!visible) continue;

            HandheldRadar.Contact contact = contacts[i];
            Vector3 offset = contact.LastKnownPosition - playerController.transform.position;
            Vector2 local = new Vector2(offset.x, offset.z) / Mathf.Max(1f, handheldRadar.DisplayRange);
            local = Vector2.ClampMagnitude(local, 1f) * displayRadius;
            Image blip = radarBlips[i];
            RectTransform blipRect = blip.rectTransform;
            blipRect.anchorMin = blipRect.anchorMax = new Vector2(0.5f, 0.5f);
            blipRect.anchoredPosition = local;
            blipRect.sizeDelta = contact.Kind == HandheldRadar.ContactKind.Threat
                ? new Vector2(15f, 15f) : new Vector2(12f, 12f);
            Color signalColor = contact.Kind == HandheldRadar.ContactKind.Threat
                ? new Color(1f, 0.25f, 0.13f, 1f)
                : new Color(0.96f, 0.78f, 0.28f, 1f);
            signalColor.a = Mathf.Clamp01((contact.ExpiresAt - Time.time) / 2.5f) *
                            Mathf.Lerp(0.45f, 1f, contact.Strength);
            blip.color = signalColor;
            blip.gameObject.SetActive(true);
        }

        bool closeThreat = false;
        for (int i = 0; i < contacts.Count; i++)
        {
            if (contacts[i].Kind == HandheldRadar.ContactKind.Threat &&
                contacts[i].Strength >= 0.68f && contacts[i].ExpiresAt > Time.time)
            {
                closeThreat = true;
                break;
            }
        }
        for (int i = 0; i < radarStaticBands.Length; i++)
        {
            float phase = Mathf.Sin(Time.unscaledTime * (15f + i * 2.2f) + i * 1.7f);
            float alpha = closeThreat && phase > 0.1f ? Random.Range(0.05f, 0.12f) : 0f;
            Color bandColor = radarStaticBands[i].color;
            bandColor.a = alpha;
            radarStaticBands[i].color = bandColor;
            if (alpha > 0f)
                radarStaticBands[i].rectTransform.anchoredPosition = new Vector2(0f,
                    Random.Range(-330f, 330f));
        }
        radarStatusText.text = closeThreat ? "THREAT ECHO" : contacts.Count > 0 ? "WEAK RETURN" : "SWEEPING";
        radarStatusText.color = closeThreat
            ? new Color(1f, 0.32f, 0.2f, 1f)
            : new Color(0.62f, 0.82f, 0.57f, 1f);
        if (radarRangeText != null)
            radarRangeText.text = "RANGE  " + handheldRadar.DisplayRange.ToString("0") + " M  /  NORTH UP";
    }

    private PixelBar CreateThemeBar(Transform parent, string prefabName, float value, float width, float height)
    {
        RectTransform rect = MakeThemeRect(prefabName, parent);
        PixelBar bar = rect.GetComponent<PixelBar>();
        if (bar == null) bar = rect.gameObject.AddComponent<PixelBar>();
        bar.value = value;
        if (FreePsxUiEnabled && bar.fill == null)
        {
            Image track = rect.GetComponent<Image>();
            if (track != null) track.color = new Color(0.16f, 0.12f, 0.1f, 0.95f);
            GameObject fillObject = CreateRect("Battery Fill", rect);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            Image fillImage = fillObject.AddComponent<Image>();
            fillImage.color = new Color(0.83f, 0.79f, 0.67f, 1f);
            fillImage.raycastTarget = false;
            bar.fill = fillRect;
            bar.caps = 0f;
        }
        LayoutElement layout = rect.GetComponent<LayoutElement>();
        if (layout == null) layout = rect.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
        layout.preferredWidth = ScaleUi(width);
        layout.preferredHeight = ScaleUi(height);
        return bar;
    }

    private RectTransform CreateHudMark(string objectName, Transform parent, string iconName, float size)
    {
        GameObject iconObject = CreateRect(objectName, parent);
        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = FindUiSprite(iconName, true) ?? FindUiSprite(iconName);
        icon.enabled = icon.sprite != null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.rectTransform.sizeDelta = new Vector2(ScaleUi(size), ScaleUi(size));
        return icon.rectTransform;
    }

    private TMP_Text CreateHudText(string objectName, Transform parent, string value, float fontSize,
        string prefabOverride = null)
    {
        TMP_Text text = CreateLabel(parent, value, fontSize, fontSize * 1.6f,
            prefabOverride: prefabOverride);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        GameObject labelRoot = GetLabelRoot(text);
        labelRoot.name = objectName;
        LayoutElement layout = labelRoot.GetComponent<LayoutElement>();
        if (layout != null) layout.ignoreLayout = true;
        return text;
    }

    private static GameObject GetLabelRoot(TMP_Text text)
    {
        if (text == null) return null;
        PixelLabel pixelLabel = text.GetComponentInParent<PixelLabel>();
        return pixelLabel != null ? pixelLabel.gameObject : text.gameObject;
    }

    private void SetHudRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size,
        TextAlignmentOptions alignment)
    {
        PixelLabel pixelLabel = rect.GetComponentInParent<PixelLabel>();
        RectTransform target = pixelLabel != null ? (RectTransform)pixelLabel.transform : rect;
        target.anchorMin = anchorMin;
        target.anchorMax = anchorMax;
        target.pivot = new Vector2(anchorMin.x, anchorMin.y);
        target.anchoredPosition = new Vector2(ScaleUi(position.x), ScaleUi(position.y));
        target.sizeDelta = new Vector2(ScaleUi(size.x), ScaleUi(size.y));
        foreach (TMP_Text text in target.GetComponentsInChildren<TMP_Text>(true))
            text.alignment = alignment;
    }

    private Slider CreateSlider(Transform parent, float initialValue, UnityEngine.Events.UnityAction<float> onChanged, bool withHandle)
    {
        RectTransform sliderRect = MakeThemeRect("Slider", parent);
        sliderRect.name = "PSX Slider";
        Slider slider = sliderRect.GetComponent<Slider>();
        if (slider == null) slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(initialValue);
        slider.wholeNumbers = false;
        if (FreePsxUiEnabled && slider.fillRect == null)
        {
            sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.sizeDelta = new Vector2(560f, 38f);
            GameObject trackObject = CreateRect("Slider Track", sliderRect);
            RectTransform trackRect = trackObject.GetComponent<RectTransform>();
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = new Vector2(8f, 12f);
            trackRect.offsetMax = new Vector2(-8f, -12f);
            Image track = trackObject.AddComponent<Image>();
            track.color = new Color(0.08f, 0.06f, 0.055f, 0.96f);
            slider.targetGraphic = track;

            GameObject fillAreaObject = CreateRect("Slider Fill Area", sliderRect);
            RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(8f, 12f);
            fillAreaRect.offsetMax = new Vector2(-8f, -12f);
            GameObject fillObject = CreateRect("Slider Fill", fillAreaRect);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fill = fillObject.AddComponent<Image>();
            fill.color = new Color(0.78f, 0.2f, 0.12f, 1f);
            fill.raycastTarget = false;
            slider.fillRect = fillRect;

            GameObject handleObject = CreateRect("Slider Handle", sliderRect);
            RectTransform handleRect = handleObject.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(24f, 38f);
            Image handle = handleObject.AddComponent<Image>();
            handle.color = new Color(0.83f, 0.78f, 0.65f, 1f);
            handle.raycastTarget = true;
            slider.handleRect = handleRect;
        }
        LayoutElement layout = sliderRect.GetComponent<LayoutElement>();
        if (layout == null) layout = sliderRect.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = ScaleUi(28f);
        layout.preferredWidth = ScaleUi(300f);
        if (!withHandle) slider.interactable = false;
        if (onChanged != null)
        {
            slider.onValueChanged.AddListener(onChanged);
        }

        return slider;
    }

    private void HandleStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Playing)
        {
            mainMenuVisible = false;
        }

        if (state != GameManager.GameState.Playing && radarInterfaceOpen)
            CloseRadarImmediately();

        if (state != GameManager.GameState.Playing && inventoryVisible)
        {
            inventoryVisible = false;
            if (inventoryPanel != null) inventoryPanel.SetActive(false);
        }

        RefreshPanels();
    }

    private void HandleCheckpointReached(string checkpointName)
    {
        if (pauseCheckpointText != null)
            pauseCheckpointText.text = FreePsxUiEnabled
                ? "CHECKPOINT  /  " + checkpointName
                : "CURRENT CHECKPOINT  |  " + checkpointName;
    }

    private void RefreshFlashlightBattery()
    {
        if (flashlightBatteryBar == null || flashlightBatteryCanvasGroup == null) return;
        if (cameraController == null)
        {
            cameraController = Object.FindFirstObjectByType<CameraController>();
        }

        if (cameraController == null)
        {
            flashlightBatteryCanvasGroup.alpha = 0f;
            return;
        }

        float battery = cameraController.FlashlightBatteryNormalized;
        flashlightBatteryBar.value = battery;
        bool isLow = battery <= cameraController.LowBatteryThresholdNormalized;
        if (flashlightBatteryLabel != null)
        {
            int percent = Mathf.RoundToInt(battery * 100f);
            if (percent != lastDisplayedFlashlightBatteryPercent || isLow != lastDisplayedFlashlightLow)
            {
                lastDisplayedFlashlightBatteryPercent = percent;
                lastDisplayedFlashlightLow = isLow;
                flashlightBatteryLabel.text = battery <= 0.001f
                    ? "BATTERY EMPTY"
                    : isLow ? "LOW BATTERY  " + percent + "%" : "BATTERY  " + percent + "%";
                flashlightBatteryLabel.color = isLow
                    ? new Color(0.86f, 0.44f, 0.34f, 0.95f)
                    : Color.white;
            }
        }

        if (flashlightBatteryFill != null)
            flashlightBatteryFill.color = isLow
                ? new Color(0.78f, 0.45f, 0.32f, 1f)
                : new Color(0.86f, 0.9f, 0.86f, 1f);

        float targetAlpha = 1f;
        flashlightBatteryCanvasGroup.alpha = Mathf.MoveTowards(flashlightBatteryCanvasGroup.alpha,
            targetAlpha, Time.unscaledDeltaTime * (targetAlpha > flashlightBatteryCanvasGroup.alpha ? 7f : 1.7f));
    }

    private void RefreshEmergencyFlashIndicator()
    {
        if (emergencyFlashChargesText == null) return;
        if (emergencyFlashDevice == null && playerController != null)
            emergencyFlashDevice = playerController.GetComponent<EmergencyFlashDevice>();

        int charges = emergencyFlashDevice != null ? emergencyFlashDevice.RemainingCharges : 0;
        if (charges != lastDisplayedEmergencyFlashCharges)
        {
            lastDisplayedEmergencyFlashCharges = charges;
            emergencyFlashChargesText.text = "FLASH CELL  " + charges.ToString("00");
        }

        if (Time.unscaledTime < emergencyFlashDeniedUntil)
            emergencyFlashChargesText.color = new Color(1f, 0.28f, 0.18f, 1f);
        else if (Time.unscaledTime < emergencyFlashPulseUntil)
            emergencyFlashChargesText.color = new Color(1f, 0.95f, 0.68f, 1f);
        else
            emergencyFlashChargesText.color = charges > 0
                ? new Color(0.52f, 0.82f, 1f, 0.95f)
                : new Color(0.52f, 0.43f, 0.35f, 0.72f);
    }

    private void HandleEmergencyFlashChargesChanged(int remainingCharges)
    {
        if (emergencyFlashChargesText == null) return;
        lastDisplayedEmergencyFlashCharges = -1;
        RefreshEmergencyFlashIndicator();
    }

    private void HandleEmergencyFlashActivated()
    {
        emergencyFlashPulseUntil = Time.unscaledTime + 0.2f;
        if (emergencyFlashOverlay == null) return;
        if (emergencyFlashOverlayTransition != null)
            StopCoroutine(emergencyFlashOverlayTransition);
        emergencyFlashOverlayTransition = StartCoroutine(AnimateEmergencyFlashOverlay());
    }

    private void HandleEmergencyFlashDenied()
    {
        emergencyFlashDeniedUntil = Time.unscaledTime + 0.28f;
    }

    private IEnumerator AnimateEmergencyFlashOverlay()
    {
        const float peakOpacity = 0.48f;
        const float holdDuration = 0.035f;
        const float fadeDuration = 0.38f;
        SetEmergencyFlashOverlayAlpha(peakOpacity);
        float elapsed = 0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fade = Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration);
            SetEmergencyFlashOverlayAlpha(Mathf.Lerp(peakOpacity, 0f, fade));
            yield return null;
        }

        SetEmergencyFlashOverlayAlpha(0f);
        emergencyFlashOverlayTransition = null;
    }

    private void SetEmergencyFlashOverlayAlpha(float alpha)
    {
        if (emergencyFlashOverlay == null) return;
        Color color = emergencyFlashOverlay.color;
        color.a = alpha;
        emergencyFlashOverlay.color = color;
    }

    private void RefreshObjectiveToast()
    {
        if (objectiveText == null || objectiveToastGroup == null || !objectiveText.gameObject.activeSelf) return;
        float now = Time.unscaledTime;
        float remaining = objectiveToastUntil - now;
        if (remaining <= 0f)
        {
            objectiveToastGroup.alpha = 0f;
            objectiveToastRoot.SetActive(false);
            return;
        }

        float fadeIn = Mathf.Clamp01((now - objectiveToastStartedAt) / 0.12f);
        float fadeOut = Mathf.Clamp01(remaining / 0.45f);
        objectiveToastGroup.alpha = Mathf.Min(fadeIn, fadeOut);
    }

    private void ShowTemporaryObjective(string message)
    {
        if (objectiveText == null || objectiveToastGroup == null) return;
        objectiveText.text = message;
        objectiveToastStartedAt = Time.unscaledTime;
        objectiveToastUntil = objectiveToastStartedAt + 2.6f;
        objectiveToastGroup.alpha = 0f;
        objectiveToastRoot.SetActive(true);
    }

    /// <summary>Updates the small prompt shown for the object under the player's crosshair.</summary>
    public void SetInteractionPrompt(string prompt)
    {
        if (interactionPromptText == null) return;
        interactionPromptText.text = string.IsNullOrWhiteSpace(prompt) ? string.Empty : prompt;
        RefreshInteractionPromptVisibility();
    }

    private void RefreshInteractionPromptVisibility()
    {
        if (interactionPromptText == null) return;
        bool visible = !string.IsNullOrEmpty(interactionPromptText.text) && !radarInterfaceOpen && !inventoryVisible &&
            gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing;
        if (interactionPromptRoot != null && interactionPromptRoot.activeSelf != visible)
            interactionPromptRoot.SetActive(visible);
    }

    private void RefreshPanels()
    {
        if (gameManager == null)
        {
            SetOnly(mainMenuPanel);
            return;
        }

        if (mainMenuVisible)
        {
            SetOnly(mainMenuPanel);
            return;
        }

        switch (gameManager.CurrentState)
        {
            case GameManager.GameState.Playing:
                SetOnly(hudPanel);
                break;
            case GameManager.GameState.Paused:
                SetOnly(pausePanel);
                break;
            case GameManager.GameState.Resetting:
                SetOnly(resetPanel);
                break;
            case GameManager.GameState.LevelComplete:
                SetOnly(levelCompletePanel);
                break;
            case GameManager.GameState.GameOver:
                SetOnly(gameOverPanel);
                break;
        }
    }

    private void SetOnly(GameObject visiblePanel)
    {
        if (radarInterfaceOpen && visiblePanel != radarPanel)
            CloseRadarImmediately();
        inventoryVisible = visiblePanel == inventoryPanel;
        SetUiPointerMode(visiblePanel != hudPanel && visiblePanel != resetPanel);
        if (radarPanel != null) radarPanel.SetActive(visiblePanel == radarPanel);
        if (inventoryPanel != null) inventoryPanel.SetActive(inventoryVisible);
        hudPanel.SetActive(visiblePanel == hudPanel);
        mainMenuPanel.SetActive(visiblePanel == mainMenuPanel);
        settingsPanel.SetActive(visiblePanel == settingsPanel);
        pausePanel.SetActive(visiblePanel == pausePanel);
        briefingPanel.SetActive(visiblePanel == briefingPanel);
        creditsPanel.SetActive(visiblePanel == creditsPanel);
        resetPanel.SetActive(visiblePanel == resetPanel);
        gameOverPanel.SetActive(visiblePanel == gameOverPanel);
        levelCompletePanel.SetActive(visiblePanel == levelCompletePanel);
        quitConfirmPanel.SetActive(visiblePanel == quitConfirmPanel);
        vhsOverlay?.SetGameplayVisible(visiblePanel == hudPanel || visiblePanel == resetPanel);
    }

    private void ShowMainMenu()
    {
        mainMenuVisible = true;
        if (gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing)
        {
            gameManager.SetPaused(true);
        }

        FadeToPanel(mainMenuPanel, true);
    }

    private void ContinueFromMainMenu()
    {
        if (gameManager != null && (gameManager.CurrentState == GameManager.GameState.GameOver ||
                                    gameManager.CurrentState == GameManager.GameState.LevelComplete))
        {
            skipMainMenuOnNextStart = true;
            gameManager.RestartCurrentScene();
            return;
        }

        ResumeGame();
    }

    private void ShowNewGameBriefing()
    {
        startRunAfterBriefing = true;
        briefingReturnPanel = mainMenuPanel;
        FadeToPanel(briefingPanel, true);
    }

    private void ReviewBriefing()
    {
        startRunAfterBriefing = false;
        briefingReturnPanel = pausePanel;
        FadeToPanel(briefingPanel);
    }

    private void ReturnFromBriefing()
    {
        if (briefingReturnPanel == pausePanel)
        {
            FadeToPanel(pausePanel);
            return;
        }

        mainMenuVisible = true;
        FadeToPanel(mainMenuPanel, true);
    }

    private void EnterFacility()
    {
        if (gameManager == null) return;
        StartCoroutine(FadeTransition(() =>
        {
            if (startRunAfterBriefing)
            {
                if (gameManager.CurrentState == GameManager.GameState.LevelComplete ||
                    gameManager.CurrentState == GameManager.GameState.GameOver)
                {
                    skipMainMenuOnNextStart = true;
                    gameManager.RestartCurrentScene();
                    return;
                }

                BeginNewAttempt();
            }

            mainMenuVisible = false;
            gameManager.SetPaused(false);
            SetOnly(hudPanel);
        }));
    }

    private IEnumerator FadeTransition(System.Action afterFade)
    {
        screenFadeGroup.blocksRaycasts = true;
        yield return FadeScreen(0f, 1f, 0.28f);
        afterFade?.Invoke();
        yield return new WaitForSecondsRealtime(0.12f);
        yield return FadeScreen(1f, 0f, 0.42f);
        screenFadeGroup.blocksRaycasts = false;
    }

    private IEnumerator FadeScreen(float from, float to, float duration)
    {
        float elapsed = 0f;
        screenFadeGroup.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            screenFadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        screenFadeGroup.alpha = to;
    }

    private void BeginNewAttempt()
    {
        emergencyFlashDevice?.ResetForNewRun();

        if (mazeController == null)
        {
            mazeController = Object.FindFirstObjectByType<ProceduralMazeController>();
        }

        if (mazeController == null)
        {
            GameObject controllerObject = new GameObject("Procedural Maze Controller");
            controllerObject.transform.SetParent(transform, false);
            mazeController = controllerObject.AddComponent<ProceduralMazeController>();
        }

        mazeController.OrbCountChanged -= HandleOrbCountChanged;
        mazeController.OrbCountChanged += HandleOrbCountChanged;
        lastNotifiedOrbCount = -1;
        mazeController.BeginNewRun();
    }

    private void HandleOrbCountChanged(int collected, int total)
    {
        if (lastNotifiedOrbCount < 0 || collected <= lastNotifiedOrbCount)
        {
            lastNotifiedOrbCount = collected;
            return;
        }

        lastNotifiedOrbCount = collected;
        if (total <= 0) return;
        string message = collected >= total
            ? "ALL SIGNAL ORBS FOUND  /  EXIT UNLOCKED"
            : "SIGNAL ORB FOUND  /  " + collected + " OF " + total;
        ShowTemporaryObjective(message);
    }

    /// <summary>Briefly tells the player why the exit cannot be used yet.</summary>
    public void ShowExitLocked()
    {
        if (objectiveText == null || mazeController == null) return;
        int remaining = mazeController.TotalOrbCount - mazeController.CollectedOrbCount;
        string noun = remaining == 1 ? "SIGNAL ORB REMAINS" : "SIGNAL ORBS REMAIN";
        ShowTemporaryObjective("EXIT LOCKED  /  " + remaining + " " + noun);
    }

    private void ResumeGame()
    {
        mainMenuVisible = false;
        gameManager?.SetPaused(false);
        RefreshPanels();
    }

    private void RestartLevel()
    {
        if (gameManager == null)
        {
            return;
        }

        skipMainMenuOnNextStart = true;
        gameManager.RestartCurrentScene();
    }

    private void LoadNextLevel()
    {
        if (!string.IsNullOrWhiteSpace(nextLevelSceneName))
        {
            skipMainMenuOnNextStart = true;
            SceneManager.LoadScene(nextLevelSceneName);
        }
        else
        {
            // Until another level exists, this button starts Level 01 again.
            RestartLevel();
        }
    }

    private void OpenSettings(GameObject returnPanel)
    {
        settingsReturnPanel = returnPanel;
        FadeToPanel(settingsPanel);
    }

    private void CloseSettings()
    {
        if (settingsReturnPanel == mainMenuPanel)
        {
            mainMenuVisible = true;
        }

        FadeToPanel(settingsReturnPanel != null ? settingsReturnPanel : mainMenuPanel,
            settingsReturnPanel == mainMenuPanel);
    }

    private void FadeToPanel(GameObject panel, bool showMainMenu = false)
    {
        StartCoroutine(FadeTransition(() =>
        {
            if (showMainMenu) mainMenuVisible = true;
            SetOnly(panel);
        }));
    }

    private void SetMusicVolume(float volume)
    {
        AudioManager.Instance?.SetMusicVolume(volume);
    }

    private void SetEffectsVolume(float volume)
    {
        AudioManager.Instance?.SetEffectsVolume(volume);
    }

    private void QuitGame()
    {
        if (quitConfirmPanel == null)
        {
            QuitGameNow();
            return;
        }

        quitReturnPanel = mainMenuPanel.activeSelf ? mainMenuPanel
            : pausePanel.activeSelf ? pausePanel
            : inventoryPanel.activeSelf ? inventoryPanel
            : hudPanel;
        quitWasPlaying = gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing;
        if (quitWasPlaying) gameManager.SetPaused(true);
        mainMenuVisible = quitReturnPanel == mainMenuPanel;
        SetOnly(quitConfirmPanel);
    }

    private void CancelQuit()
    {
        GameObject returnPanel = quitReturnPanel != null ? quitReturnPanel : mainMenuPanel;
        mainMenuVisible = returnPanel == mainMenuPanel;
        SetOnly(returnPanel);
        if (quitWasPlaying && gameManager != null) gameManager.SetPaused(false);
        quitWasPlaying = false;
    }

    private void QuitGameNow()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
