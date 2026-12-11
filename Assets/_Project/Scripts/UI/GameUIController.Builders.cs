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
    /// <summary>Creates the canvas and builds each menu, HUD, inventory, and overlay panel.</summary>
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
        BuildMessagePanel(resetPanel.transform, "YOU WERE CAUGHT", "RELOCATING TO A NEW AREA...");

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

    /// <summary>Sets up the low-resolution camera output and attaches the retro presentation overlays.</summary>
    private void BuildRetroPresentation()
    {
        cameraController = Object.FindFirstObjectByType<CameraController>();
        Camera gameplayCamera = cameraController != null ? cameraController.GetComponent<Camera>() : null;
        if (gameplayCamera == null) return;

        if (gameplayCamera.GetComponent<PlayerInteraction>() == null)
        {
            gameplayCamera.gameObject.AddComponent<PlayerInteraction>();
        }

        // A 480x270 scene image keeps the PS1-era resolution. Bilinear scaling
        // smooths hard checker edges; Canvas text stays at full resolution.
        int width = 480;
        int height = 270;
        retroTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "Retro First Person View",
            filterMode = FilterMode.Bilinear,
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
            vignetteOverlay != null)
        {
            vhsOverlay = GetComponent<VhsOverlayController>();
            if (vhsOverlay == null) vhsOverlay = gameObject.AddComponent<VhsOverlayController>();
            vhsOverlay.Build(canvas.transform, recordingHudFrames, recordingHudFramesPerSecond,
                scanlinesOverlay, vignetteOverlay, retroTexture, vhsOverlaySettings);
        }
        else
        {
            Debug.LogWarning("The VHS overlay textures are not assigned. Use Tools > Don't Stare! > Configure VHS Overlays and VNTG CRT.", this);
        }
    }

    /// <summary>Builds the inventory panel using the selected UI theme or the imported art.</summary>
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
        if (objectiveLayout != null) objectiveLayout.preferredHeight = 160f;
        LayoutElement equipmentLayout = equipmentDetail.GetComponent<LayoutElement>();
        if (equipmentLayout != null) equipmentLayout.preferredHeight = 160f;
        inventoryOrbValue = CreateInventoryRow(objectiveDetail, "SIGNAL ORB", GetThemeSprite("Marks/item"),
            "Progress toward unlocking the exit", "0 / 0");
        inventoryFlashlightValue = CreateInventoryRow(equipmentDetail, "FLASHLIGHT", FindUiSprite("flashlight", true),
            "Illuminates dark areas; battery-powered", "100%");
        CreateButton(card, "CLOSE  [ I ]", CloseInventory);
    }

    /// <summary>Builds a readable inventory card without duplicating labels from screen artwork.</summary>
    private void BuildFreePsxInventory(Transform panel)
    {
        RectTransform card = CreateCard(panel, 820f, 800f);
        CreateLabel(card, "FIELD INVENTORY", 36f, 62f);
        CreateLabel(card, "MISSION STATUS  /  EQUIPMENT", 16f, 34f,
            color: new Color(0.59f, 0.66f, 0.63f));
        CreateThemeDivider(card);
        inventoryOrbValue = CreateInventoryRow(card, "SIGNAL ORB", GetThemeSprite("Marks/item"),
            "Progress toward unlocking the exit", "0 / 0");
        inventoryFlashlightValue = CreateInventoryRow(card, "FLASHLIGHT", FindUiSprite("flashlight", true),
            "Illuminates dark areas; battery-powered", "100%");
        inventoryCheckpointValue = CreateLabel(card, "LAST CHECKPOINT  /  " +
            (gameManager != null ? gameManager.CurrentCheckpointName : "STARTING AREA"),
            18f, 46f, TextAlignmentOptions.Left, new Color(0.82f, 0.76f, 0.64f, 1f));
        CreateButton(card, "SETTINGS", () => OpenSettings(inventoryPanel));
        CreateButton(card, "RESTART LEVEL", RestartLevel);
        CreateButton(card, "RETURN TO GAME", CloseInventory);
        lastInventoryCheckpointName = null;
    }

    /// <summary>Creates one content page per tab and returns the page transforms in tab order.</summary>
    private RectTransform[] CreateThemeTabs(Transform parent, params string[] labels)
    {
        if (FreePsxUiEnabled)
        {
            RectTransform[] freePages = new RectTransform[labels.Length];
            Button[] tabButtons = new Button[labels.Length];
            TMP_Text[] tabLabels = new TMP_Text[labels.Length];
            RectTransform freeTabsRect = CreateRect("FREEPSX Tabs", parent).GetComponent<RectTransform>();
            LayoutElement freeTabsLayout = freeTabsRect.gameObject.AddComponent<LayoutElement>();
            freeTabsLayout.preferredHeight = 640f;
            freeTabsLayout.flexibleHeight = 1f;
            VerticalLayoutGroup freeTabsGroup = freeTabsRect.gameObject.AddComponent<VerticalLayoutGroup>();
            freeTabsGroup.spacing = 8f;
            freeTabsGroup.childControlWidth = true;
            freeTabsGroup.childControlHeight = true;
            freeTabsGroup.childForceExpandWidth = true;
            freeTabsGroup.childForceExpandHeight = false;

            RectTransform freeBar = CreateRect("Tab Buttons", freeTabsRect).GetComponent<RectTransform>();
            LayoutElement freeBarLayout = freeBar.gameObject.AddComponent<LayoutElement>();
            freeBarLayout.minHeight = 48f;
            freeBarLayout.preferredHeight = 48f;
            freeBarLayout.flexibleHeight = 0f;
            HorizontalLayoutGroup barGroup = freeBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barGroup.spacing = 8f;
            barGroup.childControlWidth = true;
            barGroup.childControlHeight = true;
            barGroup.childForceExpandWidth = true;
            barGroup.childForceExpandHeight = true;

            RectTransform pageHost = CreateRect("Tab Pages", freeTabsRect).GetComponent<RectTransform>();
            LayoutElement pageHostLayout = pageHost.gameObject.AddComponent<LayoutElement>();
            pageHostLayout.minHeight = 0f;
            pageHostLayout.flexibleHeight = 1f;

            for (int i = 0; i < labels.Length; i++)
            {
                freePages[i] = CreateRect(labels[i] + " Page", pageHost).GetComponent<RectTransform>();
                StretchToParent(freePages[i]);
                freePages[i].gameObject.SetActive(i == 0);
                VerticalLayoutGroup pageLayout = freePages[i].gameObject.AddComponent<VerticalLayoutGroup>();
                pageLayout.padding = new RectOffset(8, 8, 8, 8);
                pageLayout.spacing = 8f;
                pageLayout.childAlignment = TextAnchor.MiddleCenter;
                pageLayout.childControlWidth = true;
                pageLayout.childControlHeight = true;
                pageLayout.childForceExpandWidth = true;
                pageLayout.childForceExpandHeight = false;
            }

            void SelectPage(int selectedIndex)
            {
                for (int pageIndex = 0; pageIndex < freePages.Length; pageIndex++)
                {
                    freePages[pageIndex].gameObject.SetActive(pageIndex == selectedIndex);
                    tabLabels[pageIndex].text = (pageIndex == selectedIndex ? ">> " : "  ") + labels[pageIndex];
                }
            }

            for (int i = 0; i < labels.Length; i++)
            {
                int tabIndex = i;
                tabButtons[i] = CreateFreePsxButton(freeBar, labels[i], () => SelectPage(tabIndex));
                LayoutElement buttonLayout = tabButtons[i].GetComponent<LayoutElement>();
                buttonLayout.preferredWidth = 0f;
                buttonLayout.flexibleWidth = 1f;
                buttonLayout.minHeight = 48f;
                buttonLayout.preferredHeight = 48f;
                buttonLayout.flexibleHeight = 0f;
                tabLabels[i] = tabButtons[i].GetComponentInChildren<TMP_Text>(true);
            }

            SelectPage(0);
            return freePages;
        }

        RectTransform tabsRect = MakeThemeRect("Tabs", parent);
        tabsRect.name = "PSX Tabs";
        LayoutElement tabsLayout = tabsRect.GetComponent<LayoutElement>();
        if (tabsLayout == null) tabsLayout = tabsRect.gameObject.AddComponent<LayoutElement>();
        tabsLayout.preferredHeight = 640f;
        tabsLayout.flexibleHeight = 1f;

        VerticalLayoutGroup tabsGroup = tabsRect.GetComponent<VerticalLayoutGroup>();
        if (tabsGroup != null)
        {
            tabsGroup.spacing = 6f;
            tabsGroup.childControlHeight = true;
            tabsGroup.childForceExpandHeight = false;
        }

        Transform bar = tabsRect.Find("Bar");
        Transform pages = tabsRect.Find("Pages");
        if (bar == null || pages == null)
            return new[] { tabsRect, tabsRect };

        LayoutElement barLayout = bar.GetComponent<LayoutElement>();
        if (barLayout == null) barLayout = bar.gameObject.AddComponent<LayoutElement>();
        barLayout.preferredHeight = 44f;
        barLayout.flexibleHeight = 0f;
        HorizontalLayoutGroup themedBarGroup = bar.GetComponent<HorizontalLayoutGroup>();
        if (themedBarGroup != null)
        {
            themedBarGroup.childControlHeight = false;
            themedBarGroup.childForceExpandHeight = true;
        }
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
            LayoutElement tabLayout = bar.GetChild(i).GetComponent<LayoutElement>();
            if (tabLayout == null) tabLayout = bar.GetChild(i).gameObject.AddComponent<LayoutElement>();
            tabLayout.minHeight = 44f;
            tabLayout.preferredHeight = 44f;
            tabLayout.flexibleHeight = 0f;
            tabLayout.flexibleWidth = 1f;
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
            pageLayout.padding = new RectOffset(Mathf.RoundToInt(8f), Mathf.RoundToInt(8f),
                Mathf.RoundToInt(8f), Mathf.RoundToInt(8f));
            pageLayout.spacing = 8f;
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

    /// <summary>Creates a themed inventory row with an icon, item name, and current value.</summary>
    private TMP_Text CreateInventoryRow(Transform parent, string itemName, Sprite icon,
        string detail, string value)
    {
        GameObject row = CreateRect(itemName + " Inventory Row", parent);
        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.preferredHeight = 100f;
        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
        rowGroup.spacing = 14f;
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        RectTransform slot = MakeThemeRect(itemName == "FLASHLIGHT" ? "ItemSlotEquipped" : "ItemSlotSelected", row.transform);
        slot.name = itemName + " Item Slot";
        LayoutElement slotLayout = slot.GetComponent<LayoutElement>();
        if (slotLayout == null) slotLayout = slot.gameObject.AddComponent<LayoutElement>();
        slotLayout.ignoreLayout = false;
        slotLayout.preferredWidth = 90f;
        slotLayout.preferredHeight = 90f;
        slot.sizeDelta = new Vector2(90f, 90f);

        GameObject iconObject = CreateRect("Item Icon", slot);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(12f, 12f);
        iconRect.offsetMax = new Vector2(-12f, -12f);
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
        textColumnLayout.preferredWidth = 330f;
        textColumnLayout.preferredHeight = 86f;
        VerticalLayoutGroup textLayout = textColumn.AddComponent<VerticalLayoutGroup>();
        textLayout.childAlignment = TextAnchor.MiddleLeft;
        textLayout.spacing = 3f;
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
            countLayout.preferredWidth = 185f;
            countLayout.flexibleWidth = 0f;
        }
        return count;
    }

    /// <summary>Adds the theme's standard visual divider to a menu panel.</summary>
    private void CreateThemeDivider(Transform parent)
    {
        RectTransform divider = MakeThemeRect("Separator", parent);
        divider.name = "PSX UI Divider";
        LayoutElement layout = divider.GetComponent<LayoutElement>();
        if (layout == null) layout = divider.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 8f;
    }

}
