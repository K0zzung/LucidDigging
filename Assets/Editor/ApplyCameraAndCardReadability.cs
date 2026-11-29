using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyCameraAndCardReadability
{
    [MenuItem("Tools/Lucid Digging/Apply Camera and Card Readability")]
    public static void Apply(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var target=Object.FindObjectOfType<CameraFollowTarget>(true);if(!target)return;
        var scene=target.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/CameraCardReadability");
        if(!File.Exists("Recovery/CameraCardReadability/Before.unity"))File.Copy(scene.path,"Recovery/CameraCardReadability/Before.unity");
        var so=new SerializedObject(target);so.FindProperty("smoothTime").floatValue=.12f;so.FindProperty("downwardLookAhead").floatValue=0;so.ApplyModifiedProperties();
        foreach(var camera in Object.FindObjectsOfType<CinemachineVirtualCamera>(true)){
            if(camera.Follow!=target.transform)continue;
            var body=camera.GetCinemachineComponent<CinemachineFramingTransposer>();
            if(body){body.m_YDamping=0;EditorUtility.SetDirty(body);}
        }
        var brain=Object.FindObjectOfType<CinemachineBrain>(true);
        if(brain){brain.m_UpdateMethod=CinemachineBrain.UpdateMethod.LateUpdate;EditorUtility.SetDirty(brain);}
        var style=AssetDatabase.LoadAssetAtPath<CardDescriptionStyle>("Assets/Datas/CardDescriptionStyle.asset");
        if(style){style.fontSize=35;EditorUtility.SetDirty(style);}
        Prepare("Assets/Images/Level/TileLevel0.png","Assets/Images/Level/TileLevel0_muted.png");
        Prepare("Assets/Images/Level/Level2.png","Assets/Images/Level/Level2_muted.png");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("[CameraCards] SmoothTime=.12, lookahead=0, gameplay damping=0, Brain=LateUpdate, description=35. Muted assets imported but NOT assigned to turrets.");
    }
    static void Prepare(string original,string muted){
        if(!File.Exists(muted)){Debug.LogWarning("Missing final sprite: "+muted);return;}
        var old=(TextureImporter)AssetImporter.GetAtPath(original);var next=(TextureImporter)AssetImporter.GetAtPath(muted);
        var settings=new TextureImporterSettings();old.ReadTextureSettings(settings);next.SetTextureSettings(settings);
        next.textureType=TextureImporterType.Sprite;next.spriteImportMode=SpriteImportMode.Single;
        next.filterMode=FilterMode.Point;next.mipmapEnabled=false;next.maxTextureSize=old.maxTextureSize;
        next.textureCompression=TextureImporterCompression.Uncompressed;next.SaveAndReimport();
        Debug.Log("[MutedPrepared] "+muted+" PPU="+next.spritePixelsPerUnit+" pivot="+next.spritePivot+"; assignment awaits target clarification.");
    }
}
