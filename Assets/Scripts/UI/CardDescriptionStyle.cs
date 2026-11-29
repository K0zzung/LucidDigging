using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName="Lucid Digging/Card Description Style")]
public sealed class CardDescriptionStyle : ScriptableObject
{
    [Min(1)] public float fontSize=28;
    public TMP_FontAsset font;
    public FontStyles fontStyle=FontStyles.Normal;
    public float characterSpacing, lineSpacing;
    public Vector4 margin;
    public void Apply(TMP_Text text) {
        if(font)text.font=font;
        text.enableAutoSizing=false;
        text.fontSize=fontSize;
        text.fontStyle=fontStyle;
        text.characterSpacing=characterSpacing;
        text.lineSpacing=lineSpacing;
        text.margin=margin;
        text.enableWordWrapping=true;
        text.overflowMode=TextOverflowModes.Overflow;
    }
}
