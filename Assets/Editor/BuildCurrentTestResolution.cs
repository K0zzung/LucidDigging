using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildCurrentTestResolution
{
    [MenuItem("Tools/Lucid Digging/Build Current Test Resolution")]
    public static void Build(){ BuildInternal(false); }
    [MenuItem("Tools/Lucid Digging/Build Resizable 9x16 Window")]
    public static void BuildResizablePortrait(){ BuildInternal(true); }
    private static void BuildInternal(bool portrait){
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogError("Stop Play Mode before building.");return;}
        var type=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var view=Resources.FindObjectsOfTypeAll(type).FirstOrDefault();
        object size=view!=null?type.GetProperty("currentGameViewSize",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(view):null;
        int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;
        string selected="PlayerSettings";
        if(size!=null){
            var st=size.GetType();var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            int w=(int)st.GetProperty("width",flags).GetValue(size),h=(int)st.GetProperty("height",flags).GetValue(size);
            string kind=st.GetProperty("sizeType",flags).GetValue(size).ToString();
            selected=kind+" "+w+"x"+h;
            if(w>0 && h>0){
                if(kind=="FixedResolution"){width=w;height=h;}
                else if(kind=="AspectRatio"){
                    // An aspect preset is not the editor pane's temporary pixel dimensions.
                    // Retain the existing build height and match the selected aspect exactly.
                    height=Mathf.Max(64,height);width=Mathf.RoundToInt(height*w/(float)h);
                }
            }
        }
        if(portrait){width=540;height=960;selected="Resizable portrait 9:16";}
        if(width<64 || height<64)throw new InvalidOperationException("Invalid build resolution: "+width+"x"+height);
        var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if(scenes.Length==0)throw new InvalidOperationException("No enabled build scene.");
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
            throw new InvalidOperationException("Windows build support is not installed.");
        EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
        PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultIsNativeResolution=false;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        string stamp=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(9)).ToString("yyyyMMdd_HHmmss");
        string folder="Builds/Windows_"+width+"x"+height+"_"+stamp;
        Directory.CreateDirectory(folder);
        File.WriteAllText("Builds/LatestBuild.txt",Path.GetFullPath(folder));
        File.WriteAllText(folder+"/BuildSettings.txt","Game View: "+selected+"\nWindow: "+width+"x"+height+"\nScenes: "+string.Join(",",scenes));
        Debug.Log("[TestBuild] Starting Windows x64 "+width+"x"+height+" from "+selected+" -> "+folder);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/LucidDigging.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        string result="Result: "+report.summary.result+"\nResolution: "+width+"x"+height+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nBytes: "+report.summary.totalSize+"\nDuration: "+report.summary.totalTime;
        File.WriteAllText(folder+"/BuildResult.txt",result);
        if(report.summary.result!=BuildResult.Succeeded)Debug.LogError("[TestBuild] "+result+"\n"+folder);
        else Debug.Log("[TestBuild] SUCCESS "+Path.GetFullPath(folder+"/LucidDigging.exe")+"\n"+result);
    }
}
