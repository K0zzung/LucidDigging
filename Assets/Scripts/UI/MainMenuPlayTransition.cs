using System;
using Cinemachine;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Presentation only. The completion callback delegates to the existing single-scene start.
[DefaultExecutionOrder(200)]
public sealed class MainMenuPlayTransition : MonoBehaviour
{
    [Header("Existing menu references")]
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private Button playButton, shopButton;
    public RectTransform TutorialShopButton => shopButton != null ? shopButton.transform as RectTransform : null;
    [Tooltip("UI RawImage in the menu. Never assign the gameplay Player or Preview_Player in the world.")]
    [SerializeField] private RectTransform playerPreview;
    [SerializeField] private RectTransform optionalFloor;
    [SerializeField] private RectTransform background;
    [SerializeField] private CanvasGroup menuInputGroup;
    [SerializeField] private CanvasGroup[] menuButtonGroups;
    [SerializeField] private CanvasGroup titleLogo;
    [Header("Gameplay handoff")]
    [SerializeField] private Transform gameplayPlayer;
    [SerializeField] private CinemachineVirtualCamera gameplayCamera;
    [SerializeField] private CanvasGroup backgroundGroup;
    [SerializeField, Min(.01f)] private float backgroundCrossfadeDuration=.22f;
    private float backgroundAlpha;
    private RectTransform canvasRect;

