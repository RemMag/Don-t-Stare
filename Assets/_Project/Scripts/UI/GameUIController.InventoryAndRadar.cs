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
    /// <summary>Opens or closes inventory when its configured input action is pressed.</summary>
    private void HandleInventoryInput()
    {
        if (radarInterfaceOpen || inventoryAction == null ||
            !inventoryAction.WasPressedThisFrame() || gameManager == null)
        {
            return;
        }

        if (inventoryVisible) { CloseInventory(); return; }
        bool fromPause = gameManager.CurrentState == GameManager.GameState.Paused && pausePanel.activeSelf;
        if (gameManager.CurrentState == GameManager.GameState.Playing || fromPause) OpenInventory(fromPause);
    }

    /// <summary>Finds and enables the UI actions from the Input Actions asset assigned to the camera.</summary>
    private void ConfigureInputActions()
    {
        InputActionAsset actions = cameraController != null ? cameraController.InputActions : null;
        inventoryAction = actions != null ? actions.FindAction("Player/Inventory", false) : null;
        cancelAction = actions != null ? actions.FindAction("UI/Cancel", false) : null;
        submitAction = actions != null ? actions.FindAction("UI/Submit", false) : null;
        newGameAction = actions != null ? actions.FindAction("UI/NewGame", false) : null;
        settingsAction = actions != null ? actions.FindAction("UI/OpenSettings", false) : null;
        restartAction = actions != null ? actions.FindAction("UI/Restart", false) : null;

        inventoryAction?.Enable();
        cancelAction?.Enable();
        submitAction?.Enable();
        newGameAction?.Enable();
        settingsAction?.Enable();
        restartAction?.Enable();
    }

    /// <summary>Routes configured submit and menu actions to the currently visible menu.</summary>
    private void HandleMenuKeyboardInput()
    {
        if (screenFadeGroup != null && screenFadeGroup.blocksRaycasts)
        {
            return;
        }

        bool confirmPressed = submitAction != null && submitAction.WasPressedThisFrame();
        if (mainMenuVisible && mainMenuPanel != null && mainMenuPanel.activeSelf)
        {
            if (confirmPressed || (newGameAction != null && newGameAction.WasPressedThisFrame()))
            {
                ShowNewGameBriefing();
            }
            else if (settingsAction != null && settingsAction.WasPressedThisFrame())
            {
                OpenSettings(mainMenuPanel);
            }

            return;
        }

        if (pausePanel == null || !pausePanel.activeSelf || gameManager == null ||
            gameManager.CurrentState != GameManager.GameState.Paused)
        {
            return;
        }

        if (confirmPressed)
        {
            ResumeGame();
        }
        else if (restartAction != null && restartAction.WasPressedThisFrame())
        {
            RestartLevel();
        }
        else if (settingsAction != null && settingsAction.WasPressedThisFrame())
        {
            OpenSettings(pausePanel);
        }
    }

    /// <summary>Closes an open scanner first; otherwise toggles pause when the current state allows it.</summary>
    private void HandleEscapeInput()
    {
        if (cancelAction == null || !cancelAction.WasPressedThisFrame() || gameManager == null)
        {
            return;
        }

        GameManager.GameState currentState = gameManager.CurrentState;
        if (currentState == GameManager.GameState.Resetting ||
            currentState == GameManager.GameState.LevelComplete ||
            currentState == GameManager.GameState.GameOver)
        {
            return;
        }

        if (TryHandleEscapeInput())
        {
            return;
        }

        gameManager.SetPaused(currentState != GameManager.GameState.Paused);
    }

    /// <summary>Shows inventory and remembers whether closing it should return to the pause menu.</summary>
    private void OpenInventory(bool fromPause)
    {
        if (radarInterfaceOpen) return;
        overlayReturnsToPause = fromPause;
        inventoryVisible = true;
        RefreshInteractionPromptVisibility();
        if (hudPanel != null) hudPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        vhsOverlay?.SetGameplayVisible(false);
        SetUiPointerMode(true);
        RefreshInventory();
        inventoryPanel.SetActive(true);
    }

    /// <summary>Hides inventory and restores the HUD or pause panel that opened it.</summary>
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
        RefreshInteractionPromptVisibility();
    }

    /// <summary>Releases or locks gameplay input while a full-screen UI is active.</summary>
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

    /// <summary>Consumes Escape while the scanner is open so it closes instead of pausing the game.</summary>
    private bool TryHandleEscapeInput()
    {
        if (!radarInterfaceOpen) return false;
        if (handheldRadar != null && handheldRadar.IsActive)
            handheldRadar.Close();
        else
            BeginRadarClose();
        return true;
    }

    /// <summary>Opens or closes the radar interface in response to the handheld device state.</summary>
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

    /// <summary>Shows the radar panel and temporarily suppresses movement and normal HUD input.</summary>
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
        nextRadarRefresh = 0f;
        nextRadarContactsRefresh = 0f;
        RefreshInteractionPromptVisibility();
        radarTransition = StartCoroutine(AnimateRadarInterface(true));
    }

    /// <summary>Starts the radar close animation unless a close animation is already running.</summary>
    private void BeginRadarClose()
    {
        if (!radarInterfaceOpen || radarClosing) return;
        if (radarTransition != null) StopCoroutine(radarTransition);
        radarClosing = true;
        radarTransition = StartCoroutine(AnimateRadarInterface(false));
    }

    /// <summary>Animates the radar panel between its hidden and fully visible states.</summary>
    private IEnumerator AnimateRadarInterface(bool opening)
    {
        float startAlpha = radarCanvasGroup != null ? radarCanvasGroup.alpha : 1f;
        Vector3 startScale = radarDisplayRect != null ? radarDisplayRect.localScale : Vector3.one;
        float targetAlpha = opening ? 1f : 0f;
        Vector3 targetScale = opening ? Vector3.one : Vector3.one * 0.92f;
        float elapsed = 0f;
        while (elapsed < radarTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = Mathf.SmoothStep(0f, 1f, elapsed / radarTransitionDuration);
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

    /// <summary>Completes radar closing and restores gameplay input when the game is still active.</summary>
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

    /// <summary>Closes the radar without animation when a state change requires an immediate transition.</summary>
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
        RefreshInteractionPromptVisibility();
    }

    /// <summary>Updates inventory values only when their source values have changed.</summary>
    private void RefreshInventory()
    {
        if (!inventoryVisible)
        {
            return;
        }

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


}
