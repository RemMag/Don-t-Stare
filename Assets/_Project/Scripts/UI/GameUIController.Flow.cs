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
    /// <summary>Selects the correct screen and closes overlays that are invalid for the new game state.</summary>
    private void HandleStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Resetting)
        {
            objectiveToastUntil = 0f;
            if (objectiveToastGroup != null) objectiveToastGroup.alpha = 0f;
            if (objectiveToastRoot != null) objectiveToastRoot.SetActive(false);
        }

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

    /// <summary>Updates the checkpoint name shown in the pause menu.</summary>
    private void HandleCheckpointReached(string checkpointName)
    {
        if (pauseCheckpointText != null)
            pauseCheckpointText.text = FreePsxUiEnabled
                ? "CHECKPOINT  /  " + checkpointName
                : "CURRENT CHECKPOINT  |  " + checkpointName;
    }

    /// <summary>Cycles Easy, Medium, and Hard before the next run starts.</summary>
    private void CycleDifficulty()
    {
        if (!startRunAfterBriefing || gameManager == null) return;
        int nextDifficulty = ((int)gameManager.CurrentDifficulty + 1) % 3;
        gameManager.SetDifficulty((GameManager.DifficultyLevel)nextDifficulty);
        RefreshDifficultyLabel();
    }

    /// <summary>Refreshes the briefing's difficulty label from the saved game setting.</summary>
    private void RefreshDifficultyLabel()
    {
        if (difficultyLabel == null) return;
        GameManager.DifficultyLevel difficulty = gameManager != null
            ? gameManager.CurrentDifficulty
            : GameManager.DifficultyLevel.Medium;
        int spawnInterval = gameManager != null ? Mathf.RoundToInt(gameManager.MonsterSpawnIntervalSeconds) : 60;
        difficultyLabel.text = "DIFFICULTY  /  " + difficulty.ToString().ToUpperInvariant() +
            "  |  WAVES " + (spawnInterval / 60) + ":" + (spawnInterval % 60).ToString("00");
    }

    /// <summary>Updates the flashlight battery bar, label, and low-charge color.</summary>
    private void RefreshFlashlightBattery()
    {
        if (flashlightBatteryBar == null || flashlightBatteryCanvasGroup == null) return;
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
        {
            Color fillColor = isLow
                ? new Color(0.78f, 0.45f, 0.32f, 1f)
                : new Color(0.86f, 0.9f, 0.86f, 1f);
            if (flashlightBatteryFill.color != fillColor)
            {
                flashlightBatteryFill.color = fillColor;
            }
        }

        float targetAlpha = 1f;
        flashlightBatteryCanvasGroup.alpha = Mathf.MoveTowards(flashlightBatteryCanvasGroup.alpha,
            targetAlpha, Time.unscaledDeltaTime * (targetAlpha > flashlightBatteryCanvasGroup.alpha ? 7f : 1.7f));
    }

    /// <summary>Displays the remaining flash charges and the temporary warning or activation color.</summary>
    private void RefreshEmergencyFlashIndicator()
    {
        if (emergencyFlashChargesText == null) return;

        int charges = emergencyFlashDevice != null ? emergencyFlashDevice.RemainingCharges : 0;
        if (charges != lastDisplayedEmergencyFlashCharges)
        {
            lastDisplayedEmergencyFlashCharges = charges;
            emergencyFlashChargesText.text = "FLASH CELL  " + charges.ToString("00");
        }

        Color displayColor;
        if (Time.unscaledTime < emergencyFlashDeniedUntil)
        {
            displayColor = new Color(1f, 0.28f, 0.18f, 1f);
        }
        else if (Time.unscaledTime < emergencyFlashPulseUntil)
        {
            displayColor = new Color(1f, 0.95f, 0.68f, 1f);
        }
        else
        {
            displayColor = charges > 0
                ? new Color(0.52f, 0.82f, 1f, 0.95f)
                : new Color(0.52f, 0.43f, 0.35f, 0.72f);
        }

        if (emergencyFlashChargesText.color != displayColor)
        {
            emergencyFlashChargesText.color = displayColor;
        }
    }

    /// <summary>Refreshes the charge counter after the emergency flash device changes its charges.</summary>
    private void HandleEmergencyFlashChargesChanged(int remainingCharges)
    {
        if (emergencyFlashChargesText == null) return;
        lastDisplayedEmergencyFlashCharges = -1;
        RefreshEmergencyFlashIndicator();
    }

    /// <summary>Starts the screen bloom when the emergency flash is activated.</summary>
    private void HandleEmergencyFlashActivated()
    {
        emergencyFlashPulseUntil = Time.unscaledTime + emergencyFlashPulseDuration;
        if (emergencyFlashOverlay == null) return;
        if (emergencyFlashOverlayTransition != null)
            StopCoroutine(emergencyFlashOverlayTransition);
        emergencyFlashOverlayTransition = StartCoroutine(AnimateEmergencyFlashOverlay());
    }

    /// <summary>Starts the short warning color shown when an emergency flash cannot be used.</summary>
    private void HandleEmergencyFlashDenied()
    {
        emergencyFlashDeniedUntil = Time.unscaledTime + emergencyFlashDeniedDuration;
    }

    /// <summary>Fades the emergency flash bloom from its peak brightness back to transparent.</summary>
    private IEnumerator AnimateEmergencyFlashOverlay()
    {
        SetEmergencyFlashOverlayAlpha(emergencyFlashPeakOpacity);
        float elapsed = 0f;
        while (elapsed < emergencyFlashHoldDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < emergencyFlashFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fade = Mathf.SmoothStep(0f, 1f, elapsed / emergencyFlashFadeDuration);
            SetEmergencyFlashOverlayAlpha(Mathf.Lerp(emergencyFlashPeakOpacity, 0f, fade));
            yield return null;
        }

        SetEmergencyFlashOverlayAlpha(0f);
        emergencyFlashOverlayTransition = null;
    }

    /// <summary>Sets the screen bloom image's alpha without changing its color.</summary>
    private void SetEmergencyFlashOverlayAlpha(float alpha)
    {
        if (emergencyFlashOverlay == null) return;
        Color color = emergencyFlashOverlay.color;
        color.a = alpha;
        emergencyFlashOverlay.color = color;
    }

    /// <summary>Fades the current objective message and hides it when its display time expires.</summary>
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

        float fadeIn = Mathf.Clamp01((now - objectiveToastStartedAt) / objectiveToastFadeInDuration);
        float fadeOut = Mathf.Clamp01(remaining / objectiveToastFadeOutDuration);
        objectiveToastGroup.alpha = Mathf.Min(fadeIn, fadeOut);
    }

    /// <summary>Displays the elapsed maze run time at the top center of the HUD.</summary>
    private void RefreshRunTimer()
    {
        if (runTimerText == null) return;

        int totalSeconds = mazeController != null ? Mathf.FloorToInt(mazeController.ElapsedSeconds) : 0;
        if (totalSeconds == lastDisplayedRunSecond) return;

        lastDisplayedRunSecond = totalSeconds;
        runTimerText.text = $"TIME  {totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    /// <summary>Displays an objective message and restarts its fade timer.</summary>
    private void ShowTemporaryObjective(string message)
    {
        if (objectiveText == null || objectiveToastGroup == null) return;
        objectiveText.text = message;
        objectiveToastStartedAt = Time.unscaledTime;
        objectiveToastUntil = objectiveToastStartedAt + objectiveToastDuration;
        objectiveToastGroup.alpha = 0f;
        objectiveToastRoot.SetActive(true);
    }

    /// <summary>Shows a short HUD message when the player collects or cannot use an item.</summary>
    public void ShowPickupNotification(string message)
    {
        ShowTemporaryObjective(message);
    }

    /// <summary>Sets the interaction hint shown beneath the player's crosshair.</summary>
    public void SetInteractionPrompt(string prompt)
    {
        if (interactionPromptText == null) return;
        interactionPromptText.text = string.IsNullOrWhiteSpace(prompt) ? string.Empty : prompt;
        RefreshInteractionPromptVisibility();
    }

    /// <summary>Shows the interaction hint only during active gameplay when no overlay covers it.</summary>
    private void RefreshInteractionPromptVisibility()
    {
        if (interactionPromptText == null) return;
        bool visible = !string.IsNullOrEmpty(interactionPromptText.text) && !radarInterfaceOpen && !inventoryVisible &&
            gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing;
        if (interactionPromptRoot != null && interactionPromptRoot.activeSelf != visible)
            interactionPromptRoot.SetActive(visible);
    }

    /// <summary>Chooses the screen panel that matches the current menu and game state.</summary>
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

    /// <summary>Shows one main panel and synchronizes pointer, movement, and VHS overlay state.</summary>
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
        vhsOverlay?.SetGameplayVisible(visiblePanel == hudPanel);
        RefreshInteractionPromptVisibility();
    }

    /// <summary>Pauses active gameplay and opens the main menu.</summary>
    private void ShowMainMenu()
    {
        mainMenuVisible = true;
        if (gameManager != null && gameManager.CurrentState == GameManager.GameState.Playing)
        {
            gameManager.SetPaused(true);
        }

        FadeToPanel(mainMenuPanel, true);
    }

    /// <summary>Opens the survival briefing before starting a new attempt.</summary>
    private void ShowNewGameBriefing()
    {
        startRunAfterBriefing = true;
        if (difficultyButton != null) difficultyButton.interactable = true;
        RefreshDifficultyLabel();
        briefingReturnPanel = mainMenuPanel;
        FadeToPanel(briefingPanel, true);
    }

    /// <summary>Opens the survival briefing from the pause menu and records where to return.</summary>
    private void ReviewBriefing()
    {
        startRunAfterBriefing = false;
        if (difficultyButton != null) difficultyButton.interactable = false;
        RefreshDifficultyLabel();
        briefingReturnPanel = pausePanel;
        FadeToPanel(briefingPanel);
    }

    /// <summary>Returns from the briefing to the panel that opened it.</summary>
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

    /// <summary>Fades into gameplay, starts a new attempt when requested, and resumes the game.</summary>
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

    /// <summary>Fades to black, runs a panel change, then fades the screen back in.</summary>
    private IEnumerator FadeTransition(System.Action afterFade)
    {
        screenFadeGroup.blocksRaycasts = true;
        yield return FadeScreen(0f, 1f, screenFadeOutDuration);
        afterFade?.Invoke();
        yield return new WaitForSecondsRealtime(screenFadeHoldDuration);
        yield return FadeScreen(1f, 0f, screenFadeInDuration);
        screenFadeGroup.blocksRaycasts = false;
    }

    /// <summary>Animates the full-screen fade group between two alpha values.</summary>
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

    /// <summary>Resets the player's equipment and starts a new procedural maze attempt.</summary>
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
        mazeController.MonsterIntroduced -= HandleMonsterIntroduced;
        mazeController.MonsterIntroduced += HandleMonsterIntroduced;
        lastNotifiedOrbCount = -1;
        lastDisplayedRunSecond = -1;
        mazeController.BeginNewRun();
    }

    /// <summary>Announces each monster wave through the existing HUD notification banner.</summary>
    private void HandleMonsterIntroduced(string monsterName)
    {
        // Medusa is part of the starting setup; this alert is for later arrivals.
        if (monsterName == "Medusa") return;
        ShowTemporaryObjective("NEW MONSTER ADDED  /  " + monsterName.ToUpperInvariant());
    }

    /// <summary>Tracks orb progress and shows a short message when the player collects an orb.</summary>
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

    /// <summary>Shows how many signal orbs remain before the level exit can be used.</summary>
    public void ShowExitLocked()
    {
        if (objectiveText == null || mazeController == null) return;
        int remaining = mazeController.TotalOrbCount - mazeController.CollectedOrbCount;
        string noun = remaining == 1 ? "SIGNAL ORB REMAINS" : "SIGNAL ORBS REMAIN";
        ShowTemporaryObjective("EXIT LOCKED  /  " + remaining + " " + noun);
    }

    /// <summary>Unpauses the game and restores the gameplay HUD.</summary>
    private void ResumeGame()
    {
        mainMenuVisible = false;
        gameManager?.SetPaused(false);
        RefreshPanels();
    }

    /// <summary>Marks the next scene load as a retry and reloads the current scene.</summary>
    private void RestartLevel()
    {
        if (gameManager == null)
        {
            return;
        }

        skipMainMenuOnNextStart = true;
        gameManager.RestartCurrentScene();
    }

    /// <summary>Loads the configured next scene, or retries this scene when none is configured.</summary>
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

    /// <summary>Stores the caller panel and opens the settings screen.</summary>
    private void OpenSettings(GameObject returnPanel)
    {
        settingsReturnPanel = returnPanel;
        FadeToPanel(settingsPanel);
    }

    /// <summary>Returns from settings to the panel that opened it.</summary>
    private void CloseSettings()
    {
        if (settingsReturnPanel == mainMenuPanel)
        {
            mainMenuVisible = true;
        }

        FadeToPanel(settingsReturnPanel != null ? settingsReturnPanel : mainMenuPanel,
            settingsReturnPanel == mainMenuPanel);
    }

    /// <summary>Fades the screen while switching to the requested panel.</summary>
    private void FadeToPanel(GameObject panel, bool showMainMenu = false)
    {
        StartCoroutine(FadeTransition(() =>
        {
            if (showMainMenu) mainMenuVisible = true;
            SetOnly(panel);
        }));
    }

    /// <summary>Passes the selected music volume to the audio manager.</summary>
    private void SetMusicVolume(float volume)
    {
        AudioManager.Instance?.SetMusicVolume(volume);
    }

    /// <summary>Passes the selected effects volume to the audio manager.</summary>
    private void SetEffectsVolume(float volume)
    {
        AudioManager.Instance?.SetEffectsVolume(volume);
    }

    /// <summary>Opens the quit confirmation and remembers the panel to restore if cancelled.</summary>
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

    /// <summary>Closes quit confirmation and restores the previous panel and game state.</summary>
    private void CancelQuit()
    {
        GameObject returnPanel = quitReturnPanel != null ? quitReturnPanel : mainMenuPanel;
        mainMenuVisible = returnPanel == mainMenuPanel;
        SetOnly(returnPanel);
        if (quitWasPlaying && gameManager != null) gameManager.SetPaused(false);
        quitWasPlaying = false;
    }

    /// <summary>Stops Play Mode in the Editor or exits the built game.</summary>
    private void QuitGameNow()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

}
