using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class TutorialManager : MonoBehaviour {
    public const string CompletionKey="LucidDigging_TutorialCompleted_v1";
    private const string ProgressKey="LucidDigging_TutorialProgress_v2";
    public static TutorialManager Instance {get;private set;}
    public static bool BlocksGameplay => Instance!=null && Instance.ownsPause;
    public static bool BlocksCardSelection => Instance!=null && Instance.isActiveAndEnabled && Instance.running && Instance.CardStage && !Instance.choosingCard;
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
    private bool running,finished,ownsPause,replayRequested,choosingCard,monsterTaught,silentShopWait;
    private float previousScale,nextMonsterScan;
    private int index,attackBaseline,returnIndex=-1,enteredFrame,checkpoint;
    private Vector3Int startCell;
    private TutorialStage Stage => steps[index].stage;
    private bool CardStage => steps!=null && index<steps.Length && Stage==TutorialStage.CardGrowth;
    private bool ShopStage => Stage==TutorialStage.ShopOpen || Stage==TutorialStage.ShopMaterials || Stage==TutorialStage.ShopUpgrade;
    private void Awake() {
        Instance=this;overlay.Show(false);
        var sequence=new List<TutorialStep>(steps ?? new TutorialStep[0]);
        Add(sequence,monsterStep);Add(sequence,bonusesStep);Add(sequence,shopStep);Add(sequence,materialsStep);Add(sequence,upgradeStep);
        steps=sequence.ToArray();
    }
    private static void Add(List<TutorialStep> list,TutorialStep step) {if(!list.Exists(s=>s.stage==step.stage))list.Add(step);}
    private int Index(TutorialStage stage) {for(int i=0;i<steps.Length;i++)if(steps[i].stage==stage)return i;return -1;}
    private void Start() {
        flow=GameFlowController.Instance;enemies=FindObjectOfType<EnemyManager>();
        if(shop==null)shop=FindObjectOfType<ShopPanelController>(true);
        if(shopButton==null) {var menu=FindObjectOfType<MainMenuPlayTransition>(true);if(menu!=null)shopButton=menu.TutorialShopButton;}
        checkpoint=PlayerPrefs.GetInt(ProgressKey,0);
        panel.Bind(Next,Skip);
        if(cards!=null)cards.OnCardSelected+=CardSelected;
    }
    // Both results-return and menu-return already converge on the existing scene retry.
    public static void NotifyReturnedToMenu() {
        int saved=PlayerPrefs.GetInt(ProgressKey,0);
        if(saved==2 || saved==1) {PlayerPrefs.SetInt(ProgressKey,saved==2?3:0);PlayerPrefs.Save();}
    }
    private void SaveCheckpoint(int value) {checkpoint=value;PlayerPrefs.SetInt(ProgressKey,value);PlayerPrefs.Save();}
    private void Update() {
        if(flow==null || player==null || steps==null || steps.Length==0)return;
        if(flow.CurrentState==GameState.GameOver) {Hide();running=false;return;}
        if(!running) {
            if(finished || (!replayRequested && PlayerPrefs.GetInt(CompletionKey,0)!=0))return;
            if(checkpoint==2)return;
            if(checkpoint==3) {
                if(shopButton==null || !shopButton.gameObject.activeInHierarchy)return;
                if(flow.CurrentState!=GameState.Ready && flow.CurrentState!=GameState.Inventory)return;
                running=true;index=Index(TutorialStage.ShopOpen);Enter();
            } else {
                if(flow.CurrentState!=GameState.Playing || hud==null || !hud.IsGameplayHUDReady || player.IsActionInProgress)return;
                var brain=gameCamera!=null?gameCamera.GetComponent<CinemachineBrain>():null;
                if(brain!=null && brain.IsBlending)return;
                running=true;index=checkpoint==1?Index(TutorialStage.CardBonuses):0;Enter();
            }
        }
        if(ShopStage) {
            if(flow.CurrentState!=GameState.Ready && flow.CurrentState!=GameState.Inventory) {Hide();return;}
            if(Stage==TutorialStage.ShopOpen) {
                overlay.Show(!silentShopWait);panel.AllowNext(false);
                if(shop!=null && shop.IsOpen) {index=Index(TutorialStage.ShopMaterials);Enter();}
            } else if(shop==null || !shop.IsOpen) {index=Index(TutorialStage.ShopOpen);Enter();}
            else overlay.Show(true);
            return;
        }
        if(flow.CurrentState==GameState.Paused) {Hide();return;}
        if(flow.CurrentState!=GameState.Playing && flow.CurrentState!=GameState.LevelUpSelection) {Hide();return;}
        // Observe the registered enemies in the gameplay camera, never a name or editor camera.
        if(flow.CurrentState==GameState.Playing && (cards==null || !cards.IsOpen) && !monsterTaught && Stage!=TutorialStage.MonsterExperience && !ownsPause && !player.IsActionInProgress && Time.unscaledTime>=nextMonsterScan) {
            nextMonsterScan=Time.unscaledTime+.2f;
            visibleMonster=enemies!=null?enemies.FindVisibleMonster(gameCamera):null;
            if(visibleMonster!=null) {returnIndex=index;index=Index(TutorialStage.MonsterExperience);monsterTaught=true;Enter();}
        }
        if(cards!=null && cards.IsOpen && !CardStage) {index=Index(TutorialStage.CardGrowth);returnIndex=-1;Enter();}
        if(CardStage) {
            if(cards==null || !cards.IsOpen) {overlay.Show(false);return;}
            if(!choosingCard) {overlay.Show(true);panel.Present(steps[index],true,"카드 선택하기");}
            return;
        }
        if(flow.CurrentState!=GameState.Playing)return;
        if(Stage==TutorialStage.MonsterExperience && visibleMonster==null) {Next();return;}
        overlay.Show(true);
        if(steps[index].pauseGameplay && !player.IsActionInProgress)Pause();
        if(Time.frameCount>enteredFrame && !player.IsActionInProgress &&
            ((Stage==TutorialStage.Movement && player.CurrentCell!=startCell) || (Stage==TutorialStage.Combat && player.NormalAttackSequence!=attackBaseline)))Next();
        if(Stage==TutorialStage.Inventory)panel.AllowNext(inventory!=null && inventory.IsDrawerOpen);
        if(Stage==TutorialStage.CardBonuses)panel.AllowNext(inventory!=null && inventory.IsCardBonusesPageOpen);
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
        overlay.Focus(target,world,gameCamera,step.pauseGameplay || CardStage || Stage==TutorialStage.ShopMaterials || Stage==TutorialStage.ShopUpgrade,Stage==TutorialStage.Combat,extra);
    }
    private void Enter() {
        ReleasePause();choosingCard=false;silentShopWait=false;enteredFrame=Time.frameCount;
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
        if(Stage==TutorialStage.CardBonuses) {
            if(inventory==null || !inventory.IsCardBonusesPageOpen)return;
            SaveCheckpoint(2);Hide();running=false;return;
        }
        if(Stage==TutorialStage.ShopOpen)return;
        if(Stage==TutorialStage.ShopMaterials) {index=Index(TutorialStage.ShopUpgrade);Enter();return;}
        if(Stage==TutorialStage.ShopUpgrade) {Stop(true);return;}
        if(Stage==TutorialStage.MonsterExperience) {index=returnIndex>=0?returnIndex:Index(TutorialStage.CardGrowth);returnIndex=-1;Enter();return;}
        if(Stage==TutorialStage.Movement && player.CurrentCell==startCell)return;
        if(Stage==TutorialStage.Combat && player.NormalAttackSequence==attackBaseline)return;
        if(CardStage) {choosingCard=true;overlay.Show(false);UiNumberShortcuts.BlockThisFrame();return;}
        if(++index>=steps.Length) {index=Index(TutorialStage.CardGrowth);}
        // Newly appended stages are entered by their actual world/UI event.
        if(Stage==TutorialStage.MonsterExperience)index=Index(TutorialStage.CardGrowth);
        Enter();
    }
    private void CardSelected(RunCardData card) {
        if(!running || !CardStage)return;
        SaveCheckpoint(1);index=Index(TutorialStage.CardBonuses);Enter();
    }
    // Skip only this instruction. Actual card selection and shop purchases remain untouched.
    public void Skip() {
        if(!running)return;
        UiNumberShortcuts.BlockThisFrame();
        if(CardStage) {choosingCard=true;Hide();return;}
        if(Stage==TutorialStage.CardBonuses) {SaveCheckpoint(2);Hide();running=false;return;}
        if(Stage==TutorialStage.ShopOpen) {silentShopWait=true;Hide();return;}
        if(Stage==TutorialStage.ShopMaterials) {index=Index(TutorialStage.ShopUpgrade);Enter();return;}
        if(Stage==TutorialStage.ShopUpgrade) {Stop(true);return;}
        if(Stage==TutorialStage.MonsterExperience) {
            monsterTaught=true;
            index=returnIndex>=0?returnIndex:Index(TutorialStage.CardGrowth);
            returnIndex=-1;Enter();return;
        }
        index++;
        if(index>=steps.Length || Stage==TutorialStage.MonsterExperience)index=Index(TutorialStage.CardGrowth);
        Enter();
    }
    [ContextMenu("다음 플레이에서 튜토리얼 다시 보기")]
    public void Replay() {Stop(false);finished=false;replayRequested=true;monsterTaught=false;returnIndex=-1;PlayerPrefs.SetInt(CompletionKey,0);SaveCheckpoint(0);}
    private void Pause() {if(ownsPause || Time.timeScale<=0f)return;previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;}
    private void ReleasePause() {if(!ownsPause)return;ownsPause=false;Time.timeScale=previousScale;UiNumberShortcuts.BlockThisFrame();}
    private void Hide() {ReleasePause();overlay.Show(false);}
    private void Stop(bool completed) {
        Hide();UiNumberShortcuts.BlockThisFrame();running=false;finished=true;
        if(completed) {PlayerPrefs.SetInt(CompletionKey,1);PlayerPrefs.Save();}
    }
    private void OnDisable() {ReleasePause();if(overlay!=null)overlay.Show(false);}
    private void OnDestroy() {ReleasePause();if(cards!=null)cards.OnCardSelected-=CardSelected;if(Instance==this)Instance=null;}
#if UNITY_EDITOR
    public void Configure(TutorialStep[] sequence,SpotlightOverlay view,TutorialPanel textPanel,HUDController gameHud,PlayerGridController actor,RunInventoryPanel drawer,RunCardSelectionUI cardUI,Camera camera) {
        steps=sequence;overlay=view;panel=textPanel;hud=gameHud;player=actor;inventory=drawer;cards=cardUI;gameCamera=camera;
    }
#endif
}
