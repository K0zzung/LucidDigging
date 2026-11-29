using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConnectAuthoredShieldTimer
{
    [MenuItem("Tools/Lucid Digging/Connect Authored Shield Timer %#F10")]
    public static void Connect(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var candidates=UnityEngine.Object.FindObjectsOfType<RectTransform>(true)
            .Where(t=>t.name.Equals("SHIELDBUFFTIME",StringComparison.OrdinalIgnoreCase)).ToArray();
        if(candidates.Length!=1)throw new InvalidOperationException("Expected one SHIELDBUFFTIME, found "+candidates.Length);
        var target=candidates[0];var times=target.GetComponentsInChildren<TMP_Text>(true);
        if(times.Length!=1)throw new InvalidOperationException("SHIELDBUFFTIME must contain exactly one time TMP; found "+times.Length);
        var text=times[0];GameObject root=target.gameObject;
        if(target.GetComponent<TMP_Text>() && target.parent && target.parent.GetComponent<Image>() && target.parent.childCount<=4)
            root=target.parent.gameObject;
        var presentations=UnityEngine.Object.FindObjectsOfType<ShieldPresentation>(true)
            .Where(p=>p.GetComponent<PlayerGridController>()!=null && p.GetComponent<PlayerSkillController>()!=null).ToArray();
        if(presentations.Length!=1)throw new InvalidOperationException("Expected one gameplay ShieldPresentation, found "+presentations.Length);
        var view=presentations[0];var scene=target.gameObject.scene;
        EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Recovery/AuthoredShieldTimer");
        if(!File.Exists("Recovery/AuthoredShieldTimer/Before.unity"))File.Copy(scene.path,"Recovery/AuthoredShieldTimer/Before.unity");
        var so=new SerializedObject(view);
        so.FindProperty("authoredBuffRoot").objectReferenceValue=root;
        so.FindProperty("authoredTimeText").objectReferenceValue=text;
        so.ApplyModifiedProperties();EditorUtility.SetDirty(view);
        // Keep all authored transforms, art and typography. Only the live value/visibility changes.
        text.text="0초";EditorUtility.SetDirty(text);root.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=root;
        Debug.Log("[ShieldTimer] Connected "+view.name+" -> "+root.name+" / "+text.name+". Legacy runtime timer bypassed.");
    }
}
