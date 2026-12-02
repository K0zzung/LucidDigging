using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Read-only presentation of the existing run progression.
public sealed class RunExperienceHUD : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text levelText;
    [SerializeField, Min(0f)] private float fillDuration = .16f;
    private RunProgression progression;
    private Tween tween;
    private int shownLevel = -1;

    private void OnEnable() { Bind(); }
    private void Start() { Bind(); }
    private void Bind() {
        if (progression != null) return;
        progression = RunProgression.Instance;
        if (progression == null) return;
        progression.OnProgressionChanged += Refresh;
        progression.OnRunReset += ResetView;
        ResetView();
    }
    private void ResetView() { shownLevel = -1; Refresh(); }
    private void Refresh() {
        if (progression == null || fill == null || levelText == null) return;
        bool levelChanged = shownLevel != progression.Level;
        if (levelChanged) {
            shownLevel = progression.Level;
            levelText.text = $"Lv.{shownLevel}";
        }
        float target = Mathf.Clamp01((float)progression.CurrentExperience / progression.RequiredExperience);
        tween?.Kill();
        if (levelChanged || fillDuration <= 0f) fill.fillAmount = target;
        else if (!Mathf.Approximately(fill.fillAmount, target))
            tween = fill.DOFillAmount(target, fillDuration).SetEase(Ease.OutQuad).SetUpdate(true);
    }
    private void OnDisable() {
        tween?.Kill(); tween = null;
        if (progression == null) return;
        progression.OnProgressionChanged -= Refresh;
        progression.OnRunReset -= ResetView;
        progression = null;
    }
#if UNITY_EDITOR
    public void ConfigureEditor(Image progressFill, TMP_Text label) { fill = progressFill; levelText = label; }
#endif
}
