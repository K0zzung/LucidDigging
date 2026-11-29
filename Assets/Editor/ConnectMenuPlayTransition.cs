using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit native Editor wiring; never rewrites Scene YAML or changes button callbacks.
public static class ConnectMenuPlayTransition
{
    [MenuItem("Tools/Lucid Digging/Connect PLAY Descent %#k")]
    public static void Connect() {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var owner = Object.FindObjectOfType<MainMenuUIController>(true);
        if (owner == null) return;
        var menu = new SerializedObject(owner);
        var root = menu.FindProperty("menuRoot").objectReferenceValue as GameObject;
        var play = menu.FindProperty("playButtonRoot").objectReferenceValue as GameObject;
        var shop = menu.FindProperty("readyUI").objectReferenceValue as GameObject;
        var bg = root != null ? root.transform.Find("BG") as RectTransform : null;
        if (root == null || play == null || shop == null || bg == null) {
            Debug.LogError("PLAY descent: assign existing MenuRoot, PLAY, SHOP and menu BG first."); return;
        }
        var transition = owner.GetComponent<MainMenuPlayTransition>();
        bool added = transition == null;
        if (added) transition = Undo.AddComponent<MainMenuPlayTransition>(owner.gameObject);
        var settings = new SerializedObject(transition);
        settings.FindProperty("menuRoot").objectReferenceValue = root;
        settings.FindProperty("playButton").objectReferenceValue = play.GetComponent<Button>();
        settings.FindProperty("shopButton").objectReferenceValue = shop.GetComponent<Button>();
        settings.FindProperty("background").objectReferenceValue = bg;
        // Only the UI preview in this background. Never touch the world Preview_Player.
        var preview = bg.GetComponentInChildren<RawImage>(true);
        settings.FindProperty("playerPreview").objectReferenceValue = preview != null ? preview.rectTransform : null;
        settings.FindProperty("menuInputGroup").objectReferenceValue = Group(root);
        var groups = settings.FindProperty("menuButtonGroups"); groups.arraySize = 2;
        groups.GetArrayElementAtIndex(0).objectReferenceValue = Group(play);
        groups.GetArrayElementAtIndex(1).objectReferenceValue = Group(shop);
        // Optional logo: only connect a pre-existing logo; never create art or title UI.
        foreach (var candidate in root.GetComponentsInChildren<RectTransform>(true)) {
            if (candidate.name != "LucidDiggingLogo" && candidate.name != "TitleLogo") continue;
            settings.FindProperty("titleLogo").objectReferenceValue = Group(candidate.gameObject); break;
        }
        Camera camera = null;
        foreach (var candidate in Object.FindObjectsOfType<Camera>(true))
            if (candidate.CompareTag("MainCamera") && candidate.targetTexture == null) { camera = candidate; break; }
        Color menuColor = SampleBottom(bg.GetComponent<Image>());
        if (camera != null) {
            settings.FindProperty("mainCamera").objectReferenceValue = camera;
            if (added) {
                settings.FindProperty("gameplayBackgroundColor").colorValue = camera.backgroundColor;
                settings.FindProperty("gameplayClearFlags").intValue = (int)camera.clearFlags;
            }
            settings.FindProperty("menuBackgroundColor").colorValue = menuColor;
            Undo.RecordObject(camera, "Match menu backdrop to current BG");
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = menuColor;
            EditorUtility.SetDirty(camera);
        }
        settings.ApplyModifiedProperties(); EditorUtility.SetDirty(transition);
        menu.FindProperty("playTransition").objectReferenceValue = transition;
        menu.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
        EditorSceneManager.SaveScene(owner.gameObject.scene);
        Selection.activeGameObject = owner.gameObject;
        Debug.Log("PLAY descent connected. Current BG retained. Menu backdrop #" + ColorUtility.ToHtmlStringRGB(menuColor) +
            ". No separate floor assigned; only the menu RawImage falls.");
    }
    private static CanvasGroup Group(GameObject target) {
        var group = target.GetComponent<CanvasGroup>();
        return group != null ? group : Undo.AddComponent<CanvasGroup>(target);
    }
    private static Color SampleBottom(Image image) {
        Color fallback = new Color32(38, 54, 108, 255);
        if (image == null || image.sprite == null || image.sprite.texture == null) return fallback;
        string path = AssetDatabase.GetAssetPath(image.sprite.texture);
        if (!File.Exists(path)) return fallback;
        Texture2D copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try {
            if (!ImageConversion.LoadImage(copy, File.ReadAllBytes(path))) return fallback;
            var sprite = image.sprite;
            var rect = sprite.rect;
            var red = new List<float>(64); var green = new List<float>(64); var blue = new List<float>(64);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) {
                int px = Mathf.Clamp(Mathf.FloorToInt((rect.x + rect.width * (.25f + (x + .5f) / 16f)) / sprite.texture.width * copy.width), 0, copy.width - 1);
                int py = Mathf.Clamp(Mathf.FloorToInt((rect.y + rect.height * ((y + .5f) * .12f / 8f)) / sprite.texture.height * copy.height), 0, copy.height - 1);
                var color = copy.GetPixel(px, py);
                if (color.a < .5f) continue;
                red.Add(color.r); green.Add(color.g); blue.Add(color.b);
            }
            if (red.Count == 0) return fallback;
            red.Sort(); green.Sort(); blue.Sort();
            return new Color(red[red.Count / 2], green[green.Count / 2], blue[blue.Count / 2], 1f);
        }
        finally { Object.DestroyImmediate(copy); }
    }
}
