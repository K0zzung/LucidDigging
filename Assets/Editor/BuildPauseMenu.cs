using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Explicit authoring command. UI is saved in the scene, never built at runtime.
public static class BuildPauseMenu
{
    private static TMP_FontAsset font;
    private static Sprite frame, slot, buttonSprite;
    private static readonly Color Cyan = new Color(.45f, .92f, 1f);
    [MenuItem("Tools/Lucid Digging/Build Pause Menu %#F9")]
    public static void Build() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Object.FindObjectOfType<PauseMenuController>(true)!=null) {
            Selection.activeGameObject=Object.FindObjectOfType<PauseMenuController>(true).gameObject;return;
        }
        var shop=Object.FindObjectOfType<ShopPanelController>(true);
        var flow=Object.FindObjectOfType<GameFlowController>(true);
        if(shop==null || flow==null || string.IsNullOrEmpty(scene.path))return;
        // Save current user edits, then preserve the exact scene before native authoring.
        EditorSceneManager.SaveScene(scene);
        string backup="Recovery/PauseMenu_20261129/BeforePauseUI.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(backup));
        if(!File.Exists(backup))File.Copy(scene.path,backup);
        var shopData=new SerializedObject(shop);
        var shopPanel=(RectTransform)shopData.FindProperty("panel").objectReferenceValue;
        var canvas=shopPanel.GetComponentInParent<Canvas>(true).rootCanvas;
        font=((TMP_Text)shopData.FindProperty("pinkText").objectReferenceValue).font;
        frame=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/RunInventory/InventoryPanel.png");
        slot=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/RunInventory/InventorySlot.png");
        buttonSprite=((Button)shopData.FindProperty("buyButton").objectReferenceValue).image.sprite;

        var system=Rect("PauseSystem",canvas.transform,Vector2.zero,new Vector2(100,100));
        var root=Full("PauseMenuRoot",canvas.transform);
        var dim=Full("DimOverlay",root); var dimImage=dim.gameObject.AddComponent<Image>();
        dimImage.color=new Color(.025f,.018f,.065f,.55f);dimImage.raycastTarget=true;
        var panel=Rect("PausePanel",root,Vector2.zero,new Vector2(860,1380));
        var panelImage=panel.gameObject.AddComponent<Image>();panelImage.sprite=frame;
        panelImage.color=new Color(.83f,.85f,1f,.96f);panelImage.raycastTarget=true;
        Text("Title",panel,"PAUSE",new Vector2(0,580),new Vector2(700,100),58).color=Cyan;
        Line(panel,"TopDivider",490);
        var container=Rect("SettingsContainer",panel,Vector2.zero,new Vector2(700,920));
        var brightness=SettingsRow(container,"BrightnessRow","화면 밝기",380,.5f,1.3f,1f);
        var master=SettingsRow(container,"MasterVolumeRow","마스터 볼륨",190,0,1,1);
        var music=SettingsRow(container,"BGMVolumeRow","배경음악",0,0,1,1);
        var effects=SettingsRow(container,"SFXVolumeRow","효과음",-190,0,1,1);
        Line(panel,"BottomDivider",-300);
        var resume=Button("ResumeButton",panel,"탐사 계속하기",new Vector2(0,-408),new Vector2(700,116),new Color(.35f,.55f,.72f));
        var end=Button("EndExplorationButton",panel,"탐사 종료",new Vector2(0,-555),new Vector2(700,116),new Color(.62f,.32f,.58f));
        Text("EscapeHint",panel,"ESC - 돌아가기",new Vector2(0,-645),new Vector2(700,50),28).color=new Color(.67f,.63f,.82f);

        var confirm=Full("EndExplorationConfirmPopup",root);
        var confirmDim=Full("DimOverlay",confirm).gameObject.AddComponent<Image>();
        confirmDim.color=new Color(.025f,.015f,.065f,.65f);confirmDim.raycastTarget=true;
        var confirmation=Rect("ConfirmPanel",confirm,Vector2.zero,new Vector2(850,540));
        var confirmFrame=confirmation.gameObject.AddComponent<Image>();confirmFrame.sprite=frame;confirmFrame.raycastTarget=true;
        Text("Message",confirmation,"현재 탐사를 종료하고\n메인 화면으로 돌아가시겠습니까?",new Vector2(0,115),new Vector2(750,150),36);
        var accept=Button("ConfirmButton",confirmation,"종료하기",new Vector2(-185,-105),new Vector2(335,110),new Color(.65f,.32f,.55f));
        var cancel=Button("CancelButton",confirmation,"취소",new Vector2(185,-105),new Vector2(335,110),new Color(.32f,.55f,.68f));

        var volume=CreateBrightnessVolume(system);
        var settings=Undo.AddComponent<GameSettingsController>(system.gameObject);
        var settingsData=new SerializedObject(settings);
        Set(settingsData,"brightnessVolume",volume);
        BindRow(settingsData,"brightness",brightness);BindRow(settingsData,"master",master);
        BindRow(settingsData,"bgm",music);BindRow(settingsData,"sfx",effects);
        settingsData.ApplyModifiedProperties();
        var controller=Undo.AddComponent<PauseMenuController>(system.gameObject);
        var pauseData=new SerializedObject(controller);
        Set(pauseData,"flow",flow);Set(pauseData,"settings",settings);
        Set(pauseData,"pauseRoot",root.gameObject);Set(pauseData,"confirmationRoot",confirm.gameObject);
        Set(pauseData,"resumeButton",resume);Set(pauseData,"endButton",end);
        Set(pauseData,"confirmButton",accept);Set(pauseData,"cancelButton",cancel);
        pauseData.ApplyModifiedProperties();
        confirm.gameObject.SetActive(false);root.gameObject.SetActive(false);
        EditorUtility.SetDirty(settings);EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        // Validate real native deserialization, not just text/GUID checks.
        EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Single);
        var loaded=Object.FindObjectOfType<PauseMenuController>(true);
        if(loaded==null)throw new System.Exception("Pause menu reload failed.");
        var verify=new SerializedObject(loaded);
        foreach(string name in new[]{"flow","settings","pauseRoot","confirmationRoot","resumeButton","endButton","confirmButton","cancelButton"})
            if(verify.FindProperty(name).objectReferenceValue==null)throw new System.Exception("Missing pause reference: "+name);
        Selection.activeGameObject=loaded.gameObject;
        Debug.Log("Pause menu saved and reloaded successfully. Native UI references are intact.");
    }
    private static Volume CreateBrightnessVolume(Transform parent) {
        const string path="Assets/Settings/UserBrightness.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(profile==null) {
            profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="UserBrightness";
            AssetDatabase.CreateAsset(profile,path);
        }
        if(!profile.TryGet<ColorAdjustments>(out var adjustment)) {
            adjustment=profile.Add<ColorAdjustments>(false);
            adjustment.postExposure.Override(0f);
            AssetDatabase.AddObjectToAsset(adjustment,profile);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        }
        var camera=Camera.main;
        if(camera==null)foreach(var candidate in Object.FindObjectsOfType<Camera>(true))if(candidate.CompareTag("MainCamera")){camera=candidate;break;}
        int layer=0;
        if(camera!=null) {
            var data=camera.GetComponent<UniversalAdditionalCameraData>();
            if(data==null)data=Undo.AddComponent<UniversalAdditionalCameraData>(camera.gameObject);
            Undo.RecordObject(data,"Enable world brightness post-processing");data.renderPostProcessing=true;
            int mask=data.volumeLayerMask.value;
            if(mask==0){data.volumeLayerMask=1;mask=1;}
            for(int i=0;i<32;i++)if((mask&(1<<i))!=0){layer=i;break;}
            EditorUtility.SetDirty(data);
        }
        var go=new GameObject("UserBrightnessVolume",typeof(Volume));
        Undo.RegisterCreatedObjectUndo(go,"Create brightness volume");go.transform.SetParent(parent,false);go.layer=layer;
        var volume=go.GetComponent<Volume>();volume.isGlobal=true;volume.priority=1000;volume.weight=1;volume.sharedProfile=profile;
        return volume;
    }
    private sealed class SettingRow { public Slider Slider; public TMP_Text Value,Label; }
    private static SettingRow SettingsRow(Transform parent,string name,string title,float y,float min,float max,float value) {
        var root=Rect(name,parent,new Vector2(0,y),new Vector2(700,140));
        var label=Text("Label",root,title,new Vector2(-100,40),new Vector2(500,60),36);label.alignment=TextAlignmentOptions.MidlineLeft;
        var number=Text("ValueText",root,"100%",new Vector2(270,40),new Vector2(160,60),32);number.alignment=TextAlignmentOptions.MidlineRight;number.color=Cyan;
        var sr=Rect("Slider",root,new Vector2(0,-20),new Vector2(700,54));
        var input=sr.gameObject.AddComponent<Image>();input.color=Color.clear;input.raycastTarget=true;
        var track=Rect("Track",sr,Vector2.zero,new Vector2(700,16)).gameObject.AddComponent<Image>();track.color=new Color(.2f,.17f,.33f);track.raycastTarget=false;
        var fillArea=Full("FillArea",sr);fillArea.offsetMin=new Vector2(18,19);fillArea.offsetMax=new Vector2(-18,-19);
        var fill=Full("Fill",fillArea).gameObject.AddComponent<Image>();fill.color=Cyan;fill.raycastTarget=false;
        var handleArea=Full("HandleArea",sr);handleArea.offsetMin=new Vector2(18,0);handleArea.offsetMax=new Vector2(-18,0);
        var handle=Rect("Handle",handleArea,Vector2.zero,new Vector2(38,48)).gameObject.AddComponent<Image>();
        handle.sprite=slot;handle.color=new Color(.6f,1f,1f);handle.raycastTarget=false;
        var slider=sr.gameObject.AddComponent<Slider>();slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
        slider.direction=Slider.Direction.LeftToRight;slider.minValue=min;slider.maxValue=max;slider.SetValueWithoutNotify(value);
        return new SettingRow{Slider=slider,Value=number,Label=label};
    }
    private static void BindRow(SerializedObject so,string prefix,SettingRow row) {Set(so,prefix+"Slider",row.Slider);Set(so,prefix+"Value",row.Value);}
    private static void Set(SerializedObject so,string field,Object value) {so.FindProperty(field).objectReferenceValue=value;}
    private static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size) {
        var go=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Create pause UI");go.layer=parent.gameObject.layer;
        var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;return rect;
    }
    private static RectTransform Full(string name,Transform parent) {
        var rect=Rect(name,parent,Vector2.zero,Vector2.zero);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
    }
    private static TMP_Text Text(string name,Transform parent,string value,Vector2 pos,Vector2 size,float fontSize) {
        var rect=Rect(name,parent,pos,size);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=fontSize;
        text.color=new Color(.94f,.93f,1f);text.alignment=TextAlignmentOptions.Center;text.enableAutoSizing=false;text.enableWordWrapping=true;text.raycastTarget=false;return text;
    }
    private static Button Button(string name,Transform parent,string title,Vector2 pos,Vector2 size,Color tint) {
        var rect=Rect(name,parent,pos,size);var image=rect.gameObject.AddComponent<Image>();image.sprite=buttonSprite;image.color=tint;image.raycastTarget=true;
        if(buttonSprite==null) {
            Border(rect,"Top",new Vector2(0,size.y*.5f-2),new Vector2(size.x,4));
            Border(rect,"Bottom",new Vector2(0,-size.y*.5f+2),new Vector2(size.x,4));
            Border(rect,"Left",new Vector2(-size.x*.5f+2,0),new Vector2(4,size.y));
            Border(rect,"Right",new Vector2(size.x*.5f-2,0),new Vector2(4,size.y));
        }
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1.2f,1.2f,1.2f);colors.pressedColor=new Color(.7f,.7f,.8f);colors.fadeDuration=.1f;button.colors=colors;
        Text("Label",rect,title,Vector2.zero,size-new Vector2(30,10),38);return button;
    }
    private static void Border(Transform parent,string name,Vector2 pos,Vector2 size) {
        var line=Rect(name,parent,pos,size).gameObject.AddComponent<Image>();line.color=Cyan;line.raycastTarget=false;
    }
    private static void Line(Transform parent,string name,float y) {
        var line=Rect(name,parent,new Vector2(0,y),new Vector2(700,3)).gameObject.AddComponent<Image>();line.color=new Color(.45f,.35f,.65f,.8f);line.raycastTarget=false;
    }
}
