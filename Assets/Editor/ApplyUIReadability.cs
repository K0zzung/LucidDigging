using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplyUIReadability
{
    [MenuItem("Tools/Lucid Digging/Apply Korean UI and Readability %#F6")]
    public static void Apply(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var cards=Object.FindObjectOfType<RunCardSelectionUI>(true);
        var audio=Object.FindObjectOfType<AudioManager>(true);if(!cards || !audio)return;
        var scene=cards.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/UIReadability");
        if(!File.Exists("Recovery/UIReadability/Before.unity"))File.Copy(scene.path,"Recovery/UIReadability/Before.unity");
        var cs=new SerializedObject(cards);var font=(TMP_FontAsset)cs.FindProperty("koreanFont").objectReferenceValue;
        string path="Assets/Datas/CardDescriptionStyle.asset";
        var style=AssetDatabase.LoadAssetAtPath<CardDescriptionStyle>(path);
        if(!style){style=ScriptableObject.CreateInstance<CardDescriptionStyle>();style.font=font;
            // Preserve a live/authored first-slot edit when one exists.
            var first=Object.FindObjectsOfType<TMP_Text>(true).FirstOrDefault(t=>(t.name=="Effect" || t.name=="Description") && t.transform.parent.name=="Card1");
            if(first){style.fontSize=first.fontSize;style.font=first.font;style.fontStyle=first.fontStyle;style.characterSpacing=first.characterSpacing;style.lineSpacing=first.lineSpacing;style.margin=first.margin;}
            AssetDatabase.CreateAsset(style,path);
        }
        cs.FindProperty("descriptionStyle").objectReferenceValue=style;cs.ApplyModifiedProperties();
        foreach(var text in Object.FindObjectsOfType<TMP_Text>(true)){
            string translated=KoreanUI.Display(text.text);if(translated!=text.text){text.text=translated;text.font=font;EditorUtility.SetDirty(text);}
        }
        foreach(var button in Object.FindObjectsOfType<Button>(true))if(!button.GetComponent<UIButtonSound>())Undo.AddComponent<UIButtonSound>(button.gameObject);
        var shared=audio.GetComponent<SharedUIFeedback>();
        if(!shared)shared=Undo.AddComponent<SharedUIFeedback>(audio.gameObject);
        shared.koreanFont=font;EditorUtility.SetDirty(shared);
        var au=new SerializedObject(audio);
        // Existing UI click clip remains authoritative; only fill a missing reference.
        if(au.FindProperty("uiClickSFX").objectReferenceValue==null)
            au.FindProperty("uiClickSFX").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/카드클릭.mp3");
        au.ApplyModifiedProperties();
        foreach(var feedback in Object.FindObjectsOfType<DungeonWorldFeedback>(true)){
            feedback.tintStrength=.35f;feedback.darkVignette=.18f;EditorUtility.SetDirty(feedback);
        }
        // The boss name previously used a Latin-only decorative font.
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"})){
            string prefabPath=AssetDatabase.GUIDToAssetPath(guid);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if(!prefab || !prefab.GetComponentInChildren<BossEnemy>(true))continue;
            var root=PrefabUtility.LoadPrefabContents(prefabPath);
            foreach(var boss in root.GetComponentsInChildren<BossEnemy>(true)){
                var bs=new SerializedObject(boss);bs.FindProperty("bossNameFont").objectReferenceValue=font;bs.ApplyModifiedProperties();
            }
            PrefabUtility.SaveAsPrefabAsset(root,prefabPath);PrefabUtility.UnloadPrefabContents(root);
        }
        foreach(var boss in Object.FindObjectsOfType<BossEnemy>(true)){
            var bs=new SerializedObject(boss);bs.FindProperty("bossNameFont").objectReferenceValue=font;bs.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("[UIReadability] Saved. Shared description size="+style.fontSize+", auto size OFF. Existing click SFX retained.");
    }
    [MenuItem("Tools/Lucid Digging/Validate All Card Descriptions In Play %#F5")]
    public static void ValidateCards(){
        if(!EditorApplication.isPlaying){Debug.LogWarning("Enter Play Mode first.");return;}
        var cards=Object.FindObjectOfType<RunCardSelectionUI>(true);
        var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var root=(GameObject)typeof(RunCardSelectionUI).GetField("root",fields).GetValue(cards);
        var texts=(TMP_Text[])typeof(RunCardSelectionUI).GetField("effects",fields).GetValue(cards);
        var pool=(RunCardData[])typeof(RunCardSelectionUI).GetField("cardPool",fields).GetValue(cards);
        var style=(CardDescriptionStyle)typeof(RunCardSelectionUI).GetField("descriptionStyle",fields).GetValue(cards);
        bool active=root.activeSelf;var originals=texts.Select(t=>t.text).ToArray();int checkedCount=0,failed=0;
        root.SetActive(true);Canvas.ForceUpdateCanvases();
        var offerField=typeof(RunCardSelectionUI).GetField("offeredCards",fields);
        var originalOffer=(RunCardData[])offerField.GetValue(cards);
        var layout=typeof(RunCardSelectionUI).GetMethod("AlignIconsToSlots",fields);
        foreach(var card in pool){
            offerField.SetValue(cards,new[]{card,card,card});
            foreach(var text in texts){style.Apply(text);text.text=card.HasPenalty?card.PositiveEffectDescription+"\n"+card.PenaltyDescription:card.EffectDescription;}
            layout.Invoke(cards,null);
            foreach(var text in texts){
                text.ForceMeshUpdate(true,true);checkedCount++;
                bool overflow=text.preferredHeight>text.rectTransform.rect.height+1;
                if(card.Rarity==RunCardRarity.Nightmare){
                    var parent=(RectTransform)text.transform.parent;
                    var bounds=text.textBounds;
                    float minY=parent.InverseTransformPoint(text.transform.TransformPoint(bounds.min)).y;
                    float maxY=parent.InverseTransformPoint(text.transform.TransformPoint(bounds.max)).y;
                    overflow |= minY<parent.rect.yMin+parent.rect.height*.15f-1 || maxY>parent.rect.yMin+parent.rect.height*.60f+1;
                }
                if(overflow || text.fontSize!=style.fontSize || text.enableAutoSizing){failed++;Debug.LogError("[CardDescription] Overflow/style mismatch: "+card.DisplayName+" "+card.Rarity+" preferred="+text.preferredHeight+" available="+text.rectTransform.rect.height);}
            }
        }
        offerField.SetValue(cards,originalOffer);
        for(int i=0;i<texts.Length;i++)texts[i].text=originals[i];
        layout.Invoke(cards,null);root.SetActive(active);
        Debug.Log("[CardDescription] Play Mode checks="+checkedCount+", failures="+failed+", sharedFontSize="+style.fontSize);
    }
}
