using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    Button button;
    UnityAction action;
    bool bound;
    int pressedPointer=int.MinValue;
    void Awake(){EnsureBound();}
    public void EnsureBound(){
        if(bound)return;
        if(!button)button=GetComponent<Button>();
        if(action==null)action=PlaySound;
        // Card offers replace callbacks; remove only our callback before restoring it.
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);bound=true;
    }
    public void OnPointerDown(PointerEventData data){
        if(data.button==PointerEventData.InputButton.Left && button && button.IsActive() && button.IsInteractable())pressedPointer=data.pointerId;
    }
    public void OnPointerUp(PointerEventData data){
        bool armed=pressedPointer==data.pointerId;pressedPointer=int.MinValue;
        var hit=data.pointerCurrentRaycast.gameObject;
        if(armed && data.eligibleForClick && hit && hit.GetComponentInParent<Button>()==button && button.IsActive() && button.IsInteractable())PlaySound();
    }
    void PlaySound(){if(AudioManager.Instance)AudioManager.Instance.PlayUIClick();}
    void OnDestroy(){if(button && action!=null)button.onClick.RemoveListener(action);}
}