    [Header("Collapse / UI reference units")]
    [SerializeField, Min(0f)] private float anticipationDuration = .1f;
    [SerializeField, Min(0f)] private float anticipationDistance = 10f;
    [SerializeField, Min(.01f)] private float dropDuration = .32f;
    [SerializeField, Min(0f)] private float dropDistance = 800f;
    [SerializeField] private AnimationCurve dropCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f));
    [Header("Descent / UI reference units")]
    [SerializeField, Min(.01f)] private float descendDuration = .85f;
    [SerializeField, Min(0f)] private float backgroundMoveDistance = 1100f;
    [SerializeField, Min(1f)] private float backgroundScaleMultiplier = 2.1f;
    [SerializeField] private AnimationCurve descendCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField, Min(0f)] private float fadeDelay = .1f;
    [SerializeField, Min(.01f)] private float fadeDuration = .5f;
    [Header("Menu-only camera backdrop (depth colors resume in gameplay)")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Color menuBackgroundColor = new Color32(38, 54, 108, 255);
    [SerializeField] private Color gameplayBackgroundColor;
    [SerializeField] private CameraClearFlags gameplayClearFlags = CameraClearFlags.SolidColor;
    private Color lastWorldBackground;
    private CameraClearFlags lastWorldClearFlags;
    private bool backdropApplied, busy, hasSnapshot;
    private Sequence sequence;
    private Action onFinished, onCanceled;
    private Vector2 previewPosition, floorPosition, backgroundPosition;
    private Vector3 previewScale, floorScale, backgroundScale;
    private bool playInteractable, shopInteractable, inputInteractable, inputBlocksRaycasts;
    private CanvasGroup[] fadeTargets;
    private float[] originalAlpha;
    private readonly Vector3[] corners = new Vector3[4];
    public bool IsRunning => busy;

    private void Awake() {
        lastWorldBackground = gameplayBackgroundColor;
        lastWorldClearFlags = gameplayClearFlags;
    }
    private void LateUpdate() {
        bool menuVisible = menuRoot != null && menuRoot.activeInHierarchy &&
            GameFlowController.Instance != null && (GameFlowController.Instance.CurrentState == GameState.Ready ||
            GameFlowController.Instance.CurrentState == GameState.Inventory);
        if (!menuVisible) { RestoreBackdrop(); return; }
        if (mainCamera == null) return;
        // Runs after DepthBackgroundController; preserve the color it would use in the world.
        if (mainCamera.backgroundColor != menuBackgroundColor) lastWorldBackground = mainCamera.backgroundColor;
        if (!backdropApplied) lastWorldClearFlags = gameplayClearFlags;
        mainCamera.clearFlags = CameraClearFlags.SolidColor;
        mainCamera.backgroundColor = menuBackgroundColor;
        backdropApplied = true;
    }
    public bool TryPlay(Action completed, Action canceled, Action beginCameraBlend = null) {
        if (busy || !isActiveAndEnabled || playerPreview == null || background == null ||
            menuRoot == null || !menuRoot.activeInHierarchy) return false;
        Capture();
        onFinished = completed; onCanceled = canceled; busy = true;
        if (playButton != null) playButton.interactable = false;
        if (shopButton != null) shopButton.interactable = false;
        if (menuInputGroup != null) { menuInputGroup.interactable = false; menuInputGroup.blocksRaycasts = true; }
        canvasRect=(RectTransform)background.GetComponentInParent<Canvas>().rootCanvas.transform;
        Vector2 landingAnchor=previewPosition+Vector2.down*Mathf.Max(anticipationDistance,dropDistance);
        if(gameplayPlayer && gameplayCamera){
            Vector2 start=PreviewCanvasCenter();
            Vector2 next=Vector2.Lerp(start,GameplayCanvasPoint(),.65f);
            landingAnchor=AnchorForCanvasPoint(next);
        }
        Vector2 dropCanvasPoint=Vector2.zero;
        float anticipation = Mathf.Max(0f, anticipationDuration);
        float drop = Mathf.Max(.01f, dropDuration);
        float descend = Mathf.Max(.01f, descendDuration);
        sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDestroy);
        if (anticipation > 0f) {
            sequence.Append(playerPreview.DOAnchorPos(previewPosition + Vector2.down * anticipationDistance, anticipation).SetEase(Ease.InSine));
            if (CanMoveFloor()) sequence.Join(optionalFloor.DOAnchorPos(floorPosition + Vector2.down * anticipationDistance, anticipation).SetEase(Ease.InSine));
        }
        sequence.Append(playerPreview.DOAnchorPos(landingAnchor, drop).SetEase(dropCurve));
        if (CanMoveFloor()) sequence.Join(optionalFloor.DOAnchorPos(floorPosition + Vector2.down * Mathf.Max(anticipationDistance, dropDistance), drop).SetEase(dropCurve));
        float phaseC = anticipation + drop;
        sequence.AppendCallback(()=>{dropCanvasPoint=PreviewCanvasCenter();beginCameraBlend?.Invoke();});
        sequence.Append(background.DOAnchorPos(backgroundPosition + Vector2.up * backgroundMoveDistance, descend).SetEase(descendCurve));
        sequence.Join(background.DOScale(backgroundScale * SafeBackgroundScale(), descend).SetEase(descendCurve));
        if(gameplayPlayer && gameplayCamera)sequence.Join(DOTween.To(()=>0f,t=>{
            // BG moves first; reproject into its new space so the authored RawImage lands on the real player.
            if(playerPreview.IsChildOf(background)){
                float factor=background.localScale.x/Mathf.Max(.0001f,backgroundScale.x);
                playerPreview.localScale=previewScale/Mathf.Max(.0001f,factor);
            }
            playerPreview.anchoredPosition=AnchorForCanvasPoint(Vector2.Lerp(dropCanvasPoint,GameplayCanvasPoint(),t));
        },1f,descend).SetEase(descendCurve));
        if(backgroundGroup){float crossfade=Mathf.Min(backgroundCrossfadeDuration,descend);
            sequence.Insert(phaseC+descend-crossfade,backgroundGroup.DOFade(0f,crossfade));}
        float startFade = phaseC + Mathf.Clamp(fadeDelay, 0f, descend - .001f);
        float fadeTime = Mathf.Min(Mathf.Max(.01f, fadeDuration), phaseC + descend - startFade);
        for (int i = 0; i < fadeTargets.Length; i++)
            if (fadeTargets[i] != null) sequence.Insert(startFade, fadeTargets[i].DOFade(0f, fadeTime).SetEase(Ease.InSine));
        sequence.OnComplete(() => {
            sequence = null;
            busy = false;
            var callback = onFinished;
            var canceledCallback = onCanceled;
            onFinished = null; onCanceled = null;
            if (GameFlowController.Instance == null || GameFlowController.Instance.CurrentState != GameState.Ready) {
                RestoreVisuals(); RestoreBackdrop(); canceledCallback?.Invoke(); return;
            }
            callback?.Invoke();
        });
        return true;
    }
    private bool CanMoveFloor() => optionalFloor != null && optionalFloor != playerPreview && optionalFloor != background &&
        !playerPreview.IsChildOf(optionalFloor) && !optionalFloor.IsChildOf(playerPreview);
    private void Capture() {
        previewPosition = playerPreview.anchoredPosition; previewScale = playerPreview.localScale;
        backgroundPosition = background.anchoredPosition; backgroundScale = background.localScale;
        if (optionalFloor != null) { floorPosition = optionalFloor.anchoredPosition; floorScale = optionalFloor.localScale; }
        playInteractable = playButton != null && playButton.interactable;
        shopInteractable = shopButton != null && shopButton.interactable;
        if (menuInputGroup != null) { inputInteractable = menuInputGroup.interactable; inputBlocksRaycasts = menuInputGroup.blocksRaycasts; }
        int count = menuButtonGroups != null ? menuButtonGroups.Length : 0;
        fadeTargets = new CanvasGroup[count + (titleLogo != null ? 1 : 0)];
        originalAlpha = new float[fadeTargets.Length];
        for (int i = 0; i < count; i++) fadeTargets[i] = menuButtonGroups[i];
        if (titleLogo != null) fadeTargets[count] = titleLogo;
        for (int i = 0; i < fadeTargets.Length; i++) {
            for (int j = 0; j < i; j++) if (fadeTargets[i] == fadeTargets[j]) { fadeTargets[i] = null; break; }
            if (fadeTargets[i] != null) originalAlpha[i] = fadeTargets[i].alpha;
        }
        if(backgroundGroup)backgroundAlpha=backgroundGroup.alpha;
        hasSnapshot = true;
    }
    private Vector2 PreviewCanvasCenter() {
        return canvasRect.InverseTransformPoint(playerPreview.TransformPoint(playerPreview.rect.center));
    }
    private Vector2 AnchorForCanvasPoint(Vector2 point) {
        var parent=playerPreview.parent;
        Vector3 destination=parent.InverseTransformPoint(canvasRect.TransformPoint(point));
        Vector3 center=parent.InverseTransformPoint(playerPreview.TransformPoint(playerPreview.rect.center));
        return playerPreview.anchoredPosition+(Vector2)(destination-center);
    }
    private Vector2 GameplayCanvasPoint() {
        var state=gameplayCamera.State;
        Vector3 delta=gameplayPlayer.position-state.FinalPosition;
        Quaternion inverse=Quaternion.Inverse(state.FinalOrientation);
        Vector3 local=inverse*delta;
        float height=Mathf.Max(.001f,state.Lens.OrthographicSize*2);
        float aspect=mainCamera?mainCamera.aspect:Screen.width/(float)Mathf.Max(1,Screen.height);
        Vector2 viewport=new Vector2(.5f+local.x/(height*aspect),.5f+local.y/height);
        Rect rect=canvasRect.rect;
        return new Vector2(rect.xMin+rect.width*viewport.x,rect.yMin+rect.height*viewport.y);
    }
    private float SafeBackgroundScale() {
        float result = Mathf.Max(1f, backgroundScaleMultiplier);
        var canvas = background.GetComponentInParent<Canvas>();
        var parent = background.parent as RectTransform;
        if (canvas == null || parent == null) return result;
        background.GetWorldCorners(corners);
        Vector3 low = parent.InverseTransformPoint(corners[0]), high = parent.InverseTransformPoint(corners[2]);
        Vector2 center = new Vector2((low.x + high.x) * .5f, (low.y + high.y) * .5f + backgroundMoveDistance);
        float width = Mathf.Abs(high.x - low.x), height = Mathf.Abs(high.y - low.y);
        ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
        low = parent.InverseTransformPoint(corners[0]); high = parent.InverseTransformPoint(corners[2]);
        if (width > .01f) result = Mathf.Max(result, 2f * Mathf.Max(Mathf.Abs(low.x - center.x), Mathf.Abs(high.x - center.x)) / width);
        if (height > .01f) result = Mathf.Max(result, 2f * Mathf.Max(Mathf.Abs(low.y - center.y), Mathf.Abs(high.y - center.y)) / height);
        return result + .005f;
    }
    public void FinishForGameplay() {
        RestoreVisuals(); RestoreBackdrop();
    }
    public void CancelAndRestore() {
        var canceled = busy ? onCanceled : null;
        onFinished = null; onCanceled = null; busy = false;
        sequence?.Kill(); sequence = null;
        RestoreVisuals(); RestoreBackdrop();
        canceled?.Invoke();
    }
    private void RestoreVisuals() {
        if (!hasSnapshot) return;
        hasSnapshot = false;
        if (playerPreview != null) { playerPreview.anchoredPosition = previewPosition; playerPreview.localScale = previewScale; }
        if(backgroundGroup)backgroundGroup.alpha=backgroundAlpha;
        if (background != null) { background.anchoredPosition = backgroundPosition; background.localScale = backgroundScale; }
        if (optionalFloor != null) { optionalFloor.anchoredPosition = floorPosition; optionalFloor.localScale = floorScale; }
        if (playButton != null) playButton.interactable = playInteractable;
        if (shopButton != null) shopButton.interactable = shopInteractable;
        if (menuInputGroup != null) { menuInputGroup.interactable = inputInteractable; menuInputGroup.blocksRaycasts = inputBlocksRaycasts; }
        for (int i = 0; i < fadeTargets.Length; i++) if (fadeTargets[i] != null) fadeTargets[i].alpha = originalAlpha[i];
    }
    private void RestoreBackdrop() {
        if (!backdropApplied || mainCamera == null) return;
        backdropApplied = false;
        mainCamera.backgroundColor = lastWorldBackground;
        mainCamera.clearFlags = lastWorldClearFlags;
    }
    private void OnDisable() { CancelAndRestore(); }
}
