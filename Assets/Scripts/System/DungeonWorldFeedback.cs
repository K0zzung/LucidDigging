using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A separate global URP volume affects the world, not overlay HUD or user exposure.
public sealed class DungeonWorldFeedback : MonoBehaviour
{
    public Volume volume;
    [Range(0,1)] public float tintStrength = .35f;
    [Range(0,1)] public float darkVignette = .18f;
    [Range(1,3)] public float whiteFlashGain = 1.7f;
    ColorAdjustments colors;
    Vignette vignette;
    void Awake() {
        if (!volume) return;
        volume.profile.TryGet(out colors); volume.profile.TryGet(out vignette);
        Clear();
    }
    public void Apply(Color color) {
        if (!volume || colors == null) return;
        float brightness = Mathf.Max(color.r,color.g,color.b);
        bool white = Mathf.Min(color.r,color.g,color.b) > .7f;
        Color tint = white ? Color.white * whiteFlashGain : Color.Lerp(Color.white,color,tintStrength);
        tint.a=1;
        colors.colorFilter.Override(tint);
        if(vignette!=null)vignette.intensity.Override((1-brightness)*darkVignette);
        volume.weight=1;
    }
    public void Clear() { if(volume)volume.weight=Mathf.MoveTowards(volume.weight,0,Time.unscaledDeltaTime/.25f); }
    void OnDisable() { if(volume)volume.weight=0; }
}
