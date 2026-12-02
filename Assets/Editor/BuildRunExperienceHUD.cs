using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildRunExperienceHUD
{
    [MenuItem("Tools/Lucid Digging/Add Experience HUD")]
    public static void Build() {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var hud = Object.FindObjectOfType<HUDController>(true);
        if (hud == null || hud.HealthBarRect == null) { Debug.LogError("Gameplay HP HUD not found."); return; }
        var hp = hud.HealthBarRect;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/neodgm SDF.asset");
        var white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/whiteImage.png");
        if (font == null || white == null) { Debug.LogError("Experience HUD font or whiteImage sprite missing."); return; }
        int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add Experience HUD");
        var root = hp.Find("RunExperienceHUD") as RectTransform;
        if (root == null) {
            root = Rect("RunExperienceHUD", hp);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add Experience HUD");
        } else Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Update Experience HUD");
        root.anchorMin = new Vector2(.09f, 0f); root.anchorMax = new Vector2(.94f, 0f);
        root.pivot = new Vector2(.5f, 1f); root.anchoredPosition = new Vector2(0, -4f); root.sizeDelta = new Vector2(0, 48f);
        var track = root.GetComponent<Image>() ?? root.gameObject.AddComponent<Image>(); track.color = new Color(.055f,.035f,.1f,.72f); track.raycastTarget = false;
        var progress = root.Find("ExperienceFill") as RectTransform;
        if (progress == null) progress = Rect("ExperienceFill", root); Stretch(progress);
        var image = progress.GetComponent<Image>() ?? progress.gameObject.AddComponent<Image>();
        image.sprite = white;
        image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillOrigin = 0;
        image.fillAmount = 0; image.color = new Color32(228,225,0,160); image.raycastTarget = false;
        var labelRect = root.Find("RunLevel") as RectTransform;
        if (labelRect == null) labelRect = Rect("RunLevel", root); Stretch(labelRect);
        labelRect.offsetMin = new Vector2(3,-2); labelRect.offsetMax = new Vector2(-3,2);
        var label = labelRect.GetComponent<TextMeshProUGUI>() ?? labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = "Lv.1"; label.fontSize = 48; label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.MidlineLeft; label.color = new Color(1f,.96f,.72f);
        label.raycastTarget = false; label.enableWordWrapping = false;
        var view = root.GetComponent<RunExperienceHUD>() ?? root.gameObject.AddComponent<RunExperienceHUD>(); view.ConfigureEditor(image,label);
        EditorUtility.SetDirty(view); EditorSceneManager.MarkSceneDirty(hp.gameObject.scene);
        Undo.CollapseUndoOperations(group); Selection.activeGameObject = root.gameObject;
        Debug.Log("[ExperienceHUD] Added under gameplay HP. Adjust RunExperienceHUD RectTransform and RunLevel in Hierarchy; scene marked dirty, not saved.");
    }
    private static RectTransform Rect(string name, Transform parent) {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false); return rect;
    }
    private static void Stretch(RectTransform rect) {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
