using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConnectMainMenuSettings
{
    [MenuItem("Tools/Lucid Digging/Connect Main Menu Settings")]
    public static void Connect(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var pause=Object.FindObjectOfType<PauseMenuController>(true);
        var main=Object.FindObjectOfType<MainMenuUIController>(true);
        if(!pause || !main)return;
        var scene=pause.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/MainMenuSettings");
        if(!File.Exists("Recovery/MainMenuSettings/Before.unity"))File.Copy(scene.path,"Recovery/MainMenuSettings/Before.unity");
        var so=new SerializedObject(pause);
        var root=(GameObject)so.FindProperty("pauseRoot").objectReferenceValue;
        var resume=(Button)so.FindProperty("resumeButton").objectReferenceValue;
        var title=root.transform.Find("PausePanel/Title").GetComponent<TMP_Text>();
        title.text="설정";EditorUtility.SetDirty(title);
        so.FindProperty("mainMenu").objectReferenceValue=main;
        so.FindProperty("titleText").objectReferenceValue=title;
        so.FindProperty("resumeText").objectReferenceValue=resume.GetComponentInChildren<TMP_Text>(true);
        so.ApplyModifiedProperties();EditorUtility.SetDirty(pause);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("[MainMenuSettings] Connected existing settings UI. Menu ESC keeps Ready/timeScale; gameplay ESC preserves pause.");
    }
}
