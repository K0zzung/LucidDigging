using UnityEngine;
using UnityEngine.UI;

public sealed class SpotlightOverlay : MonoBehaviour {
    [SerializeField] private RectTransform surface;
    [SerializeField] private Image[] masks;
    [SerializeField] private Image holeBlocker;
    [SerializeField] private RectTransform explanation;
    [SerializeField,Range(0,1)] private float opacity=.7f;
    [SerializeField,Min(0)] private float padding=12;
    private readonly Vector3[] corners=new Vector3[4];
    public void Show(bool visible) { gameObject.SetActive(visible); }
    public void Focus(RectTransform ui,Transform world,Camera camera,bool blockHole,bool includeAttackCells,RectTransform extra=null,RectTransform panelAnchor=null) {
        Rect full=surface.rect;
        Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
        var rootCanvas=surface.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCamera=rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:rootCanvas.worldCamera;
        if(ui!=null) {
            for(int target=0;target<(extra!=null?2:1);target++) {
            var current=target==0?ui:extra;
            current.GetWorldCorners(corners);
            for(int i=0;i<4;i++) {
                var screen=RectTransformUtility.WorldToScreenPoint(current.GetComponentInParent<Canvas>().rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:current.GetComponentInParent<Canvas>().rootCanvas.worldCamera,corners[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(surface,screen,uiCamera,out Vector2 local);
                min=Vector2.Min(min,local);max=Vector2.Max(max,local);
            }
            }
        } else if(world!=null && camera!=null) {
            Bounds bounds=new Bounds(world.position,new Vector3(1.1f,1.6f,0));
            var renderer=world.GetComponentInChildren<SpriteRenderer>();if(renderer!=null)bounds=renderer.bounds;
            if(includeAttackCells) {bounds.Encapsulate(world.position+new Vector3(-1.5f,-1.5f,0));bounds.Encapsulate(world.position+new Vector3(1.5f,0,0));}
            for(int i=0;i<4;i++) {
                var point=bounds.center+new Vector3((i%2==0?-1:1)*bounds.extents.x,(i<2?-1:1)*bounds.extents.y,0);
                var screen=camera.WorldToScreenPoint(point);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(surface,screen,uiCamera,out Vector2 local);
                min=Vector2.Min(min,local);max=Vector2.Max(max,local);
            }
        } else { min=max=full.center; }
        min-=Vector2.one*padding;max+=Vector2.one*padding;
        min=new Vector2(Mathf.Clamp(min.x,full.xMin,full.xMax),Mathf.Clamp(min.y,full.yMin,full.yMax));
        max=new Vector2(Mathf.Clamp(max.x,min.x,full.xMax),Mathf.Clamp(max.y,min.y,full.yMax));
        Area(masks[0].rectTransform,full.xMin,max.y,full.width,full.yMax-max.y);
        Area(masks[1].rectTransform,full.xMin,full.yMin,full.width,min.y-full.yMin);
        Area(masks[2].rectTransform,full.xMin,min.y,min.x-full.xMin,max.y-min.y);
        Area(masks[3].rectTransform,max.x,min.y,full.xMax-max.x,max.y-min.y);
        foreach(var image in masks)image.color=new Color(0,0,0,opacity);
        Area(holeBlocker.rectTransform,min.x,min.y,max.x-min.x,max.y-min.y);holeBlocker.raycastTarget=blockHole;
        // Q/W/E share the Q slot as a placement reference; their spotlight holes stay independent.
        float layoutMin=min.y,layoutMax=max.y;
        if(panelAnchor!=null) {
            layoutMin=float.MaxValue;layoutMax=float.MinValue;
            panelAnchor.GetWorldCorners(corners);
            var anchorCanvas=panelAnchor.GetComponentInParent<Canvas>().rootCanvas;
            Camera anchorCamera=anchorCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:anchorCanvas.worldCamera;
            for(int i=0;i<4;i++) {
                var screen=RectTransformUtility.WorldToScreenPoint(anchorCamera,corners[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(surface,screen,uiCamera,out Vector2 local);
                layoutMin=Mathf.Min(layoutMin,local.y);layoutMax=Mathf.Max(layoutMax,local.y);
            }
            layoutMin=Mathf.Clamp(layoutMin-padding,full.yMin,full.yMax);
            layoutMax=Mathf.Clamp(layoutMax+padding,layoutMin,full.yMax);
        }
        // Prefer the larger space above/below the reference; shrink only the explanation panel.
        float below=layoutMin-full.yMin-24,above=full.yMax-layoutMax-24;
        float height=Mathf.Min(340,Mathf.Max(below,above)-20);
        height=Mathf.Clamp(height,160,340);
        float width=Mathf.Min(720,full.width-32);
        explanation.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
        explanation.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
        float y=below>=above?layoutMin-20-height*.5f:layoutMax+20+height*.5f;
        explanation.localPosition=new Vector3(full.center.x,Mathf.Clamp(y,full.yMin+height*.5f+8,full.yMax-height*.5f-8),0);
    }
    private void Area(RectTransform rect,float x,float y,float w,float h) {
        rect.anchorMin=rect.anchorMax=Vector2.zero;rect.pivot=Vector2.zero;
        rect.anchoredPosition=new Vector2(x-surface.rect.xMin,y-surface.rect.yMin);rect.sizeDelta=new Vector2(w,h);
    }
#if UNITY_EDITOR
    public void Configure(RectTransform root,Image[] shades,Image hole,RectTransform panel) {surface=root;masks=shades;holeBlocker=hole;explanation=panel;}
#endif
}
