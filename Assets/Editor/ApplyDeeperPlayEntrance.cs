using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyDeeperPlayEntrance
{
    [MenuItem("Tools/Lucid Digging/Apply Deeper PLAY Entrance")]
    public static void Apply(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var transition=Object.FindObjectOfType<MainMenuPlayTransition>(true);
        var controller=Object.FindObjectOfType<GameCameraController>(true);
        if(!transition || !controller)return;
        var scene=transition.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/DeeperPlayEntrance");
        if(!File.Exists("Recovery/DeeperPlayEntrance/Before.unity"))File.Copy(scene.path,"Recovery/DeeperPlayEntrance/Before.unity");
        var cameraData=new SerializedObject(controller);
        var camera=(CinemachineVirtualCamera)cameraData.FindProperty("gameplayCamera").objectReferenceValue;
        var follow=camera.Follow.GetComponent<CameraFollowTarget>();
        var player=(Transform)new SerializedObject(follow).FindProperty("player").objectReferenceValue;
        var so=new SerializedObject(transition);
        var bg=(RectTransform)so.FindProperty("background").objectReferenceValue;
        var group=bg.GetComponent<CanvasGroup>();if(!group)group=Undo.AddComponent<CanvasGroup>(bg.gameObject);
        so.FindProperty("gameplayPlayer").objectReferenceValue=player;
        so.FindProperty("gameplayCamera").objectReferenceValue=camera;
        so.FindProperty("backgroundGroup").objectReferenceValue=group;
        so.FindProperty("backgroundScaleMultiplier").floatValue=2.1f;
        so.FindProperty("backgroundMoveDistance").floatValue=1100;
        so.FindProperty("backgroundCrossfadeDuration").floatValue=.22f;
        so.ApplyModifiedProperties();EditorUtility.SetDirty(transition);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var raw=(RectTransform)so.FindProperty("playerPreview").objectReferenceValue;
        Debug.Log("[DeeperEntrance] Saved 2.1x zoom, 1100 ascent, actual gameplay landing projection. Authored RawImage start preserved: "+raw.anchoredPosition);
    }
}
