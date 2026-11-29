using UnityEngine;

[AddComponentMenu("Lucid Digging/Menu Logo Float")]
public sealed class MenuLogoFloat : MonoBehaviour
{
    [SerializeField] private RectTransform logo;
    [SerializeField, Min(0f)] private float travel = 4f;
    [SerializeField, Min(.1f)] private float period = 3.6f;
    [SerializeField, Range(0f, .1f)] private float scaleBreath = .015f;
    private RectTransform boundLogo;
    private Vector2 originalPosition;
    private Vector3 originalScale;
    private float elapsed;

    private void OnEnable() { Bind(); }
    private void Bind() {
        Restore();
        boundLogo = logo;
        if (boundLogo == null) return;
        originalPosition = boundLogo.anchoredPosition;
        originalScale = boundLogo.localScale;
        elapsed = 0f;
    }
    private void Update() {
        if (boundLogo != logo) Bind();
        if (boundLogo == null) return;
        elapsed += Time.unscaledDeltaTime;
        float phase = elapsed / Mathf.Max(.1f, period) * Mathf.PI * 2f;
        boundLogo.anchoredPosition = originalPosition + Vector2.up * (Mathf.Sin(phase) * travel);
        boundLogo.localScale = originalScale * (1f + (.5f - .5f * Mathf.Cos(phase)) * scaleBreath);
    }
    private void Restore() {
        if (boundLogo != null) {
            boundLogo.anchoredPosition = originalPosition;
            boundLogo.localScale = originalScale;
        }
        boundLogo = null;
    }
    private void OnDisable() { Restore(); }
}
