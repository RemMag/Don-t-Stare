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
    /// <summary>Creates the root screen-space canvas and configures its reference resolution.</summary>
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
        canvas.sortingOrder = canvasSortingOrder;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = canvasReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = canvasWidthHeightMatch;
        scaler.referencePixelsPerUnit = 100f;

        if (psxUiTheme != null && !FreePsxUiEnabled)
        {
            PixelTooltip tooltip = psxUiTheme.Make<PixelTooltip>("Tooltip", canvas.transform);
            if (tooltip != null && tooltip.label != null && tooltip.label.Text != null)
                tooltip.label.Text.fontSize = 16f;
        }
    }

    /// <summary>Ensures the scene has an EventSystem using Unity's Input System UI module.</summary>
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

    /// <summary>Creates a full-screen panel with the selected theme's background.</summary>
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

    /// <summary>Creates a themed prefab by name, falling back to a plain UI rectangle.</summary>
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

    /// <summary>Places a full-screen imported texture behind controls in a panel.</summary>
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

    /// <summary>Creates an invisible clickable region positioned over a button in imported artwork.</summary>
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
        if (action != null)
        {
            button.onClick.AddListener(action);
        }
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        return button;
    }

    /// <summary>Creates a visible button over imported artwork at the requested anchor.</summary>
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

    /// <summary>Creates text over imported artwork and positions it by normalized canvas anchors.</summary>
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

    /// <summary>Creates a positioned image for a panel that uses imported UI artwork.</summary>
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

    /// <summary>Creates a themed prefab instance or a plain rectangle for imported-art controls.</summary>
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

    /// <summary>Returns a sprite from the selected theme when that sprite is available.</summary>
    private Sprite GetThemeSprite(string prefabName)
    {
        if (FreePsxUiEnabled) return null;
        if (psxUiTheme == null || !psxUiTheme.Has(prefabName)) return null;
        Image image = psxUiTheme.Prefab(prefabName).GetComponent<Image>();
        return image != null ? image.sprite : null;
    }

    /// <summary>Finds a matching sprite in the assigned UI sprite list.</summary>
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

    /// <summary>Creates a UI GameObject with a RectTransform under the supplied parent.</summary>
    private static GameObject CreateRect(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    /// <summary>Anchors a rectangle to all four edges of its parent with zero offsets.</summary>
    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    /// <summary>Creates a menu card with a vertical layout and the requested dimensions.</summary>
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
            rect.sizeDelta = new Vector2(width, height);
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
            layout.padding = new RectOffset(Mathf.RoundToInt(34f), Mathf.RoundToInt(34f),
                Mathf.RoundToInt(30f), Mathf.RoundToInt(30f));
            layout.spacing = 10f;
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
            titleRect.anchoredPosition = new Vector2(0f, -4f);
            titleRect.sizeDelta = new Vector2(-18f, 28f);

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
                titleText.fontSize = 16f;
            }
        }
        return rect;
    }

    /// <summary>Creates a themed text label and applies its content, size, alignment, and color.</summary>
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
        text.fontSize = Mathf.Max(12f, fontSize);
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
        layout.preferredHeight = preferredHeight;
        layout.flexibleWidth = 1f;
        return text;
    }

    /// <summary>Creates a themed button and connects its click event to the requested action.</summary>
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
        layout.preferredHeight = 58f;
        buttonRect.gameObject.AddComponent<TooltipArea>().text = "Select: " + label;

        return button;
    }

    /// <summary>Creates a styled button for a screen that uses imported FREEPSXUI artwork.</summary>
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



}
