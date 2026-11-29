using UnityEngine;

[ExecuteAlways]
public sealed class ResultLayoutFit : MonoBehaviour
{
    public Vector2 referenceSize = new Vector2(980,1480);
    void OnEnable() { Fit(); }
    void OnRectTransformDimensionsChange() { Fit(); }
    void Fit() {
        var rect=transform as RectTransform;
        var parent=transform.parent as RectTransform;
        if(!rect || !parent || referenceSize.x<=0 || referenceSize.y<=0)return;
        float scale=Mathf.Min(parent.rect.width/referenceSize.x,parent.rect.height/referenceSize.y);
        if(scale>0 && !Mathf.Approximately(rect.localScale.x,scale))rect.localScale=new Vector3(scale,scale,1);
    }
}
