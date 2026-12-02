using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Connects the artist-authored panel and the existing equipped-player preview.
public sealed class ShopPanelController : MonoBehaviour {
    [Header("Existing scene panel")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Button closeButton,buyButton;
    [SerializeField] private Button[] tabButtons;
    [SerializeField] private Sprite selectedTabSprite,unselectedTabSprite;
    [SerializeField] private GameObject[] contentRoots;
    [SerializeField] private Button[] statButtons;
    [SerializeField] private Button[] menuButtons;
    [Header("Existing currency and information TMPs")]
    [SerializeField] private TMP_Text pinkText,blueText,yellowText,titleText,currentLevelText,nextLevelText;
    [SerializeField] private TMP_Text currentStatLabel,nextStatLabel,currentValueText,nextValueText,costText,buyText;
    [SerializeField] private TMP_Text hpLevelText,defLevelText;
    [SerializeField] private Image costIcon,selectedStatIcon;
    [SerializeField] private Sprite blueCurrency,yellowCurrency,hpIcon,defIcon;
    [Header("UI-only player portrait")]
    [SerializeField] private RawImage playerPreview;
    [SerializeField] private Sprite playerSprite;
    [SerializeField] private Camera previewCamera;
    [Header("Slide")]
    [SerializeField,Min(.05f)] private float slideDuration=.35f;
    private Vector2 openPosition;
    private Tween slide;
    private Color[] tabColors,statColors;
    private bool[] menuStates;
    private bool initialized,bound,showing,transitioning;
    private int selectedTab,selectionFrame=-1;
    private PermanentUpgradeType selectedStat=PermanentUpgradeType.HP;
    private readonly Vector3[] corners=new Vector3[4];
    private CurrencyManager currency;
    private PermanentUpgradeManager upgrades;
    private ShopEquipmentPanel[] equipmentPanels;
    private ShopSkillPanel[] skillPanels;
    private RectTransform bottomPreview;
    private Vector2 previewReferenceSize,lastPreviewPanelSize;
    private Vector3 previewReferenceScale;
    public bool IsOpen => showing && !transitioning && panel!=null && panel.gameObject.activeInHierarchy && isActiveAndEnabled;
    public RectTransform TutorialCurrencyFirst => pinkText != null ? pinkText.rectTransform : null;
    public RectTransform TutorialCurrencyLast => yellowText != null ? yellowText.rectTransform : null;
    public RectTransform TutorialUpgradeButton => buyButton != null ? buyButton.transform as RectTransform : null;
    public bool IsShowing => showing || transitioning;
    public bool IsEquipmentTabOpen => IsOpen && selectedTab==1;
    public bool IsSkillTabOpen => IsOpen && selectedTab==2;
    private void Awake(){Initialize();}
    private void Start(){Bind();Refresh();}
    private void OnEnable(){if(initialized)Bind();}
    private void Initialize() {
        if(initialized)return;
        if(panel==null || panelGroup==null || closeButton==null || buyButton==null || menuButtons==null ||
            tabButtons==null || tabButtons.Length!=3 || statButtons==null || statButtons.Length!=2 ||
            System.Array.Exists(tabButtons,b=>b==null || b.image==null) || System.Array.Exists(statButtons,b=>b==null || b.image==null) ||
            contentRoots==null || contentRoots.Length!=3 || pinkText==null || blueText==null || yellowText==null ||
            titleText==null || currentLevelText==null || nextLevelText==null || currentStatLabel==null || nextStatLabel==null ||
            currentValueText==null || nextValueText==null || costText==null || buyText==null || hpLevelText==null || defLevelText==null ||
            costIcon==null || selectedStatIcon==null) {
            Debug.LogError("[ShopPanel] Missing authored scene references.",this);enabled=false;return;
        }
        openPosition=panel.anchoredPosition;
        tabColors=Capture(tabButtons);statColors=Capture(statButtons);
        menuStates=new bool[menuButtons.Length];
        for(int i=0;i<3;i++){int index=i;tabButtons[i].onClick.AddListener(()=>SelectTab(index));}
        statButtons[0].onClick.AddListener(()=>SelectStat(PermanentUpgradeType.HP));
        statButtons[1].onClick.AddListener(()=>SelectStat(PermanentUpgradeType.Defense));
        closeButton.onClick.AddListener(Close);buyButton.onClick.AddListener(Buy);
        // Only controls and the panel's own modal surface participate in raycasting.
        foreach(var text in panel.GetComponentsInChildren<TMP_Text>(true))text.raycastTarget=false;
        if(costIcon!=null)costIcon.raycastTarget=false;
        if(selectedStatIcon!=null)selectedStatIcon.raycastTarget=false;
        equipmentPanels=panel.GetComponentsInChildren<ShopEquipmentPanel>(true);
        skillPanels=panel.GetComponentsInChildren<ShopSkillPanel>(true);
        CaptureBottomPreviewLayout();
        ConfigurePlayerPreview();
        initialized=true;panelGroup.interactable=false;panelGroup.blocksRaycasts=false;
        panel.anchoredPosition=ClosedPosition();
        panel.gameObject.SetActive(false);
    }
    private void CaptureBottomPreviewLayout() {
        if(panel==null || previewCamera==null || previewCamera.targetTexture==null)return;
        foreach(var image in panel.GetComponentsInChildren<RawImage>(true)) {
            // The separate portrait under the shop content, not the stat-card portrait.
            if(image.transform.parent!=panel || image.texture!=previewCamera.targetTexture)continue;
            bottomPreview=image.rectTransform;break;
        }
        if(bottomPreview==null || panel.rect.width<=0f || panel.rect.height<=0f)return;
        previewReferenceSize=lastPreviewPanelSize=panel.rect.size;
        previewReferenceScale=bottomPreview.localScale;
        Vector3 point=bottomPreview.localPosition;
        Vector2 anchor=new Vector2((point.x-panel.rect.xMin)/panel.rect.width,(point.y-panel.rect.yMin)/panel.rect.height);
        bottomPreview.anchorMin=bottomPreview.anchorMax=anchor;
        bottomPreview.anchoredPosition=Vector2.zero;
    }
    private void LateUpdate() {
        if(bottomPreview==null || panel==null || !panel.gameObject.activeInHierarchy || panel.rect.size==lastPreviewPanelSize)return;
        lastPreviewPanelSize=panel.rect.size;
        if(previewReferenceSize.x<=0f || previewReferenceSize.y<=0f)return;
        float scale=Mathf.Min(panel.rect.width/previewReferenceSize.x,panel.rect.height/previewReferenceSize.y);
        bottomPreview.localScale=new Vector3(previewReferenceScale.x*scale,previewReferenceScale.y*scale,previewReferenceScale.z);
    }
    private void ConfigurePlayerPreview() {
        if(playerPreview==null)return;
        playerPreview.raycastTarget=false;
        // This is the same persistent RenderTexture as the existing menu preview.
        // Its PlayerWeaponVisual follows the active sword/pickaxe automatically.
        if(previewCamera==null || previewCamera.targetTexture==null)return;
        playerPreview.texture=previewCamera.targetTexture;
        var previewPlayer=GameObject.Find("Preview_Player");
        if(previewPlayer==null)return;
        foreach(var body in previewPlayer.GetComponentsInChildren<SpriteRenderer>(true)) {
            if(body.gameObject.name!="Body" || body.sprite==null)continue;
            var bounds=body.bounds;
            var bottom=previewCamera.WorldToViewportPoint(bounds.center-Vector3.up*bounds.extents.y);
            var top=previewCamera.WorldToViewportPoint(bounds.center+Vector3.up*bounds.extents.y);
            var center=previewCamera.WorldToViewportPoint(bounds.center);
            float height=top.y-bottom.y;
            var rect=playerPreview.rectTransform.rect;
            if(height>.001f && rect.height>.001f) {
                float width=height*rect.width/rect.height;
                playerPreview.uvRect=new Rect(center.x-width*.5f,center.y-height*.5f,width,height);
            }
            break;
        }
    }
    private Color[] Capture(Button[] buttons) {
        var colors=new Color[buttons.Length];
        for(int i=0;i<buttons.Length;i++) {
            colors[i]=buttons[i].image.color;
            // Tint uses cached artist colors, not Button ColorBlock multiplication.
            buttons[i].transition=Selectable.Transition.None;
        }
        return colors;
    }
    private void Bind() {
        if(bound)return;
        currency=CurrencyManager.Instance;upgrades=PermanentUpgradeManager.Instance;
        if(currency==null || upgrades==null)return;
        currency.OnCurrencyChanged+=CurrencyChanged;upgrades.OnUpgradeLevelChanged+=UpgradeChanged;bound=true;
    }
    private void Unbind() {
        if(!bound)return;
        if(currency!=null)currency.OnCurrencyChanged-=CurrencyChanged;
        if(upgrades!=null)upgrades.OnUpgradeLevelChanged-=UpgradeChanged;
        bound=false;
    }
    public void Open() {
        if(!initialized)Initialize();
        if(!initialized || showing || transitioning)return;
        var flow=GameFlowController.Instance;
        if(flow==null || (flow.CurrentState!=GameState.Ready && flow.CurrentState!=GameState.Inventory))return;
        Bind();if(!bound)return;
        ConfigurePlayerPreview();
        slide?.Kill();showing=true;transitioning=true;
        for(int i=0;i<menuButtons.Length;i++)if(menuButtons[i]!=null){menuStates[i]=menuButtons[i].interactable;menuButtons[i].interactable=false;}
        panel.gameObject.SetActive(true);panel.SetAsLastSibling();
        panelGroup.interactable=false;panelGroup.blocksRaycasts=true;
        panel.anchoredPosition=ClosedPosition();
        selectedTab=0;selectedStat=PermanentUpgradeType.HP;
        flow.SetState(GameState.Inventory);ApplySelection();Refresh();RefreshHiddenTabs();
        slide=panel.DOAnchorPos(openPosition,slideDuration).SetUpdate(true).SetEase(Ease.OutCubic).OnComplete(()=>{
            slide=null;transitioning=false;panelGroup.interactable=true;Refresh();
        });
    }
    private Vector2 ClosedPosition() {
        var canvas=panel.GetComponentInParent<Canvas>(true);
        if(canvas==null)return panel.anchoredPosition;
        var canvasRect=(RectTransform)canvas.rootCanvas.transform;
        canvasRect.GetWorldCorners(corners);
        float canvasTop=panel.parent.InverseTransformPoint(corners[1]).y;
        panel.GetWorldCorners(corners);
        float panelBottom=panel.parent.InverseTransformPoint(corners[0]).y;
        return panel.anchoredPosition+Vector2.up*Mathf.Max(0f,canvasTop-panelBottom+20f);
    }
    public void Close() {
        if(!initialized || (!showing && !transitioning))return;
        slide?.Kill();showing=false;transitioning=true;
        panelGroup.interactable=false;panelGroup.blocksRaycasts=true;Refresh();
        slide=panel.DOAnchorPos(ClosedPosition(),slideDuration).SetUpdate(true).SetEase(Ease.InCubic).OnComplete(()=>{
            slide=null;FinishClose(true);
        });
    }
    private void FinishClose(bool restoreMenu) {
        showing=transitioning=false;
        if(panel==null || panelGroup==null)return;
        panelGroup.interactable=false;panelGroup.blocksRaycasts=false;
        panel.anchoredPosition=ClosedPosition();panel.gameObject.SetActive(false);
        if(restoreMenu) {
            for(int i=0;i<menuButtons.Length;i++)if(menuButtons[i]!=null)menuButtons[i].interactable=menuStates[i];
            var flow=GameFlowController.Instance;
            if(flow!=null && flow.CurrentState==GameState.Inventory)flow.SetState(GameState.Ready);
        }
    }
    public void SelectTab(int index) {
        if(!IsOpen || index<0 || index>2)return;
        selectedTab=index;selectionFrame=Time.frameCount;ApplySelection();Refresh();
    }
    public void SelectStat(PermanentUpgradeType type) {
        if(!IsOpen || selectedTab!=0 || (type!=PermanentUpgradeType.HP && type!=PermanentUpgradeType.Defense))return;
        selectedStat=type;selectionFrame=Time.frameCount;ApplySelection();Refresh();
    }
    private void ApplySelection() {
        for(int i=0;i<3;i++) {
            var original=tabColors[i];tabButtons[i].image.color=i==selectedTab?original:new Color(.45f,.45f,.45f,original.a);
            if(selectedTabSprite!=null && unselectedTabSprite!=null)tabButtons[i].image.sprite=i==selectedTab?selectedTabSprite:unselectedTabSprite;
            if(contentRoots[i]!=null)contentRoots[i].SetActive(i==selectedTab);
        }
        for(int i=0;i<2;i++) {
            var original=statColors[i];bool selected=i==(selectedStat==PermanentUpgradeType.HP?0:1);
            statButtons[i].image.color=selected?original:new Color(.45f,.45f,.45f,original.a);
        }
    }
    private void UpgradeChanged(PermanentUpgradeType type,int level) {
        if(type==PermanentUpgradeType.HP)Set(hpLevelText,$"레벨 {level}");
        else if(type==PermanentUpgradeType.Defense)Set(defLevelText,$"레벨 {level}");
        if(type==selectedStat)RefreshSelectedStat();
    }
    private void CurrencyChanged() {
        if(!bound)return;
        RefreshCurrency();RefreshPurchaseState();
        if(selectedTab!=0)RefreshSelectedStat();
        RefreshHiddenTabs();
    }
    private void RefreshHiddenTabs() {
        if(equipmentPanels!=null)foreach(var content in equipmentPanels)if(content!=null)content.RefreshHidden();
        if(skillPanels!=null)foreach(var content in skillPanels)if(content!=null)content.RefreshHidden();
    }
    private void RefreshCurrency() {
        Set(pinkText,currency.GetCurrency(CurrencyType.Dash).ToString());
        Set(blueText,currency.GetCurrency(CurrencyType.Shockwave).ToString());
        Set(yellowText,currency.GetCurrency(CurrencyType.Shield).ToString());
    }
    public void Refresh() {
        if(!bound)return;
        RefreshCurrency();RefreshSelectedStat();
        Set(hpLevelText,$"레벨 {upgrades.GetLevel(PermanentUpgradeType.HP)}");
        Set(defLevelText,$"레벨 {upgrades.GetLevel(PermanentUpgradeType.Defense)}");
    }
    private void RefreshSelectedStat() {
        if(!bound)return;
        bool hp=selectedStat==PermanentUpgradeType.HP;
        int level=upgrades.GetLevel(selectedStat), value=upgrades.GetPermanentValue(selectedStat);
        Set(titleText,hp ? "체력 강화" : "방어력 강화");
        Set(currentLevelText,$"레벨 {level}");
        Set(nextLevelText,level==int.MaxValue ? "최대" : $"레벨 {(long)level+1}");
        Set(currentStatLabel,hp ? "현재 체력" : "현재 방어력");Set(nextStatLabel,"강화 후");
        Set(currentValueText,value.ToString());Set(nextValueText,upgrades.GetNextPermanentValue(selectedStat).ToString());
        costIcon.sprite=hp ? blueCurrency : yellowCurrency;selectedStatIcon.sprite=hp ? hpIcon : defIcon;
        Set(costText,level==int.MaxValue ? "최대" : $"x{upgrades.GetUpgradeCost(selectedStat)}");
        RefreshPurchaseState();
    }
    private void RefreshPurchaseState() {
        if(!bound)return;
        int level=upgrades.GetLevel(selectedStat),cost=upgrades.GetUpgradeCost(selectedStat);
        buyButton.interactable=IsOpen && selectedTab==0 && upgrades.CanUpgrade(selectedStat,upgrades.GetCurrencyType(selectedStat));
        Set(buyText,level==int.MaxValue ? "최대" : currency.GetCurrency(upgrades.GetCurrencyType(selectedStat))<cost ? "재화 부족" : "강화");
    }
    private static void Set(TMP_Text text,string value) {
        if(text!=null && text.text!=value)text.text=value;
    }
    public void Buy() {
        if(!IsOpen || selectedTab!=0 || Time.frameCount<=selectionFrame || upgrades==null || !buyButton.IsInteractable())return;
        if(!upgrades.TryUpgrade(selectedStat,upgrades.GetCurrencyType(selectedStat)))RefreshPurchaseState();
    }
    private void OnDisable(){Unbind();slide?.Kill();slide=null;if(initialized)FinishClose(showing || transitioning);}
    private void OnDestroy(){Unbind();slide?.Kill();}
}
