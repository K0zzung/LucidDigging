using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class TutorialManager : MonoBehaviour {
    public const string CompletionKey="LucidDigging_TutorialCompleted_v1";
    private const string ProgressKey="LucidDigging_TutorialProgress_v2";
    private const string PartsKey="LucidDigging_TutorialParts_v3";
    private const string ReturnedKey="LucidDigging_TutorialReturned_v3";
    public static TutorialManager Instance {get;private set;}
    public static bool BlocksGameplay => Instance!=null && Instance.ownsPause;
    public static bool BlocksCardSelection => Instance!=null && Instance.isActiveAndEnabled && Instance.running && Instance.CardStage && !Instance.choosingCard && !Instance.Done(TutorialStage.CardGrowth);
    [SerializeField] private TutorialStep[] steps;
    [SerializeField] private SpotlightOverlay overlay;
    [SerializeField] private TutorialPanel panel;
    [SerializeField] private HUDController hud;
    [SerializeField] private PlayerGridController player;
    [SerializeField] private RunInventoryPanel inventory;
    [SerializeField] private RunCardSelectionUI cards;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private ShopPanelController shop;
    [SerializeField] private RectTransform shopButton;
    [Header("Additional tutorial stages")]
    [SerializeField] private TutorialStep monsterStep=new TutorialStep {stage=TutorialStage.MonsterExperience,title="몬스터와 경험치",description="몬스터를 처치하면 경험치를 얻습니다. HP 바 아래 경험치가 가득 차면 레벨이 오르고 카드를 선택합니다.",pauseGameplay=true};
    [SerializeField] private TutorialStep bonusesStep=new TutorialStep {stage=TutorialStage.CardBonuses,title="이번 탐험의 카드 강화",description="Tab을 열고 ‘카드 강화’ 탭을 눌러 보세요. 선택한 카드로 얻은 누적 효과와 감소 효과를 확인할 수 있습니다."};
    [SerializeField] private TutorialStep shopStep=new TutorialStep {stage=TutorialStage.ShopOpen,title="꿈에서 가져온 힘",description="상점을 눌러 영구 강화를 확인해 보세요. 탐험에서 모은 재료로 다음 탐험을 준비할 수 있습니다."};
    [SerializeField] private TutorialStep materialsStep=new TutorialStep {stage=TutorialStage.ShopMaterials,title="강화 재료",description="위쪽 숫자는 보유한 강화 재료입니다. 강화마다 필요한 재료의 색과 수량이 다릅니다. 장비 강화는 분홍 재료를 사용합니다."};
    [SerializeField] private TutorialStep upgradeStep=new TutorialStep {stage=TutorialStage.ShopUpgrade,title="영구 강화",description="강화 버튼 위에서 비용과 강화 후 수치를 확인하세요. 재료가 충분하면 구매할 수 있고 강화는 다음 탐험에도 유지됩니다. 지금 구매하지 않아도 됩니다."};
    private GameFlowController flow;
    private EnemyManager enemies;
    private EnemyBase visibleMonster;
    private bool running,ownsPause,choosingCard,hasRunCard;
    private float previousScale,nextMonsterScan;
    private int index,attackBaseline,enteredFrame,completedParts;
    private Vector3Int startCell;
    private TutorialStage Stage => steps[index].stage;
    private bool CardStage => steps!=null && index<steps.Length && Stage==TutorialStage.CardGrowth;
    private bool ShopStage => Stage==TutorialStage.ShopOpen || Stage==TutorialStage.ShopMaterials || Stage==TutorialStage.ShopUpgrade;
    private void Awake() {
        Instance=this;overlay.Show(false);
        var sequence=new List<TutorialStep>(steps ?? new TutorialStep[0]);
        foreach(var step in sequence)
            if(step.stage==TutorialStage.Shield && step.description!=null)
                step.description=step.description.Replace("남은 시간은 HP 바 아래에 표시됩니다.","남은 시간은 체력 바 위에 표시됩니다.");
        Add(sequence,monsterStep);Add(sequence,bonusesStep);Add(sequence,shopStep);Add(sequence,materialsStep);Add(sequence,upgradeStep);
        steps=sequence.ToArray();
    }
    private static void Add(List<TutorialStep> list,TutorialStep step) {if(!list.Exists(s=>s.stage==step.stage))list.Add(step);}
    private int Index(TutorialStage stage) {for(int i=0;i<steps.Length;i++)if(steps[i].stage==stage)return i;return -1;}
    private void Start() {
        flow=GameFlowController.Instance;enemies=FindObjectOfType<EnemyManager>();
        if(shop==null)shop=FindObjectOfType<ShopPanelController>(true);
        if(shopButton==null) {var menu=FindObjectOfType<MainMenuPlayTransition>(true);if(menu!=null)shopButton=menu.TutorialShopButton;}
        LoadProgress();
        panel.Bind(Next,Skip);
        if(cards!=null)cards.OnCardSelected+=CardSelected;
    }
    // Persist menu eligibility independently from gameplay/card progress.
    public static void NotifyReturnedToMenu() {
        PlayerPrefs.SetInt(ReturnedKey,1);PlayerPrefs.Save();
    }
    private bool Done(TutorialStage stage) => (completedParts & (1 << (int)stage))!=0;
    private void LoadProgress() {
        if(!PlayerPrefs.HasKey(PartsKey)) {
            int old=PlayerPrefs.GetInt(ProgressKey,0);
            foreach(var step in steps) {
                bool shopPart=step.stage==TutorialStage.ShopOpen || step.stage==TutorialStage.ShopMaterials || step.stage==TutorialStage.ShopUpgrade;
                if(PlayerPrefs.GetInt(CompletionKey,0)!=0 || (!shopPart && (old>=2 || (old==1 && step.stage!=TutorialStage.CardBonuses))))
                    completedParts|=1 << (int)step.stage;
            }
            PlayerPrefs.SetInt(PartsKey,completedParts);
            if(old==3)PlayerPrefs.SetInt(ReturnedKey,1);
            PlayerPrefs.Save();
        } else completedParts=PlayerPrefs.GetInt(PartsKey,0);
    }
    private void MarkDone(TutorialStage stage) {
        completedParts|=1 << (int)stage;
        PlayerPrefs.SetInt(PartsKey,completedParts);
        bool all=true;foreach(var step in steps)if(!Done(step.stage)){all=false;break;}
        PlayerPrefs.SetInt(CompletionKey,all?1:0);PlayerPrefs.Save();
    }
    private bool CanStartGameplay() {
        if(flow.CurrentState!=GameState.Playing || hud==null || !hud.IsGameplayHUDReady || player.IsActionInProgress)return false;
        var brain=gameCamera!=null?gameCamera.GetComponent<CinemachineBrain>():null;
        return brain==null || !brain.IsBlending;
    }
    private void Begin(TutorialStage stage) {index=Index(stage);if(index<0)return;running=true;Enter();}
    private void FinishPart() {MarkDone(Stage);Hide();running=false;}
    private void Update() {
        if(flow==null || player==null || steps==null || steps.Length==0)return;
        if(flow.CurrentState==GameState.GameOver) {Hide();running=false;hasRunCard=false;return;}
        if(flow.CurrentState==GameState.Ready || flow.CurrentState==GameState.Inventory) {
            if(running && !ShopStage){Hide();running=false;}
            if(PlayerPrefs.GetInt(ReturnedKey,0)==0)return;
            if(!running) {
                if(shop!=null && shop.IsOpen) {
                    if(!Done(TutorialStage.ShopOpen))MarkDone(TutorialStage.ShopOpen);
                    if(!Done(TutorialStage.ShopMaterials))Begin(TutorialStage.ShopMaterials);
                    else if(!Done(TutorialStage.ShopUpgrade))Begin(TutorialStage.ShopUpgrade);
                } else if(!Done(TutorialStage.ShopOpen) && shopButton!=null && shopButton.gameObject.activeInHierarchy)Begin(TutorialStage.ShopOpen);
            }
            if(!running)return;
            if(Stage==TutorialStage.ShopOpen) {
                overlay.Show(true);panel.AllowNext(false);
                if(shop!=null && shop.IsOpen)FinishPart();
            } else if(shop==null || !shop.IsOpen) {Hide();running=false;}
            else overlay.Show(true);
            return;
        }
        if(running && ShopStage){Hide();running=false;}
        if(flow.CurrentState==GameState.Paused) {Hide();return;}
        if(flow.CurrentState!=GameState.Playing && flow.CurrentState!=GameState.LevelUpSelection) {Hide();return;}
        if(cards!=null && cards.IsOpen) {
            if(!Done(TutorialStage.CardGrowth)) {
                if(!running || !CardStage)Begin(TutorialStage.CardGrowth);
                if(!choosingCard) {overlay.Show(true);panel.Present(steps[index],true,"카드 선택하기");}
            } else overlay.Show(false);
            return;
        }
        if(running && CardStage) {Hide();running=false;}
        if(!CanStartGameplay() && !ownsPause)return;
        if(!Done(TutorialStage.MonsterExperience) && !ownsPause && !player.IsActionInProgress && Time.unscaledTime>=nextMonsterScan) {
            nextMonsterScan=Time.unscaledTime+.2f;
            visibleMonster=enemies!=null?enemies.FindVisibleMonster(gameCamera):null;
            if(visibleMonster!=null)Begin(TutorialStage.MonsterExperience);
        }
        if(!running) {
            foreach(var step in steps) {
                if(step.stage==TutorialStage.CardGrowth || step.stage==TutorialStage.CardBonuses || step.stage==TutorialStage.MonsterExperience ||
                    step.stage==TutorialStage.ShopOpen || step.stage==TutorialStage.ShopMaterials || step.stage==TutorialStage.ShopUpgrade || Done(step.stage))continue;
                Begin(step.stage);break;
            }
            if(!running && hasRunCard && !Done(TutorialStage.CardBonuses))Begin(TutorialStage.CardBonuses);
        }
        if(!running){overlay.Show(false);return;}
        if(Stage==TutorialStage.MonsterExperience && (visibleMonster==null || visibleMonster.IsDead)) {Hide();running=false;return;}
        overlay.Show(true);
        if(steps[index].pauseGameplay && !player.IsActionInProgress)Pause();
        if(Time.frameCount>enteredFrame && !player.IsActionInProgress &&
            ((Stage==TutorialStage.Movement && player.CurrentCell!=startCell) || (Stage==TutorialStage.Combat && player.NormalAttackSequence!=attackBaseline)))Next();
        if(running && Stage==TutorialStage.Inventory)panel.AllowNext(inventory!=null && inventory.IsDrawerOpen);
        if(running && Stage==TutorialStage.CardBonuses)panel.AllowNext(inventory!=null && inventory.IsCardBonusesPageOpen);
    }
    private void LateUpdate() {
        if(!running || !overlay.gameObject.activeSelf)return;
        var step=steps[index];RectTransform target=step.target,extra=null;Transform world=null;
        if(Stage==TutorialStage.Movement || Stage==TutorialStage.Combat)world=player.transform;
        if(Stage==TutorialStage.MonsterExperience && visibleMonster!=null)world=visibleMonster.transform;
        if((Stage==TutorialStage.Inventory || Stage==TutorialStage.CardBonuses) && inventory!=null)target=inventory.IsDrawerOpen?inventory.DrawerRect:inventory.HandleRect;
        if(CardStage) {target=cards.TutorialRect;extra=cards.TutorialLastRect;}
        if(Stage==TutorialStage.ShopOpen)target=shopButton;
        if(Stage==TutorialStage.ShopMaterials && shop!=null) {target=shop.TutorialCurrencyFirst;extra=shop.TutorialCurrencyLast;}
        if(Stage==TutorialStage.ShopUpgrade && shop!=null)target=shop.TutorialUpgradeButton;
        RectTransform skillPanelAnchor=null;
        if(Stage==TutorialStage.Dash || Stage==TutorialStage.Shield || Stage==TutorialStage.Shockwave) {
            int dashIndex=Index(TutorialStage.Dash);
            if(dashIndex>=0)skillPanelAnchor=steps[dashIndex].target;
        }
        overlay.Focus(target,world,gameCamera,step.pauseGameplay || CardStage || Stage==TutorialStage.ShopMaterials || Stage==TutorialStage.ShopUpgrade,Stage==TutorialStage.Combat,extra,skillPanelAnchor);
    }
    private void Enter() {
        ReleasePause();choosingCard=false;enteredFrame=Time.frameCount;
        startCell=player.CurrentCell;attackBaseline=player.NormalAttackSequence;UiNumberShortcuts.BlockThisFrame();
        var step=steps[index];
        if(step.pauseGameplay && flow.CurrentState==GameState.Playing && !player.IsActionInProgress)Pause();
        bool interactive=Stage==TutorialStage.Movement || Stage==TutorialStage.Combat || Stage==TutorialStage.Inventory || Stage==TutorialStage.CardBonuses || Stage==TutorialStage.ShopOpen;
        panel.Present(step,!interactive,Stage==TutorialStage.CardBonuses?"확인":Stage==TutorialStage.ShopUpgrade?"완료":"다음");
        overlay.Show(!CardStage || (cards!=null && cards.IsOpen));
    }
    public void Next() {
        if(!running || Time.frameCount<=enteredFrame)return;
        if(Stage==TutorialStage.Inventory && (inventory==null || !inventory.IsDrawerOpen))return;
        if(Stage==TutorialStage.CardBonuses && (inventory==null || !inventory.IsCardBonusesPageOpen))return;
        if(Stage==TutorialStage.ShopOpen)return;
        if(Stage==TutorialStage.Movement && player.CurrentCell==startCell)return;
        if(Stage==TutorialStage.Combat && player.NormalAttackSequence==attackBaseline)return;
        if(CardStage) {choosingCard=true;overlay.Show(false);UiNumberShortcuts.BlockThisFrame();return;}
        FinishPart();
    }
    private void CardSelected(RunCardData card) {
        hasRunCard=true;
        if(running && CardStage)FinishPart();
    }
    // A skipped part is resolved independently; later parts remain pending.
    public void Skip() {
        if(!running)return;
        UiNumberShortcuts.BlockThisFrame();FinishPart();
    }
    [ContextMenu("다음 플레이에서 튜토리얼 다시 보기")]
    public void Replay() {
        Hide();running=false;completedParts=0;hasRunCard=false;
        PlayerPrefs.SetInt(PartsKey,0);PlayerPrefs.SetInt(ReturnedKey,0);
        PlayerPrefs.SetInt(CompletionKey,0);PlayerPrefs.SetInt(ProgressKey,0);PlayerPrefs.Save();
    }
    private void Pause() {if(ownsPause || Time.timeScale<=0f)return;previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;}
    private void ReleasePause() {if(!ownsPause)return;ownsPause=false;Time.timeScale=previousScale;UiNumberShortcuts.BlockThisFrame();}
    private void Hide() {ReleasePause();overlay.Show(false);}
    private void OnDisable() {ReleasePause();if(overlay!=null)overlay.Show(false);}
    private void OnDestroy() {ReleasePause();if(cards!=null)cards.OnCardSelected-=CardSelected;if(Instance==this)Instance=null;}
#if UNITY_EDITOR
    public void Configure(TutorialStep[] sequence,SpotlightOverlay view,TutorialPanel textPanel,HUDController gameHud,PlayerGridController actor,RunInventoryPanel drawer,RunCardSelectionUI cardUI,Camera camera) {
        steps=sequence;overlay=view;panel=textPanel;hud=gameHud;player=actor;inventory=drawer;cards=cardUI;gameCamera=camera;
    }
#endif
}
