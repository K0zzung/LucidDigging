using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public sealed class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameFlowController flow;
    [SerializeField] private GameSettingsController settings;
    [SerializeField] private GameObject pauseRoot, confirmationRoot;
    [SerializeField] private Button resumeButton, endButton, confirmButton, cancelButton;
    [SerializeField] private MainMenuUIController mainMenu;
    [SerializeField] private TMP_Text titleText, resumeText;
    private bool openedFromMenu;
    private bool leaving;
    public bool IsOpen => pauseRoot != null && pauseRoot.activeSelf;
    private void Awake() {
        if(!mainMenu)mainMenu=FindObjectOfType<MainMenuUIController>(true);
        if(!titleText)titleText=pauseRoot.transform.Find("PausePanel/Title")?.GetComponent<TMP_Text>();
        if(!resumeText)resumeText=resumeButton.GetComponentInChildren<TMP_Text>(true);
        if(titleText)titleText.text="설정";
        pauseRoot.SetActive(false); confirmationRoot.SetActive(false);
        resumeButton.onClick.AddListener(Resume);
        endButton.onClick.AddListener(AskToEnd);
        confirmButton.onClick.AddListener(ConfirmEnd);
        cancelButton.onClick.AddListener(CancelEnd);
    }
    private void OnEnable() { if (flow != null) flow.OnStateChanged += StateChanged; }
    private void Update() {
        if (leaving || flow == null || !Input.GetKeyDown(KeyCode.Escape)) return;
        if (IsOpen) {
            if (confirmationRoot.activeSelf) CancelEnd(); else Resume();
        } else if (flow.CurrentState==GameState.Ready && mainMenu!=null && mainMenu.CanOpenSettings) {
            Show(true);
        } else if (flow.TryPauseGameplay()) {
            Show(false);
        }
    }
    private void Show(bool fromMenu) {
        openedFromMenu=fromMenu;
        confirmationRoot.SetActive(false);
        if(titleText)titleText.text="설정";
        if(resumeText)resumeText.text=fromMenu ? "닫기" : "탐사 계속하기";
        endButton.gameObject.SetActive(!fromMenu);
        pauseRoot.SetActive(true);pauseRoot.transform.SetAsLastSibling();
        UiNumberShortcuts.BlockThisFrame();Select(resumeButton);
    }
    public void Resume() {
        if (leaving || flow == null) return;
        if (openedFromMenu) { Hide(); return; }
        if (flow.TryResumeGameplay()) Hide();
    }
    private void AskToEnd() {
        if (openedFromMenu || !IsOpen || !flow.IsPaused || leaving) return;
        confirmationRoot.SetActive(true); confirmationRoot.transform.SetAsLastSibling(); Select(cancelButton);
    }
    private void CancelEnd() {
        confirmationRoot.SetActive(false); Select(resumeButton);
    }
    private void ConfirmEnd() {
        if (leaving || !IsOpen || !confirmationRoot.activeSelf || !flow.IsPaused) return;
        leaving = true; confirmButton.interactable = false; if(settings!=null)settings.Save();
        if (!flow.EndExplorationToMenu()) { leaving = false; confirmButton.interactable = true; }
    }
    private void StateChanged(GameState state) {
        if(IsOpen && (openedFromMenu ? state!=GameState.Ready : state!=GameState.Paused))Hide();
    }
    private void Hide() {
        if(settings!=null)settings.Save();
        openedFromMenu=false;
        if(confirmationRoot!=null)confirmationRoot.SetActive(false);
        if(pauseRoot!=null)pauseRoot.SetActive(false);
        UiNumberShortcuts.BlockThisFrame();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    private static void Select(Button button) {
        if (EventSystem.current != null && button != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
    private void OnDisable() {
        if (flow != null) {
            flow.OnStateChanged -= StateChanged;
            if (flow.IsPaused && !leaving) flow.TryResumeGameplay();
        }
        if (pauseRoot != null) Hide();
    }
    private void OnDestroy() {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
        if (endButton != null) endButton.onClick.RemoveListener(AskToEnd);
        if (confirmButton != null) confirmButton.onClick.RemoveListener(ConfirmEnd);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelEnd);
    }
}
