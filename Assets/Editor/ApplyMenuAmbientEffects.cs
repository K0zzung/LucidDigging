using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyMenuAmbientEffects
{
    [MenuItem("Tools/Lucid Digging/Apply Menu Ambient Effects %#j")]
    public static void Apply() {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var menu = Object.FindObjectOfType<MainMenuUIController>(true);
        if (menu == null) return;
        var owner = new SerializedObject(menu);
        var menuRoot = owner.FindProperty("menuRoot").objectReferenceValue as GameObject;
        if (menuRoot == null) return;
        var layer = menuRoot.transform.Find("MenuAmbientLayer") as RectTransform;
        if (layer == null) {
            var go = new GameObject("MenuAmbientLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(MenuAmbientEffects));
            Undo.RegisterCreatedObjectUndo(go, "Add menu ambient particles");
            go.layer = menuRoot.layer;
            layer = (RectTransform)go.transform;
            layer.SetParent(menuRoot.transform, false);
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.localScale = Vector3.one;
        }
        var canvas=menuRoot.GetComponentInParent<UnityEngine.Canvas>();
        var viewport=canvas!=null?canvas.rootCanvas.transform as RectTransform:null;
        if(viewport!=null) {
            layer.anchorMin=layer.anchorMax=layer.pivot=new Vector2(.5f,.5f);
            var corners=new Vector3[4];viewport.GetWorldCorners(corners);
            var bottom=menuRoot.transform.InverseTransformPoint(corners[0]);
            var top=menuRoot.transform.InverseTransformPoint(corners[2]);
            var parent=(RectTransform)menuRoot.transform;
            layer.anchoredPosition=new Vector2((bottom.x+top.x)*.5f-parent.rect.center.x,(bottom.y+top.y)*.5f-parent.rect.center.y);
            layer.sizeDelta=new Vector2(Mathf.Abs(top.x-bottom.x),Mathf.Abs(top.y-bottom.y));
        }
        var bg = menuRoot.transform.Find("BG");
        layer.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
        var effects = layer.GetComponent<MenuAmbientEffects>();
        if (effects == null) effects = Undo.AddComponent<MenuAmbientEffects>(layer.gameObject);
        Undo.RecordObject(effects, "Connect menu effects visibility");
        effects.raycastTarget = false; effects.color = Color.white;
        var settings = new SerializedObject(effects);
        settings.FindProperty("menuVisibilityRoot").objectReferenceValue = menuRoot;
        settings.FindProperty("viewport").objectReferenceValue = viewport;
        settings.FindProperty("shopPanel").objectReferenceValue = owner.FindProperty("shopPanel").objectReferenceValue;
        settings.FindProperty("hideWhileShopOpen").boolValue = true;
        settings.ApplyModifiedProperties();
        EditorUtility.SetDirty(effects);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        EditorSceneManager.SaveScene(menu.gameObject.scene);
        Selection.activeGameObject = layer.gameObject;
        Debug.Log("Main menu ambient particles connected and saved. Existing background and buttons preserved.");
    }
}
