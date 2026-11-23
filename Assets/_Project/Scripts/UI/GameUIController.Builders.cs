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

}
