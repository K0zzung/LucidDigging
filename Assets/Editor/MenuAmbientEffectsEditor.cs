using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(MenuAmbientEffects)), CanEditMultipleObjects]
public sealed class MenuAmbientEffectsEditor : GraphicEditor
{
    public override void OnInspectorGUI() {
        base.OnInspectorGUI();
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "m_Color", "m_Material",
            "m_RaycastTarget", "m_RaycastPadding", "m_Maskable", "m_OnCullStateChanged");
        serializedObject.ApplyModifiedProperties();
    }
}
