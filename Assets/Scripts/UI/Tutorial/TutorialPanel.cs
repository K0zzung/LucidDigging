using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TutorialPanel : MonoBehaviour {
    [SerializeField] private TMP_Text title,description,nextLabel;
    [SerializeField] private Button next,skip;
    [SerializeField] private float headingSize=40,descriptionSize=32,buttonSize=28;
    private void OnEnable() {
        if(title!=null) {title.fontSize=headingSize;title.rectTransform.sizeDelta=new Vector2(title.rectTransform.sizeDelta.x,48);}
        if(description!=null) {description.rectTransform.offsetMax=new Vector2(description.rectTransform.offsetMax.x,-72);description.fontSize=descriptionSize;description.enableAutoSizing=true;description.fontSizeMin=28;description.fontSizeMax=descriptionSize;}
        if(nextLabel!=null)nextLabel.fontSize=buttonSize;
        if(skip!=null)foreach(var text in skip.GetComponentsInChildren<TMP_Text>(true))text.fontSize=buttonSize;
    }
    public void Bind(System.Action nextAction,System.Action skipAction) {
        next.onClick.AddListener(()=>nextAction());skip.onClick.AddListener(()=>skipAction());
    }
    public void Present(TutorialStep step,bool canContinue,string buttonLabel="다음") {
        title.text=step.title;description.text=step.description;next.interactable=canContinue;nextLabel.text=buttonLabel;
    }
    public void AllowNext(bool value) {next.interactable=value;}
#if UNITY_EDITOR
    public void Configure(TMP_Text heading,TMP_Text body,Button forward,Button exit,TMP_Text label) {title=heading;description=body;next=forward;skip=exit;nextLabel=label;}
#endif
}
