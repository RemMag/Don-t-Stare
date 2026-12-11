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
    /// <summary>Builds the main menu using the imported artwork or the selected UI theme.</summary>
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
            Button loadGameUnavailable = CreateFreePsxHotspot(art, "LOAD GAME", new Vector2(0.31f, 0.445f),
                new Vector2(0.44f, 0.075f), null);
            loadGameUnavailable.interactable = false;
            CreateFreePsxAnchoredLabel(art, "No Save Data Label", "NO SAVE DATA",
                new Vector2(0.59f, 0.445f), new Vector2(300f, 38f), 15f,
                TextAlignmentOptions.Center, new Color(0.7f, 0.4f, 0.33f, 0.92f));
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

    /// <summary>Builds audio, display, and camcorder controls for the settings menu.</summary>
    private void BuildSettings(Transform panel)
    {
        RectTransform card = CreateCard(panel, 0f, 0f, true);
        CreateLabel(card, "FACILITY OPTIONS", 46f, 72f);
        CreateThemeDivider(card);
        RectTransform[] pages = CreateThemeTabs(card, "AUDIO", "DISPLAY", "CAMERA");

        musicSlider = CreateOptionSlider(pages[0], "MUSIC VOLUME",
            "Background music loudness.", 0.35f, SetMusicVolume);
        effectsSlider = CreateOptionSlider(pages[0], "SOUND EFFECTS",
            "Monster, interaction, and environment sounds.", 0.8f, SetEffectsVolume);
        mouseSensitivitySlider = CreateOptionSlider(pages[0], "LOOK SENSITIVITY",
            "How quickly the camera turns when you move the mouse.",
            PlayerPrefs.GetFloat(CameraController.MouseSensitivityPreferenceKey, 0.22f),
            SetMouseSensitivity);

        CreateLabel(pages[1], "SCREEN EFFECTS", 28f, 38f, TextAlignmentOptions.Left);
        scanlineToggle = CreateThemeToggle(pages[1], "CRT SCANLINES",
            PlayerPrefs.GetInt(VhsOverlayController.ScanlinesPreferenceKey, 1) == 1,
            false, null, SetScanlinesEnabled);
        staticEnabledToggle = CreateThemeToggle(pages[1], "PIXEL STATIC",
            GetStaticEnabledPreference(), false, null, SetStaticEffectsEnabled);
        float savedStaticIntensity = GetStaticIntensityPreference();
        staticIntensitySlider = CreateOptionSlider(pages[1], "VHS STATIC AMOUNT",
            "Controls visible snow and signal noise on the camcorder image.",
            savedStaticIntensity, SetStaticIntensity, out staticIntensityLabel,
            MaximumStaticIntensity);
        staticIntensitySlider.maxValue = MaximumStaticIntensity;
        cameraShakeToggle = CreateThemeToggle(pages[1], "CAMERA SHAKE",
            PlayerPrefs.GetInt(CameraController.CameraShakePreferenceKey, 1) == 1,
            false, null, SetCameraShakeEnabled);

        CreateLabel(pages[2], "CAMCORDER NIGHT VISION  /  HOLD RIGHT MOUSE", 28f, 42f,
            TextAlignmentOptions.Left);
        CreateOptionSlider(pages[2], "NIGHT VISION GAIN",
            "Brightens dark scene details. Higher values also brighten highlights.",
            PlayerPrefs.GetFloat(VhsOverlayController.NightVisionIntensityPreferenceKey, 0.72f),
            SetNightVisionIntensity);
        CreateOptionSlider(pages[2], "CAMERA GRAIN",
            "Adds moving electronic noise to the night-vision image.",
            PlayerPrefs.GetFloat(VhsOverlayController.NightVisionGrainPreferenceKey, 0.38f),
            SetNightVisionGrain);
        CreateOptionSlider(pages[2], "THREAT INTERFERENCE",
            "Sets how much nearby monsters distort the camera image.",
            PlayerPrefs.GetFloat(VhsOverlayController.NightVisionInterferencePreferenceKey, 0.55f),
            SetNightVisionInterference);
        CreateThemeToggle(pages[2], "PROXIMITY FLICKER",
            PlayerPrefs.GetInt(VhsOverlayController.NightVisionFlickerPreferenceKey, 1) == 1,
            false, null, SetNightVisionFlicker);
        CreateLabel(pages[2], "PHOSPHOR SHADE", 24f, 34f, TextAlignmentOptions.Left);
        int tintPreset = vhsOverlay != null
            ? vhsOverlay.NightVisionTintPreset
            : PlayerPrefs.GetInt(VhsOverlayController.NightVisionTintPreferenceKey, 0);
        nightVisionTintButton = CreateButton(pages[2], GetNightVisionTintLabel(tintPreset),
            CycleNightVisionTintPreset);
        if (FreePsxUiEnabled)
        {
            int savedMode = PlayerPrefs.GetInt(FullscreenPreference, 1);
            fullscreenModeButton = CreateButton(pages[1],
                savedMode == 1 ? "FULLSCREEN  ON" : "FULLSCREEN  OFF", ToggleFullscreenMode);
        }
        else
        {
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
                dropdownLayout.preferredHeight = 48f;
            }
        }
        CreateButton(card, "BACK", CloseSettings);
    }

    private Slider CreateOptionSlider(Transform parent, string title, string description,
        float initialValue, UnityEngine.Events.UnityAction<float> onChanged)
    {
        return CreateOptionSlider(parent, title, description, initialValue, onChanged, out _, 1f);
    }

    private Slider CreateOptionSlider(Transform parent, string title, string description,
        float initialValue, UnityEngine.Events.UnityAction<float> onChanged, out TMP_Text valueText,
        float maximumValue = 1f)
    {
        maximumValue = Mathf.Max(0.001f, maximumValue);
        GameObject row = CreateRect(title + " Option Row", parent);
        Image rowBackground = row.AddComponent<Image>();
        rowBackground.color = new Color(0.025f, 0.02f, 0.018f, 0.78f);
        rowBackground.raycastTarget = false;

        LayoutElement rowElement = row.AddComponent<LayoutElement>();
        // Keep the heading and its explanation on separate, readable lines above the slider.
        rowElement.preferredHeight = 146f;
        rowElement.flexibleWidth = 1f;

        VerticalLayoutGroup rowLayout = row.AddComponent<VerticalLayoutGroup>();
        rowLayout.padding = new RectOffset(16, 16, 8, 8);
        rowLayout.spacing = 3f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = false;

        GameObject heading = CreateRect("Option Heading", row.transform);
        LayoutElement headingElement = heading.AddComponent<LayoutElement>();
        headingElement.preferredHeight = 38f;
        HorizontalLayoutGroup headingLayout = heading.AddComponent<HorizontalLayoutGroup>();
        headingLayout.spacing = 12f;
        headingLayout.childAlignment = TextAnchor.MiddleCenter;
        headingLayout.childControlWidth = true;
        headingLayout.childControlHeight = true;
        headingLayout.childForceExpandWidth = false;
        headingLayout.childForceExpandHeight = true;

        CreateLabel(heading.transform, title, 28f, 38f, TextAlignmentOptions.Left);
        TMP_Text sliderValueText = CreateLabel(heading.transform,
            Mathf.RoundToInt(Mathf.Clamp01(initialValue / maximumValue) * 100f) + "%",
            26f, 38f, TextAlignmentOptions.Right, new Color(1f, 0.78f, 0.35f, 1f));
        valueText = sliderValueText;
        LayoutElement valueLayout = sliderValueText.GetComponent<LayoutElement>();
        valueLayout.preferredWidth = 110f;
        valueLayout.flexibleWidth = 0f;

        CreateLabel(row.transform, description, 20f, 32f, TextAlignmentOptions.Left,
            new Color(0.76f, 0.77f, 0.71f, 1f));

        Slider slider = CreateSlider(row.transform, initialValue,
            value =>
            {
                sliderValueText.text = Mathf.RoundToInt(Mathf.Clamp01(value / maximumValue) * 100f) + "%";
                onChanged?.Invoke(value);
            }, true);
        return slider;
    }

    private string GetNightVisionTintLabel(int preset)
    {
        switch (Mathf.Clamp(preset, 0, 2))
        {
            case 1: return "PHOSPHOR SHADE  /  DEEP GREEN";
            case 2: return "PHOSPHOR SHADE  /  PALE MINT";
            default: return "PHOSPHOR SHADE  /  CLASSIC GREEN";
        }
    }

    private void CycleNightVisionTintPreset()
    {
        int currentPreset = vhsOverlay != null
            ? vhsOverlay.NightVisionTintPreset
            : PlayerPrefs.GetInt(VhsOverlayController.NightVisionTintPreferenceKey, 0);
        int nextPreset = (currentPreset + 1) % 3;
        SetNightVisionTintPreset(nextPreset);
        TMP_Text label = nightVisionTintButton != null
            ? nightVisionTintButton.GetComponentInChildren<TMP_Text>(true)
            : null;
        if (label != null)
            label.text = GetNightVisionTintLabel(nextPreset);
    }

    /// <summary>Creates a themed checkbox or radio control and connects its value-change callback.</summary>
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
        layout.preferredHeight = 36f;
        return toggle;
    }

    /// <summary>Saves the scanline preference and applies it to the VHS overlay.</summary>
    private void SetScanlinesEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(VhsOverlayController.ScanlinesPreferenceKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (vhsOverlay != null) vhsOverlay.SetScanlinesEnabled(enabled);
    }

    private bool GetStaticEnabledPreference()
    {
        return PlayerPrefs.GetInt(VhsOverlayController.StaticEnabledPreferenceKey, 1) == 1;
    }

    private void SetStaticEffectsEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(VhsOverlayController.StaticEnabledPreferenceKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        vhsOverlay?.SetStaticEnabled(enabled, false);
    }

    /// <summary>Reads and clamps the saved VHS static intensity preference.</summary>
    private float GetStaticIntensityPreference()
    {
        float defaultValue = DefaultStaticIntensity;
        float maximumValue = MaximumStaticIntensity;
        return Mathf.Clamp(
            PlayerPrefs.GetFloat(VhsOverlayController.StaticIntensityPreferenceKey, defaultValue),
            0f,
            maximumValue);
    }

    /// <summary>Saves the VHS static intensity and updates the active overlay.</summary>
    private void SetStaticIntensity(float intensity)
    {
        float maximumValue = MaximumStaticIntensity;
        intensity = Mathf.Clamp(intensity, 0f, maximumValue);
        PlayerPrefs.SetFloat(VhsOverlayController.StaticIntensityPreferenceKey, intensity);
        PlayerPrefs.Save();
        if (vhsOverlay != null) vhsOverlay.SetStaticIntensity(intensity);
        UpdateStaticIntensityLabel(intensity);
    }

    private void UpdateStaticIntensityLabel(float intensity)
    {
        if (staticIntensityLabel == null) return;
        float maximumValue = Mathf.Max(0.001f, MaximumStaticIntensity);
        int percentage = Mathf.RoundToInt(Mathf.Clamp01(intensity / maximumValue) * 100f);
        staticIntensityLabel.text = percentage + "%";
    }

    /// <summary>Applies the normalized mouse sensitivity setting to the first-person camera.</summary>
    private void SetMouseSensitivity(float sensitivity)
    {
        cameraController?.SetMouseSensitivityNormalized(sensitivity);
    }

    /// <summary>Applies and saves the camera shake preference.</summary>
    private void SetCameraShakeEnabled(bool enabled)
    {
        cameraController?.SetCameraShakeEnabled(enabled);
    }

    private void SetNightVisionIntensity(float value)
    {
        vhsOverlay?.SetNightVisionIntensity(value);
    }

    private void SetNightVisionGrain(float value)
    {
        vhsOverlay?.SetNightVisionGrain(value);
    }

    private void SetNightVisionInterference(float value)
    {
        vhsOverlay?.SetNightVisionInterference(value);
    }

    private void SetNightVisionFlicker(bool enabled)
    {
        vhsOverlay?.SetNightVisionFlicker(enabled);
    }

    private void SetNightVisionTintPreset(int preset)
    {
        vhsOverlay?.SetNightVisionTintPreset(preset);
    }

    /// <summary>Applies and saves windowed or fullscreen display mode.</summary>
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

    /// <summary>Switches between the saved fullscreen and windowed display modes.</summary>
    private void ToggleFullscreenMode()
    {
        int nextMode = PlayerPrefs.GetInt(FullscreenPreference, 1) == 1 ? 0 : 1;
        SetFullscreenMode(nextMode);
    }

    /// <summary>Builds pause controls for resuming, inventory, settings, restart, and exit.</summary>
    private void BuildPauseMenu(Transform panel)
    {
        // The imported pause artwork has menu words baked into the texture.
        // Build the functional menu by itself so a second set of controls never
        // overlaps those baked-in labels.
        RectTransform card = CreateCard(panel, 720f, 820f);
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
        else
        {
            checkpointSlot.gameObject.SetActive(false);
            pauseCheckpointText = CreateLabel(card, "CURRENT CHECKPOINT  |  " +
                (gameManager != null ? gameManager.CurrentCheckpointName : "Starting Area"),
                18f, 52f);
        }
        LayoutElement checkpointLayout = checkpointSlot.GetComponent<LayoutElement>();
        if (checkpointLayout == null) checkpointLayout = checkpointSlot.gameObject.AddComponent<LayoutElement>();
        checkpointLayout.preferredHeight = 52f;
        checkpointLayout.preferredWidth = 520f;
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

    /// <summary>Gives each button in a menu card the same centered width.</summary>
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
            buttonLayout.preferredWidth = width;
            buttonLayout.flexibleWidth = 0f;
        }
    }

    /// <summary>Builds the survival briefing and lists the controls and gameplay advice.</summary>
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
        documentLayout.preferredHeight = 116f;
        TMP_Text noticeText = CreateLabel(document,
            "COLLECT ALL 6 SIGNAL ORBS TO UNLOCK THE EXIT. REACH THE MARKED DOOR TO ESCAPE.",
            20f, 108f, color: new Color(0.84f, 0.86f, 0.8f));
        noticeText.textWrappingMode = TextWrappingModes.Normal;
        CreateScrollDocument(card,
            "CONTROLS\nWASD Move  |  Mouse Look\nF Flashlight  |  Q Radar  |  E Interact  |  I Inventory\n" +
            "Hold RMB Night Vision  |  Shift Sprint  |  C Crouch  |  Esc Pause\n\nTHREAT RULES\n" +
            "Medusa: Never look at her.\nShy Ghost: Look away quickly.\n" +
            "Attention Seeker: Keep looking until it moves aside.\n" +
            "Weeping Angel: Look at it to stop it moving.", 270f);
        CreateLabel(card,
            "RUNNING MAKES NOISE. CROUCH TO MOVE QUIETLY.",
            18f, 54f, color: new Color(0.82f, 0.43f, 0.32f));
        difficultyButton = CreateButton(card, "DIFFICULTY  /  MEDIUM", CycleDifficulty);
        difficultyLabel = difficultyButton.GetComponentInChildren<TMP_Text>(true);
        RefreshDifficultyLabel();
        CreateButton(card, "ENTER THE FACILITY", EnterFacility);
        CreateButton(card, "BACK", ReturnFromBriefing);
    }

    /// <summary>Places the survival briefing text and buttons over imported briefing artwork.</summary>
    private void BuildFreePsxBriefing(Transform panel)
    {
        RectTransform art = CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform document = CreateFreePsxRect("Window", art);
        document.name = "Survival Notice Surface";
        document.anchorMin = new Vector2(0.08f, 0.035f);
        document.anchorMax = new Vector2(0.92f, 0.965f);
        document.offsetMin = Vector2.zero;
        document.offsetMax = Vector2.zero;
        Image documentImage = document.GetComponent<Image>();
        if (documentImage != null)
            documentImage.color = new Color(0.025f, 0.018f, 0.016f, 0.9f);
        Outline border = document.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(0.56f, 0.35f, 0.23f, 1f);
        border.effectDistance = new Vector2(2f, 2f);

        CreateFreePsxAnchoredLabel(art, "Survival Notice Title", "SURVIVAL NOTICE",
            new Vector2(0.5f, 0.9f), new Vector2(1180f, 66f), 42f,
            TextAlignmentOptions.Center, new Color(0.87f, 0.84f, 0.75f, 1f));

        TMP_Text objective = CreateFreePsxAnchoredLabel(art, "Survival Notice Objective",
            "COLLECT ALL 6 SIGNAL ORBS TO UNLOCK THE EXIT.\nREACH THE MARKED DOOR TO ESCAPE.",
            new Vector2(0.5f, 0.79f), new Vector2(1220f, 74f), 22f,
            TextAlignmentOptions.Center, new Color(0.91f, 0.89f, 0.79f, 1f));
        objective.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text controls = CreateFreePsxAnchoredLabel(art, "Survival Notice Controls",
            "CONTROLS\nWASD Move  |  Mouse Look\nF Flashlight  |  Hold RMB Night Vision\n" +
            "Q Radar  |  E Interact  |  I Inventory\nShift Sprint  |  C Crouch  |  Esc Pause",
            new Vector2(0.5f, 0.63f), new Vector2(1280f, 128f), 20f,
            TextAlignmentOptions.Center, new Color(0.9f, 0.89f, 0.82f, 1f));
        controls.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text threatRules = CreateFreePsxAnchoredLabel(art, "Survival Notice Threat Rules",
            "THREAT RULES\nMEDUSA: Never look at her.  |  SHY GHOST: Look away quickly.\n" +
            "ATTENTION SEEKER: Keep looking until it moves aside.\n" +
            "WEEPING ANGEL: Look at it to stop it moving.",
            new Vector2(0.5f, 0.43f), new Vector2(1320f, 170f), 19f,
            TextAlignmentOptions.Center, new Color(0.92f, 0.78f, 0.62f, 1f));
        threatRules.textWrappingMode = TextWrappingModes.Normal;

        CreateFreePsxAnchoredLabel(art, "Survival Notice Warning",
            "RUNNING MAKES NOISE. CROUCH TO MOVE QUIETLY.",
            new Vector2(0.5f, 0.285f), new Vector2(1220f, 42f), 19f,
            TextAlignmentOptions.Center, new Color(0.94f, 0.46f, 0.32f, 1f));

        difficultyButton = CreateFreePsxActionButton(art, "DIFFICULTY  /  MEDIUM",
            new Vector2(0.5f, 0.22f), new Vector2(500f, 48f), CycleDifficulty);
        difficultyLabel = difficultyButton.GetComponentInChildren<TMP_Text>(true);
        RefreshDifficultyLabel();
        CreateFreePsxActionButton(art, "ENTER THE FACILITY", new Vector2(0.5f, 0.155f),
            new Vector2(500f, 58f), EnterFacility);
        CreateFreePsxActionButton(art, "BACK", new Vector2(0.5f, 0.075f),
            new Vector2(280f, 48f), ReturnFromBriefing);
    }

    /// <summary>Creates a scrollable document, or a plain text block when imported art is active.</summary>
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
        scrollLayout.preferredHeight = height;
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
        TMP_Text instructions = CreateLabel(content, text, 18f, height, TextAlignmentOptions.Left,
            new Color(0.88f, 0.88f, 0.82f));
        instructions.textWrappingMode = TextWrappingModes.Normal;
    }

    /// <summary>Builds the credits panel and its return button.</summary>
    private void BuildCredits(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 500f);
        CreateLabel(card, "FIELD RECORD", 40f, 72f, prefabOverride: "Ink");
        RectTransform document = MakeThemeRect("DocumentPanel", card);
        LayoutElement documentLayout = document.GetComponent<LayoutElement>();
        if (documentLayout != null) documentLayout.preferredHeight = 230f;
        CreateScrollDocument(document,
            "DON'T STARE!\n\nA procedural survival horror game.\nBuilt with Unity 6 using industrial, creature, audio, and FREEPSXUI asset packs.",
            200f);
        CreateButton(card, "BACK", () => FadeToPanel(mainMenuPanel, true));
    }

    /// <summary>Builds a reusable message panel with a heading and body text.</summary>
    private void BuildMessagePanel(Transform panel, string heading, string message)
    {
        RectTransform card = CreateCard(panel, 600f, 250f);
        CreateLabel(card, heading, 38f, 70f);
        RectTransform dialogue = MakeThemeRect("DialoguePanel", card);
        LayoutElement dialogueLayout = dialogue.GetComponent<LayoutElement>();
        if (dialogueLayout != null) dialogueLayout.preferredHeight = 72f;
        CreateLabel(dialogue, message, 19f, 60f, color: new Color(0.72f, 0.76f, 0.72f));
    }

    /// <summary>Builds the game-over message and retry or main-menu buttons.</summary>
    private void BuildGameOver(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 460f);
        CreateLabel(card, "GAME OVER", 48f, 90f);
        CreateLabel(card, "The maze has claimed you.", 22f, 60f, color: new Color(0.68f, 0.76f, 0.74f));
        CreateButton(card, "RETRY", RestartLevel);
        CreateButton(card, "MAIN MENU", ShowMainMenu);
    }

    /// <summary>Builds the completion message and next-level or main-menu buttons.</summary>
    private void BuildLevelComplete(Transform panel)
    {
        if (FreePsxUiEnabled) CreateFreePsxBackdrop(panel, freePsxTextBlock);
        RectTransform card = CreateCard(panel, 620f, 470f);
        CreateLabel(card, "LEVEL COMPLETE", 42f, 90f);
        CreateLabel(card, "You made it out. Keep moving.", 22f, 60f, color: new Color(0.68f, 0.76f, 0.74f));
        CreateButton(card, "NEXT LEVEL", LoadNextLevel);
        CreateButton(card, "MAIN MENU", ShowMainMenu);
    }

    /// <summary>Builds the confirmation controls used before quitting the game.</summary>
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
