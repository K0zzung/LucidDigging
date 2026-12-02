using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildSpotlightTutorial {
    [MenuItem("Tools/Lucid Digging/Build Spotlight Tutorial")]
    public static void Build() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(UnityEngine.Object.FindObjectOfType<TutorialManager>(true)!=null) {Debug.Log("[Tutorial] Already connected; edit TutorialSystem in Hierarchy.");return;}
        var hud=UnityEngine.Object.FindObjectOfType<HUDController>(true);
        var player=UnityEngine.Object.FindObjectsOfType<PlayerGridController>(true).FirstOrDefault(p=>p.GetComponent<PlayerStatus>()!=null && p.name!="Preview_Player");
        var drawer=UnityEngine.Object.FindObjectOfType<RunInventoryPanel>(true);
        var cards=UnityEngine.Object.FindObjectOfType<RunCardSelectionUI>(true);
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/neodgm SDF.asset");
        if(hud==null || hud.HealthBarRect==null || player==null || drawer==null || cards==null || font==null)throw new InvalidOperationException("Tutorial gameplay references missing.");
        var canvas=hud.GetComponentInParent<Canvas>().rootCanvas;
        var root=Rect("TutorialSystem",canvas.transform);Stretch(root);
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Build Spotlight Tutorial");
        var visual=Rect("SpotlightOverlay",root);Stretch(visual);
        var layer=visual.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=2000;
        visual.gameObject.AddComponent<GraphicRaycaster>();
        var masks=new Image[4];for(int i=0;i<4;i++)masks[i]=Rect("Shade"+i,visual).gameObject.AddComponent<Image>();
        var hole=Rect("FocusInputBlocker",visual).gameObject.AddComponent<Image>();hole.color=Color.clear;
        var box=Rect("TutorialExplanation",visual);box.anchorMin=box.anchorMax=box.pivot=new Vector2(.5f,.5f);box.sizeDelta=new Vector2(580,240);
        box.gameObject.AddComponent<Image>().color=new Color(.075f,.045f,.14f,.98f);
        var outline=box.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.48f,.32f,.68f);outline.effectDistance=new Vector2(2,2);
        var title=Text("Title",box,font,32,new Vector2(18,-12),new Vector2(-36,38));
        var body=Text("Description",box,font,24,new Vector2(18,-56),new Vector2(-36,125));body.enableWordWrapping=true;
        body.rectTransform.anchorMin=Vector2.zero;body.rectTransform.anchorMax=Vector2.one;
        body.rectTransform.offsetMin=new Vector2(18,60);body.rectTransform.offsetMax=new Vector2(-18,-56);
        body.enableAutoSizing=true;body.fontSizeMin=18;body.fontSizeMax=24;
        var skip=Button("Skip",box,font,"건너뛰기",false,out _);
        var next=Button("Next",box,font,"다음",true,out TMP_Text nextText);
        var view=visual.gameObject.AddComponent<SpotlightOverlay>();view.Configure(visual,masks,hole,box);
        var panel=box.gameObject.AddComponent<TutorialPanel>();panel.Configure(title,body,next,skip,nextText);
        var so=new SerializedObject(drawer);var slots=so.FindProperty("skillSlots");
        RectTransform Slot(int i)=>slots!=null && slots.arraySize>i?slots.GetArrayElementAtIndex(i).objectReferenceValue as RectTransform:null;
        var sequence=new[] {
            Step(TutorialStage.HP,"체력","적의 반격이나 공격에 맞으면 체력이 감소합니다. 체력이 모두 소진되면 탐험이 끝납니다.",hud.HealthBarRect,true),
            Step(TutorialStage.Movement,"심연으로 이동","← / → / ↓ 방향키로 이동합니다. 아래와 좌우를 함께 누르면 대각선으로 이동합니다. 실제로 한 칸 이동해 보세요.",null,false),
            Step(TutorialStage.Combat,"이웃 칸 공격","방향키로 적이나 터렛이 있는 칸을 향하면 자동으로 공격합니다. 공격 중에는 행동이 끝날 때까지 기다려야 합니다. 한 번 공격해 보세요.",null,false),
            Step(TutorialStage.Dash,"Q · 돌진","Q는 진행 방향으로 돌진하며 공격합니다. 방향키로 방향을 정할 수 있고, 돌진 중에도 방향을 조절할 수 있습니다.",Slot(0),true),
            Step(TutorialStage.Shield,"W · 보호막","W는 일정 시간 방어력을 높입니다. 남은 시간은 HP 바 아래에 표시됩니다. 스킬 아이템을 획득해 충전한 뒤 사용할 수 있습니다.",Slot(1),true),
            Step(TutorialStage.Shockwave,"E · 충격파","E는 주변 범위를 공격합니다. 충전 횟수는 슬롯에 표시되며, 충격파는 보유한 충전을 한 번에 소모해 강화됩니다.",Slot(2),true),
            Step(TutorialStage.Inventory,"장비와 곡괭이","Tab으로 장비창을 열어 보세요. 1은 마지막 무기, 2는 마지막 곡괭이로 교체합니다. 검은 적·보스에, 곡괭이는 터렛에 효과적입니다.",null,false),
            Step(TutorialStage.CardGrowth,"꿈의 파편","경험치로 레벨이 오르면 카드를 선택합니다. 클릭하거나 위에서부터 1 / 2 / 3으로 선택하세요. 효과는 이번 탐험 동안 유지되며, 일부 카드에는 감소 효과가 있습니다.",null,false)
        };
        var manager=root.gameObject.AddComponent<TutorialManager>();manager.Configure(sequence,view,panel,hud,player,drawer,cards,Camera.main);
        EditorUtility.SetDirty(manager);EditorSceneManager.MarkSceneDirty(root.gameObject.scene);Selection.activeGameObject=root.gameObject;
        Debug.Log("[Tutorial] Scene UI connected. TutorialSystem owns editable steps; SpotlightOverlay owns opacity/padding. Scene not saved.");
    }
    private static TutorialStep Step(TutorialStage stage,string title,string description,RectTransform target,bool pause)=>new TutorialStep{stage=stage,title=title,description=description,target=target,pauseGameplay=pause};
    private static RectTransform Rect(string name,Transform parent) {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);return rect;}
    private static void Stretch(RectTransform rect) {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    private static TMP_Text Text(string name,Transform parent,TMP_FontAsset font,int size,Vector2 position,Vector2 dimensions) {
        var rect=Rect(name,parent);rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=dimensions;
        var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=size;text.enableAutoSizing=false;text.color=new Color(.94f,.89f,1);text.raycastTarget=false;text.enableWordWrapping=false;return text;
    }
    private static Button Button(string name,Transform parent,TMP_FontAsset font,string label,bool right,out TMP_Text text) {
        var rect=Rect(name,parent);rect.anchorMin=rect.anchorMax=new Vector2(right?1:0,0);rect.pivot=new Vector2(right?1:0,0);rect.anchoredPosition=new Vector2(right?-18:18,12);rect.sizeDelta=new Vector2(180,40);
        var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.25f,.13f,.4f);
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
        text=Text("Label",rect,font,23,Vector2.zero,Vector2.zero);Stretch(text.rectTransform);text.alignment=TextAlignmentOptions.Center;text.text=label;return button;
    }
}
