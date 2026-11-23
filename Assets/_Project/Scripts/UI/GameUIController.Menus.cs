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

public sealed partial class GameUIController
{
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


}
