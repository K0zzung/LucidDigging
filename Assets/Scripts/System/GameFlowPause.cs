using UnityEngine;

public partial class GameFlowController
{
    private bool ownsManualPause, endingExploration;
    private float timeScaleBeforeManualPause = 1f;
    private int manualResumeFrame = -1;
    public bool IsPaused => ownsManualPause && CurrentState == GameState.Paused;
    public bool GameplayInputBlockedThisFrame => CurrentState != GameState.Playing || manualResumeFrame == Time.frameCount || TutorialManager.BlocksGameplay;

    public bool TryPauseGameplay() {
        if (CurrentState != GameState.Playing || ownsManualPause || isRetrying || endingExploration ||
            Time.timeScale <= 0f || playerStatus == null || playerStatus.IsDead || playerController == null ||
            playerController.IsBossPresentationInProgress ||
            (RunProgression.Instance != null && RunProgression.Instance.PendingLevelUps > 0)) return false;
        timeScaleBeforeManualPause = Time.timeScale;
        ownsManualPause = true;
        Time.timeScale = 0f;
        UiNumberShortcuts.BlockThisFrame();
        SetState(GameState.Paused);
        return true;
    }
    public bool TryResumeGameplay() {
        if (!IsPaused || endingExploration) return false;
        ReleaseManualPause();
        manualResumeFrame = Time.frameCount;
        UiNumberShortcuts.BlockThisFrame();
        SetState(GameState.Playing);
        return true;
    }
    private void ReleaseManualPause() {
        if (!ownsManualPause) return;
        ownsManualPause = false;
        Time.timeScale = timeScaleBeforeManualPause;
    }
    public bool EndExplorationToMenu() {
        if (!IsPaused || endingExploration || isRetrying) return false;
        endingExploration = true;
        // Voluntary end: no death animation, damage, or duplicate reward formula.
        // Reuse the established settlement guard and the existing same-scene Retry reset.
        SetState(GameState.GameOver);
        if (hudController != null) hudController.HideGameplayHUD();
        if (playerController != null) playerController.gameObject.SetActive(false);
        if (CurrencyManager.Instance != null) CurrencyManager.Instance.SettleRunCurrency();
        if (RunSkillManager.Instance != null) RunSkillManager.Instance.ResetRunSkills();
        if (RunProgression.Instance != null) RunProgression.Instance.ResetRun();
        if (playerStatus != null) playerStatus.ResetRunBonuses();
        RetryRun();
        return true;
    }
}
