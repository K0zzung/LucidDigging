using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Lucid Digging/Menu Fog Drift")]
public sealed class MenuFogDrift : MonoBehaviour
{
    [Tooltip("Optional separate transparent fog image. Never assign the existing background.")]
    [SerializeField] private Image fogImage;
    [SerializeField, Min(0f)] private float travel = 18f;
    [SerializeField, Min(.1f)] private float period = 16f;
    [SerializeField] private Vector2 alphaRange = new Vector2(.05f, .18f);
    private Image boundImage;
    private RectTransform target;
    private Vector2 originalPosition;
    private Color originalColor;
    private float elapsed;

    private void OnEnable() { Bind(); }
    private void Bind() {
        Restore();
        boundImage = fogImage;
        if (boundImage == null) return;
        target = boundImage.rectTransform;
        originalPosition = target.anchoredPosition;
        originalColor = boundImage.color;
        boundImage.raycastTarget = false;
        elapsed = 0f;
    }
    private void Update() {
        if (boundImage != fogImage) Bind();
        if (target == null || boundImage == null || boundImage.sprite == null) return;
        elapsed += Time.unscaledDeltaTime;
        float phase = elapsed / Mathf.Max(.1f, period) * Mathf.PI * 2f;
        target.anchoredPosition = originalPosition + Vector2.right * (Mathf.Sin(phase) * travel);
        Color tint = originalColor;
        tint.a = Mathf.Lerp(Mathf.Clamp01(Mathf.Min(alphaRange.x, alphaRange.y)),
            Mathf.Clamp01(Mathf.Max(alphaRange.x, alphaRange.y)), (.5f - .5f * Mathf.Cos(phase)));
        boundImage.color = tint;
    }
    private void Restore() {
        if (target != null) target.anchoredPosition = originalPosition;
        if (boundImage != null) boundImage.color = originalColor;
        target = null;
        boundImage = null;
    }
    private void OnDisable() { Restore(); }
}
