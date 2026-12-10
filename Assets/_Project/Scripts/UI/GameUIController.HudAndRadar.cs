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
    private int lastDisplayedRadarRange = -1;

    /// <summary>Builds the in-game HUD, including battery, objective, interaction, and flash indicators.</summary>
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

        runTimerText = CreateHudText("Run Timer", hud, "TIME  00:00", 20f, "Hint");
        SetHudRect(runTimerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -26f), new Vector2(320f, 36f), TextAlignmentOptions.Center);
        runTimerText.color = new Color(0.9f, 0.88f, 0.78f, 0.95f);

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

    /// <summary>Creates the radar display, grid, player marker, sweep, status labels, and static bands.</summary>
    private void BuildRadarHud(Transform panel)
    {
        radarDisplayRect = CreateRect("Circular Radar Display", panel).GetComponent<RectTransform>();
        radarDisplayRect.anchorMin = radarDisplayRect.anchorMax = radarDisplayRect.pivot = new Vector2(0.5f, 0.5f);
        radarDisplayRect.anchoredPosition = Vector2.zero;
        radarDisplayRect.sizeDelta = new Vector2(radarDisplaySize, radarDisplaySize);
        radarEffectGroup = radarDisplayRect.gameObject.AddComponent<CanvasGroup>();

        radarDiskTexture = CreateRadarDiskTexture(radarTextureSize);
        radarFadeTexture = CreateRadarFadeTexture(Mathf.Max(32, radarTextureSize / 2));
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
        float radarCellSize = (radarDisplaySize - (RadarGridSize - 1) * radarGridSpacing) / RadarGridSize;
        grid.cellSize = new Vector2(radarCellSize, radarCellSize);
        grid.spacing = new Vector2(radarGridSpacing, radarGridSpacing);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.startCorner = GridLayoutGroup.Corner.LowerLeft;
        radarTiles = new Image[RadarGridSize, RadarGridSize];
        radarWallEdges = new Image[RadarGridSize, RadarGridSize, 4];
        for (int z = 0; z < RadarGridSize; z++)
        {
            for (int x = 0; x < RadarGridSize; x++)
            {
                GameObject tile = CreateRect("Radar Terrain Cell", tiles.transform);
                Image image = tile.AddComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = false;
                radarTiles[x, z] = image;

                radarWallEdges[x, z, 0] = CreateRadarWallEdge(tile.transform, "North Wall",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3f));
                radarWallEdges[x, z, 1] = CreateRadarWallEdge(tile.transform, "East Wall",
                    new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(3f, 0f));
                radarWallEdges[x, z, 2] = CreateRadarWallEdge(tile.transform, "South Wall",
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f));
                radarWallEdges[x, z, 3] = CreateRadarWallEdge(tile.transform, "West Wall",
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3f, 0f));
            }
        }

        radarContactRoot = CreateRect("Radar Returns", radarDisplayRect).GetComponent<RectTransform>();
        StretchToParent(radarContactRoot);
        radarFacingConeTexture = CreateRadarFacingConeTexture(128);
        GameObject coneObject = CreateRect("Player Facing Cone", radarContactRoot);
        radarFacingCone = coneObject.GetComponent<RectTransform>();
        radarFacingCone.anchorMin = radarFacingCone.anchorMax = new Vector2(0.5f, 0.5f);
        radarFacingCone.pivot = new Vector2(0.5f, 0.5f);
        float coneSize = radarDisplaySize * radarContactRadiusRatio * 1.65f;
        radarFacingCone.sizeDelta = new Vector2(coneSize, coneSize);
        RawImage coneImage = coneObject.AddComponent<RawImage>();
        coneImage.texture = radarFacingConeTexture;
        coneImage.color = new Color(0.45f, 1f, 0.58f, 0.88f);
        coneImage.raycastTarget = false;
        LayoutElement coneLayout = coneObject.AddComponent<LayoutElement>();
        coneLayout.ignoreLayout = true;
        radarFacingCone.SetAsFirstSibling();

        radarSweep = CreateRadarMarker("Rotating Scan Location", radarContactRoot, 3f,
            new Color(0.55f, 1f, 0.62f, 0.48f));
        radarSweep.anchorMin = radarSweep.anchorMax = new Vector2(0.5f, 0.5f);
        radarSweep.pivot = new Vector2(0.5f, 0f);
        radarSweep.sizeDelta = new Vector2(3f, radarDisplaySize * radarContactRadiusRatio);
        radarSweep.anchoredPosition = Vector2.zero;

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

        radarStatusText = CreateHudText("Radar Signal Status", panel, "SCANNING AREA", 18f);
        SetHudRect(radarStatusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -108f), new Vector2(800f, 34f), TextAlignmentOptions.Center);
        radarStatusText.color = new Color(0.5f, 0.84f, 0.56f, 1f);

        radarRangeText = CreateHudText("Radar Range", panel, "RANGE  16.4 M  /  NORTH UP", 16f);
        SetHudRect(radarRangeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 78f), new Vector2(700f, 30f), TextAlignmentOptions.Center);
        radarRangeText.color = new Color(0.46f, 0.68f, 0.48f, 1f);

        TMP_Text legend = CreateHudText("Radar Legend", panel,
            "PLAYER + FACING CONE  /  SIGNAL ORB  /  THREAT RETURN", 17f);
        SetHudRect(legend.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 42f), new Vector2(1100f, 30f), TextAlignmentOptions.Center);
        legend.color = new Color(0.58f, 0.72f, 0.58f, 1f);
    }

    /// <summary>Creates the circular radar background texture at the requested pixel size.</summary>
    private static Texture2D CreateRadarDiskTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Runtime Radar Phosphor Disk",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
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

    /// <summary>Creates a soft translucent fan pointing up from the radar player marker.</summary>
    private static Texture2D CreateRadarFacingConeTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Runtime Radar Player Facing Cone",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
            hideFlags = HideFlags.HideAndDontSave
        };
        Color[] pixels = new Color[size * size];
        float halfAngle = 30f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                if (ny <= 0f || radius > 1f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float angle = Mathf.Abs(Mathf.Atan2(nx, ny) * Mathf.Rad2Deg);
                float edgeFade = Mathf.InverseLerp(halfAngle - 4f, halfAngle, angle);
                float rangeFade = Mathf.InverseLerp(0.78f, 1f, radius);
                float edge = 1f - Mathf.SmoothStep(0f, 1f, edgeFade);
                float range = 1f - Mathf.SmoothStep(0f, 1f, rangeFade);
                pixels[y * size + x] = new Color(1f, 1f, 1f, 0.72f * edge * range);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>Creates a soft radial fade texture for the edge of the radar screen.</summary>
    private static Texture2D CreateRadarFadeTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Runtime Radar Radial Falloff",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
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
    /// <summary>Creates a centered, non-interactive image marker for the radar display.</summary>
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

    /// <summary>Refreshes the maze outline, player direction, and radar contact data.</summary>
    private void RefreshRadar()
    {
        if (radarPanel == null || handheldRadar == null) return;
        bool visible = radarInterfaceOpen && handheldRadar != null && handheldRadar.IsActive && !inventoryVisible &&
                       gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing;
        if (!visible || radarPanel == null || !radarPanel.activeSelf) return;

        float sweepAngle = Mathf.Repeat(Time.unscaledTime * radarSweepDegreesPerSecond, 360f);
        if (radarSweep != null)
            radarSweep.localRotation = Quaternion.Euler(0f, 0f, -sweepAngle);
        if (radarEffectGroup != null)
            radarEffectGroup.alpha = 0.94f + 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));

        if (Time.unscaledTime >= nextRadarRefresh)
        {
            nextRadarRefresh = Time.unscaledTime + radarMazeRefreshInterval;
            RefreshRadarMaze(sweepAngle);
        }

        if (playerController != null)
        {
            Quaternion facingRotation = Quaternion.Euler(0f, 0f, -playerController.transform.eulerAngles.y);
            radarPlayerMarker.localRotation = facingRotation;
            float markerPulse = 1f + 0.09f * Mathf.Sin(Time.unscaledTime * 6f);
            radarPlayerMarker.localScale = Vector3.one * markerPulse;
            if (radarFacingCone != null)
            {
                radarFacingCone.localRotation = facingRotation;
                float conePulse = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 3.5f);
                radarFacingCone.localScale = Vector3.one * conePulse;
            }
        }
        if (Time.unscaledTime >= nextRadarContactsRefresh)
        {
            nextRadarContactsRefresh = Time.unscaledTime + radarContactRefreshInterval;
            RefreshRadarContacts();
        }
    }

    /// <summary>Shows a clear, continuous outline of the nearby maze around the player.</summary>
    private void RefreshRadarMaze(float sweepAngle)
    {
        if (mazeController == null || playerController == null) return;
        Vector2Int center = mazeController.WorldToMazeTile(playerController.transform.position);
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
                bool withinRadar = distanceSquared <= radiusSquared;
                bool walkable = withinRadar && mazeController.IsWalkableTile(center.x + offsetX, center.y + offsetZ);
                float angle = Mathf.Atan2(offsetX, offsetZ) * Mathf.Rad2Deg;
                bool underSweep = distanceSquared == 0f ||
                    Mathf.Abs(Mathf.DeltaAngle(angle, sweepAngle)) <= radarSweepWidthDegrees;
                radarTiles[x, z].color = walkable
                    ? new Color(0.02f, 0.08f, 0.035f, underSweep ? 0.34f : 0.18f)
                    : Color.clear;

                for (int direction = 0; direction < 4; direction++)
                {
                    Vector2Int neighborOffset = direction == 0 ? Vector2Int.up :
                        direction == 1 ? Vector2Int.right :
                        direction == 2 ? Vector2Int.down : Vector2Int.left;
                    int neighborOffsetX = offsetX + neighborOffset.x;
                    int neighborOffsetZ = offsetZ + neighborOffset.y;
                    bool neighborWithinRadar = neighborOffsetX * neighborOffsetX +
                        neighborOffsetZ * neighborOffsetZ <= radiusSquared;
                    int neighborX = center.x + neighborOffsetX;
                    int neighborZ = center.y + neighborOffsetZ;
                    bool neighborInsideMaze = neighborX >= 0 && neighborX < mazeController.GridWidth &&
                        neighborZ >= 0 && neighborZ < mazeController.GridHeight;
                    bool neighborWalkable = neighborInsideMaze && mazeController.IsWalkableTile(neighborX, neighborZ);
                    bool showWall = walkable && !neighborWalkable &&
                        (neighborWithinRadar || !neighborInsideMaze);
                    Image wallEdge = radarWallEdges[x, z, direction];
                    wallEdge.enabled = showWall;
                    if (showWall)
                    {
                        wallEdge.color = new Color(0.28f, 1f, 0.42f, underSweep ? 1f : 0.68f);
                    }
                }
            }
        }
    }

    /// <summary>Creates one thin, disabled wall segment along a radar cell edge.</summary>
    private Image CreateRadarWallEdge(Transform parent, string objectName, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        GameObject edge = CreateRect(objectName, parent);
        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = edge.AddComponent<Image>();
        image.color = new Color(0.28f, 1f, 0.42f, 0.9f);
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    /// <summary>Positions active contact markers and updates threat, signal, and static indicators.</summary>
    private void RefreshRadarContacts()
    {
        if (handheldRadar == null || radarContactRoot == null || playerController == null)
        {
            return;
        }

        IReadOnlyList<HandheldRadar.Contact> contacts = handheldRadar.Contacts;
        while (radarBlips.Count < contacts.Count)
        {
            RectTransform blip = CreateRadarMarker("Radar Signal", radarContactRoot, 8f, Color.white);
            radarBlips.Add(blip.GetComponent<Image>());
        }

        float displayRadius = radarDisplayRect.rect.width * radarContactRadiusRatio;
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
            if (blipRect.anchoredPosition != local)
                blipRect.anchoredPosition = local;
            Vector2 markerSize = contact.Kind == HandheldRadar.ContactKind.Threat
                ? new Vector2(15f, 15f) : new Vector2(12f, 12f);
            if (blipRect.sizeDelta != markerSize)
                blipRect.sizeDelta = markerSize;
            float pulseSpeed = contact.Kind == HandheldRadar.ContactKind.Threat ? 8f : 4f;
            float blipPulse = 0.82f + 0.18f * (0.5f + 0.5f *
                Mathf.Sin(Time.unscaledTime * pulseSpeed + i * 1.7f));
            blipRect.localScale = Vector3.one * blipPulse;
            Color signalColor = contact.Kind == HandheldRadar.ContactKind.Threat
                ? new Color(1f, 0.25f, 0.13f, 1f)
                : new Color(0.96f, 0.78f, 0.28f, 1f);
            signalColor.a = Mathf.Clamp01((contact.ExpiresAt - Time.time) / 2.5f) *
                            Mathf.Lerp(0.45f, 1f, contact.Strength) * blipPulse;
            if (blip.color != signalColor)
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
        string status = closeThreat ? "THREAT ECHO" : contacts.Count > 0 ? "WEAK RETURN" : "SCANNING AREA";
        if (radarStatusText.text != status)
            radarStatusText.text = status;
        Color statusColor = closeThreat
            ? new Color(1f, 0.32f, 0.2f, 1f)
            : new Color(0.62f, 0.82f, 0.57f, 1f);
        if (radarStatusText.color != statusColor)
            radarStatusText.color = statusColor;
        if (radarRangeText != null)
        {
            int rangeMeters = Mathf.RoundToInt(handheldRadar.DisplayRange);
            if (rangeMeters != lastDisplayedRadarRange)
            {
                lastDisplayedRadarRange = rangeMeters;
                radarRangeText.text = "RANGE  " + rangeMeters + " M  /  NORTH UP";
            }
        }
    }

    /// <summary>Creates a themed progress bar and applies its initial size and fill appearance.</summary>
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
        layout.preferredWidth = width;
        layout.preferredHeight = height;
        return bar;
    }

    /// <summary>Creates a HUD image and assigns the best matching imported icon.</summary>
    private RectTransform CreateHudMark(string objectName, Transform parent, string iconName, float size)
    {
        GameObject iconObject = CreateRect(objectName, parent);
        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = FindUiSprite(iconName, true) ?? FindUiSprite(iconName);
        icon.enabled = icon.sprite != null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.rectTransform.sizeDelta = new Vector2(size, size);
        return icon.rectTransform;
    }

    /// <summary>Creates a single-line HUD label and gives its root object a readable name.</summary>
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

    /// <summary>Finds the themed label object that owns a TextMeshPro text component.</summary>
    private static GameObject GetLabelRoot(TMP_Text text)
    {
        if (text == null) return null;
        PixelLabel pixelLabel = text.GetComponentInParent<PixelLabel>();
        return pixelLabel != null ? pixelLabel.gameObject : text.gameObject;
    }

    /// <summary>Applies anchors, position, size, and text alignment to a HUD element.</summary>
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
        target.anchoredPosition = new Vector2(position.x, position.y);
        target.sizeDelta = new Vector2(size.x, size.y);
        foreach (TMP_Text text in target.GetComponentsInChildren<TMP_Text>(true))
            text.alignment = alignment;
    }

    /// <summary>Creates a themed slider, optionally adds a handle, and connects its change callback.</summary>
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
        layout.preferredHeight = 28f;
        layout.preferredWidth = 300f;
        if (!withHandle) slider.interactable = false;
        if (onChanged != null)
        {
            slider.onValueChanged.AddListener(onChanged);
        }

        return slider;
    }


}
