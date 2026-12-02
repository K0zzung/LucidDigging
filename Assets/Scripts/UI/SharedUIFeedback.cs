using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Reuses authored Buttons and AudioManager. Dynamic cards/inventory are covered too.
public sealed class SharedUIFeedback : MonoBehaviour
{
    public TMP_FontAsset koreanFont;
    readonly List<GameObject> roots=new List<GameObject>();
    readonly List<Button> buttons=new List<Button>();
    readonly List<TMP_Text> texts=new List<TMP_Text>();
    readonly Dictionary<TMP_Text,string> displayed=new Dictionary<TMP_Text,string>();
    int frame=-1;
    void OnEnable(){Canvas.willRenderCanvases+=Prepare;}
    void OnDisable(){Canvas.willRenderCanvases-=Prepare;}
    void Prepare(){
        if(frame==Time.frameCount)return;frame=Time.frameCount;
        for(int i=0;i<SceneManager.sceneCount;i++){
            var scene=SceneManager.GetSceneAt(i);if(!scene.isLoaded)continue;
            roots.Clear();scene.GetRootGameObjects(roots);
            foreach(var root in roots){
                buttons.Clear();root.GetComponentsInChildren(true,buttons);
                foreach(var button in buttons){
                    var sound=button.GetComponent<UIButtonSound>();
                    if(!sound)sound=button.gameObject.AddComponent<UIButtonSound>();
                    sound.EnsureBound();
                }
                texts.Clear();root.GetComponentsInChildren(true,texts);
                foreach(var text in texts){
                    if(displayed.TryGetValue(text,out string previous) && previous==text.text)continue;
                    var translated=text.name=="BestLabel" ? "Best" : text.name=="RunLevel" ? text.text : KoreanUI.Display(text.text);
                    if(translated!=text.text){text.text=translated;if(koreanFont)text.font=koreanFont;}
                    displayed[text]=text.text;
                }
            }
        }
    }
}
