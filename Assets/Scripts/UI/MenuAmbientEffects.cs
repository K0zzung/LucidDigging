using UnityEngine;
using UnityEngine.UI;

// One lightweight UI mesh; the fixed particle pool never instantiates scene objects.
[AddComponentMenu("Lucid Digging/Menu Ambient Effects")]
public sealed class MenuAmbientEffects : MaskableGraphic
{
    private const int Capacity = 64;
    [Header("Optional visibility references")]
    [SerializeField] private GameObject menuVisibilityRoot;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private ShopPanelController shopPanel;
    [SerializeField] private bool hideWhileShopOpen = true;
    [Header("Particle pool (Canvas reference units)")]
    [SerializeField, Range(1, Capacity)] private int particleCount = 20;
    [SerializeField] private Vector2 sizeRange = new Vector2(2f, 6f);
    [SerializeField] private Vector2 lifetimeRange = new Vector2(5f, 12f);
    [SerializeField] private Vector2 riseSpeedRange = new Vector2(4f, 12f);
    [SerializeField] private Vector2 peakAlphaRange = new Vector2(.15f, .65f);
    [SerializeField, Min(0f)] private float horizontalSway = 7f;
    [SerializeField] private Vector2 swayPeriodRange = new Vector2(4f, 9f);
    [Header("Pixel light palette")]
    [SerializeField] private Color blue = new Color(.32f, .58f, 1f);
    [SerializeField] private Color cyan = new Color(.36f, 1f, .95f);
    [SerializeField] private Color lavender = new Color(.74f, .58f, 1f);
    [SerializeField] private Color pink = new Color(1f, .48f, .85f);

    private struct Particle {
        public Vector2 origin;
        public float age, lifetime, size, rise, phase, swaySpeed, sway, peak;
        public Color tint;
    }
    private readonly Particle[] pool = new Particle[Capacity];
    private bool prepared, hidden;
    private int preparedCount;
    private Rect bounds;
    private Vector2 viewportSize;
    private readonly Vector3[] viewportCorners = new Vector3[4];

    protected override void OnEnable() {
        base.OnEnable();
        raycastTarget = false;
        prepared = false;
        FitViewport();
        hidden = IsHidden();
        SetVerticesDirty();
    }
    protected override void OnDisable() {
        prepared = false;
        base.OnDisable();
    }
    protected override void OnRectTransformDimensionsChange() {
        base.OnRectTransformDimensionsChange();
        prepared = false;
    }
    private void FitViewport() {
        if(viewport==null || viewport==rectTransform || !(rectTransform.parent is RectTransform parent))return;
        viewportSize=viewport.rect.size;
        viewport.GetWorldCorners(viewportCorners);
        Vector3 bottom=parent.InverseTransformPoint(viewportCorners[0]);
        Vector3 top=parent.InverseTransformPoint(viewportCorners[2]);
        rectTransform.anchorMin=rectTransform.anchorMax=rectTransform.pivot=new Vector2(.5f,.5f);
        rectTransform.anchoredPosition=new Vector2((bottom.x+top.x)*.5f-parent.rect.center.x,
            (bottom.y+top.y)*.5f-parent.rect.center.y);
        rectTransform.sizeDelta=new Vector2(Mathf.Abs(top.x-bottom.x),Mathf.Abs(top.y-bottom.y));
    }
    private bool IsHidden() =>
        (menuVisibilityRoot != null && !menuVisibilityRoot.activeInHierarchy) ||
        (hideWhileShopOpen && shopPanel != null && shopPanel.IsShowing);

    private static float Sample(Vector2 range, float minimum) =>
        Random.Range(Mathf.Max(minimum, Mathf.Min(range.x, range.y)),
            Mathf.Max(minimum, Mathf.Max(range.x, range.y)));

    private void Prepare() {
        bounds = rectTransform.rect;
        preparedCount = Mathf.Clamp(particleCount, 1, Capacity);
        for (int i = 0; i < preparedCount; i++) Respawn(i, true);
        prepared = true;
    }
    private void Respawn(int index, bool prewarm) {
        Particle p = new Particle();
        p.lifetime = Sample(lifetimeRange, .1f);
        p.age = prewarm ? Random.Range(0f, p.lifetime) : 0f;
        p.size = Sample(sizeRange, 1f);
        p.rise = Sample(riseSpeedRange, 0f);
        p.phase = Random.Range(0f, Mathf.PI * 2f);
        p.swaySpeed = Mathf.PI * 2f / Sample(swayPeriodRange, .1f);
        p.sway = Random.Range(0f, Mathf.Max(0f, horizontalSway));
        p.peak = Mathf.Clamp01(Sample(peakAlphaRange, 0f));
        float inset = p.size * .5f;
        p.origin = new Vector2(
            Random.Range(bounds.xMin + inset, bounds.xMax - inset),
            Random.Range(bounds.yMin + inset, bounds.yMax - inset) - p.rise * p.age);
        switch (Random.Range(0, 4)) {
            case 0: p.tint = blue; break;
            case 1: p.tint = cyan; break;
            case 2: p.tint = lavender; break;
            default: p.tint = pink; break;
        }
        pool[index] = p;
    }
    private void Update() {
        if (!Application.isPlaying) return;
        if(viewport!=null && viewport.rect.size!=viewportSize)FitViewport();
        bool shouldHide = IsHidden();
        if (hidden != shouldHide) { hidden = shouldHide; SetVerticesDirty(); }
        if (hidden) return;
        if (!prepared || preparedCount != Mathf.Clamp(particleCount, 1, Capacity)) Prepare();
        float delta = Time.unscaledDeltaTime;
        if (delta <= 0f) return;
        for (int i = 0; i < preparedCount; i++) {
            Particle p = pool[i];
            p.age += delta;
            pool[i] = p;
            if (p.age >= p.lifetime || p.origin.y + p.rise * p.age > bounds.yMax + p.size) Respawn(i, false);
        }
        // Only this Graphic's tiny mesh is dirtied, not the Canvas layout.
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh) {
        mesh.Clear();
        if (hidden) return;
        if (!prepared) Prepare();
        if (bounds.width < 1f || bounds.height < 1f) return;
        for (int i = 0; i < preparedCount; i++) {
            Particle p = pool[i];
            float x = p.origin.x + Mathf.Sin(p.phase + p.age * p.swaySpeed) * p.sway;
            float y = p.origin.y + p.rise * p.age;
            float half = Mathf.Max(1f, Mathf.Round(p.size)) * .5f;
            float left = Mathf.Max(bounds.xMin, Mathf.Round(x) - half);
            float right = Mathf.Min(bounds.xMax, Mathf.Round(x) + half);
            float bottom = Mathf.Max(bounds.yMin, Mathf.Round(y) - half);
            float top = Mathf.Min(bounds.yMax, Mathf.Round(y) + half);
            if (right <= left || top <= bottom) continue;
            Color tint = p.tint * color;
            tint.a *= p.peak * Mathf.Sin(Mathf.Clamp01(p.age / p.lifetime) * Mathf.PI);
            int vertex = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), tint, Vector2.up);
            mesh.AddVert(new Vector3(right, top), tint, Vector2.one);
            mesh.AddVert(new Vector3(right, bottom), tint, Vector2.right);
            mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
            mesh.AddTriangle(vertex + 2, vertex + 3, vertex);
        }
    }
}
