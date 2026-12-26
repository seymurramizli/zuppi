using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Gives every label the game's own font, so the Editor and every phone show the same letters.
// Later rebuilds copy existing labels and keep it. Safe to run again.
public static class BuildFont
{
    const string File = "Assets/Zuppi/Art/Interface/Font/Andika-Bold.ttf";
    const string Picker = "Assets/Zuppi/Blockout/ExplorerPicker.prefab";

    // Andika leaves room for tall accents. English needs less, and long messages must fit at 150%.
    const float Spacing = 0.75f;

    [MenuItem("Zuppi/Rebuild font")]
    public static void Run()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(File);
        if (!font) throw new System.InvalidOperationException("The font is missing.");
        var picker = PrefabUtility.LoadPrefabContents(Picker);
        foreach (var label in picker.GetComponentsInChildren<Text>(true)) Use(label, font);
        Fit(picker.transform, "Title", 273, 94);
        PrefabUtility.SaveAsPrefabAsset(picker, Picker);
        PrefabUtility.UnloadPrefabContents(picker);

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EnchantedForest.unity");
        foreach (var label in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Use(label, font);
        // Rebuild the bridge mission next. It copies this card for New adventure.
        var card = (RectTransform)Object.FindAnyObjectByType<ForestWalk>().transform.Find("Explorer HUD/Safe area/Discovery");
        card.sizeDelta = new Vector2(card.sizeDelta.x, 272);
        Fit(card, "Speaker", 88, 90);
        Fit(card, "Observation", -30, 172);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Font rebuilt");
    }

    // Unity counts the blank space above the first line, so the fullest labels need taller boxes at 150%.
    static void Fit(Transform within, string name, float y, float height)
    {
        foreach (var label in within.GetComponentsInChildren<Text>(true))
        {
            if (label.name != name) continue;
            var box = label.rectTransform;
            box.anchoredPosition = new Vector2(box.anchoredPosition.x, y);
            box.sizeDelta = new Vector2(box.sizeDelta.x, height);
            return;
        }
        throw new System.InvalidOperationException("No label called " + name);
    }

    // The file is already bold. Unity would thicken it again.
    static void Use(Text label, Font font)
    {
        if (label.font == font && label.fontStyle == FontStyle.Normal && Mathf.Approximately(label.lineSpacing, Spacing)) return;
        label.font = font;
        label.fontStyle = FontStyle.Normal;
        label.lineSpacing = Spacing;
    }
}
