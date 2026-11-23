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
