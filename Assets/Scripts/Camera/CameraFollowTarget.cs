using DG.Tweening;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class CameraFollowTarget : MonoBehaviour
{
    [SerializeField] private Transform player;

    [SerializeField, Min(0f)] private float smoothTime = .12f;
    [SerializeField, Min(0f)] private float downwardLookAhead = 0f;
    private float followVelocity;
    private bool initialized;
    private float fixedX;
    private float lowestY;
    private float focusOffsetY;
    private Tween focusTween;
    public void FocusBoss(Vector3 worldPosition,float duration) {
        focusTween?.Kill();
        if(player!=null)lowestY=Mathf.Min(lowestY,player.position.y);
        focusTween=DOTween.To(()=>focusOffsetY,value=>focusOffsetY=value,
            worldPosition.y-lowestY,Mathf.Max(.01f,duration)).SetEase(Ease.InOutSine);
    }
    public void RestorePlayerFocus(float duration) {
        focusTween?.Kill();
        focusTween=DOTween.To(()=>focusOffsetY,value=>focusOffsetY=value,0f,
            Mathf.Max(.01f,duration)).SetEase(Ease.InOutSine);
    }
    public void CancelBossFocus() {
        focusTween?.Kill();focusTween=null;focusOffsetY=0f;
        if(initialized) SnapToCurrentTarget();
    }
    private void OnDisable() { CancelBossFocus(); }

    private void Start() {
        // 카메라의 X 위치는 시작 위치에서 고정
        fixedX = transform.position.x;

        // 현재 위치를 카메라가 내려간 최저 Y로 설정
        lowestY = transform.position.y;
        initialized=true;followVelocity=0f;
    }

    private void LateUpdate() {
        // Unity에서는 아래로 내려갈수록 Y 값이 작아진다.
        // 플레이어가 더 아래로 내려갔을 때만 갱신
        if (!player || !initialized)return;
        if (player.position.y < lowestY) {
            lowestY = player.position.y;
        }

        float targetY = lowestY + focusOffsetY - downwardLookAhead;
        if(Time.deltaTime<=0f)return;
        float y=smoothTime<=0f?targetY:Mathf.SmoothDamp(transform.position.y,targetY,
            ref followVelocity,smoothTime,Mathf.Infinity,Time.deltaTime);
        if(Mathf.Abs(y-targetY)<.0001f && Mathf.Abs(followVelocity)<.001f){y=targetY;followVelocity=0f;}
        transform.position=new Vector3(fixedX,y,transform.position.z);
    }
    // For explicit camera cuts/teleports; normal grid movement never calls this.
    public void SnapToCurrentTarget() {
        followVelocity=0f;
        transform.position=new Vector3(fixedX,lowestY+focusOffsetY-downwardLookAhead,transform.position.z);
    }
}
