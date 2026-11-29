using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildDreamResults
{
    static TMP_FontAsset font;
    static Sprite frame,button;
    static Color pale=new Color(.88f,.85f,1),cyan=new Color(.4f,.95f,1),gold=new Color(1,.8f,.35f);
    [MenuItem("Tools/Lucid Digging/Style Dream Results %#F7")]
    public static void Build(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var ui=Object.FindObjectOfType<GameOverUI>(true);var shop=Object.FindObjectOfType<ShopPanelController>(true);
        if(!ui || !shop)return;
        var scene=ui.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/DreamResults");
        if(!File.Exists("Recovery/DreamResults/Before.unity"))File.Copy(scene.path,"Recovery/DreamResults/Before.unity");
        var so=new SerializedObject(ui);var ss=new SerializedObject(shop);
        font=((TMP_Text)ss.FindProperty("pinkText").objectReferenceValue).font;
        frame=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/RunInventory/InventoryPanel.png");
        button=((Button)ss.FindProperty("buyButton").objectReferenceValue).image.sprite;
        ui.transform.SetAsLastSibling();
        if(ui.transform.Find("DreamResults")!=null){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Selection.activeGameObject=ui.gameObject;return;}
        foreach(Transform child in ui.transform)child.gameObject.SetActive(false);
        foreach(var graphic in ui.GetComponents<Graphic>())graphic.enabled=false;
        var host=(RectTransform)ui.transform;
        host.anchorMin=Vector2.zero;host.anchorMax=Vector2.one;host.offsetMin=host.offsetMax=Vector2.zero;host.localScale=Vector3.one;
        var root=Full("DreamResults",host);
        var dim=Full("Backdrop",root).gameObject.AddComponent<Image>();dim.color=new Color(.02f,.015f,.07f,.78f);dim.raycastTarget=true;
        // One authored reference-resolution layout scales to the canvas, retaining 9:16 margins.
        var layout=Rect("ResultLayout",root,Vector2.zero,new Vector2(900,1320));
        var fitter=layout.gameObject.AddComponent<ResultLayoutFit>();fitter.referenceSize=new Vector2(980,1480);
        var panel=Image("PixelFrame",layout,Vector2.zero,new Vector2(900,1320),frame,Color.white);
        Text("Eyebrow",panel,"L U C I D   D I G G I N G",new Vector2(0,557),new Vector2(760,50),24,cyan);
        var title=Rect("TitleMotion",panel,new Vector2(0,465),new Vector2(800,130));
        Text("Title",title,"DREAM ENDED",new Vector2(0,20),new Vector2(800,90),66,pale);
        Text("Subtitle",title,"꿈에서 깨어났습니다",new Vector2(0,-52),new Vector2(760,50),29,new Color(.65f,.61f,.8f));
        var depthCard=Image("DepthCard",panel,new Vector2(0,230),new Vector2(760,285),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/ShopUI/NonChooseEnhance.png"),Color.white);
        Text("DepthLabel",depthCard,"이번 탐사 깊이",new Vector2(0,86),new Vector2(650,50),30,pale);
        var depth=Text("DepthValue",depthCard,"0m",new Vector2(0,3),new Vector2(680,120),92,cyan);
        var bestRoot=Rect("BestRecord",depthCard,new Vector2(0,-92),new Vector2(690,55));
        Text("BestLabel",bestRoot,"BEST",new Vector2(-160,0),new Vector2(220,50),28,gold);
        var best=Text("BestValue",bestRoot,"0m",new Vector2(75,0),new Vector2(280,55),35,gold);
        var record=Text("NewRecordBadge",panel,"NEW RECORD!",new Vector2(0,60),new Vector2(640,70),40,gold);record.gameObject.SetActive(false);
        Text("FragmentsTitle",panel,"획득한 꿈의 파편",new Vector2(0,-60),new Vector2(700,60),33,pale);
        var rewards=Rect("RewardCards",panel,new Vector2(0,-200),new Vector2(760,190));
        var icons=new[]{((Image)ss.FindProperty("costIcon").objectReferenceValue).sprite,(Sprite)ss.FindProperty("blueCurrency").objectReferenceValue,(Sprite)ss.FindProperty("yellowCurrency").objectReferenceValue};
        // Pink sprite comes from the fixed pink balance icon rather than the selected upgrade cost.
        var pink=shop.transform.GetComponentsInChildren<Image>(true);
        foreach(var im in pink)if(im.name=="PinkCurrency"){icons[0]=im.sprite;break;}
        var values=new TMP_Text[3];var colors=new[]{new Color(1,.42f,.77f),cyan,gold};
        for(int i=0;i<3;i++){
            var card=Image("Fragment"+i,rewards,new Vector2((i-1)*255,0),new Vector2(230,190),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/RunInventory/InventorySlot.png"),Color.white);
            var icon=Image("Icon",card,new Vector2(0,35),new Vector2(88,88),icons[i],Color.white);icon.GetComponent<Image>().preserveAspect=true;
            values[i]=Text("Amount",card,"X 0",new Vector2(0,-57),new Vector2(210,60),39,colors[i]);
        }
        Text("Footer",panel,"꿈은 끝나도, 파편은 남습니다",new Vector2(0,-345),new Vector2(760,55),25,new Color(.65f,.61f,.8f));
        var btnRoot=Image("ReturnButton",panel,new Vector2(0,-475),new Vector2(745,140),button,Color.white);
        btnRoot.GetComponent<Image>().raycastTarget=true;var btn=btnRoot.gameObject.AddComponent<Button>();btn.targetGraphic=btnRoot.GetComponent<Image>();
        UnityEventTools.AddPersistentListener(btn.onClick,ui.ReturnFromResults);
        Text("Label",btnRoot,"꿈으로 돌아가기",Vector2.zero,new Vector2(700,100),42,pale);
        var prompt=Text("RetryHint",panel,"아무 키나 눌러 다시 시작",new Vector2(0,-590),new Vector2(760,55),25,cyan);
        Bind(so,"depthText",depth);Bind(so,"bestDepthText",best);Bind(so,"dashCurrencyText",values[0]);Bind(so,"shockwaveCurrencyText",values[1]);Bind(so,"shieldCurrencyText",values[2]);
        Bind(so,"currencyResultPanel",rewards);Bind(so,"gameOverTextRoot",title);Bind(so,"bestDepthRoot",bestRoot);Bind(so,"retryPromptText",prompt);Bind(so,"recordBadge",record);
        so.ApplyModifiedProperties();EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=ui.gameObject;Debug.Log("[DreamResults] Pixel result UI saved in scene.");
    }
    static void Bind(SerializedObject so,string name,Object value){so.FindProperty(name).objectReferenceValue=value;}
    static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size){var go=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Style results");go.layer=parent.gameObject.layer;var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
    static RectTransform Full(string name,Transform parent){var r=Rect(name,parent,Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
    static RectTransform Image(string name,Transform parent,Vector2 pos,Vector2 size,Sprite sprite,Color color){var r=Rect(name,parent,pos,size);var im=r.gameObject.AddComponent<Image>();im.sprite=sprite;im.color=color;im.raycastTarget=false;return r;}
    static TMP_Text Text(string name,Transform parent,string text,Vector2 pos,Vector2 size,float fontSize,Color color){var r=Rect(name,parent,pos,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=fontSize;t.color=color;t.alignment=TextAlignmentOptions.Center;t.enableAutoSizing=false;t.enableWordWrapping=false;t.raycastTarget=false;return t;}
}
