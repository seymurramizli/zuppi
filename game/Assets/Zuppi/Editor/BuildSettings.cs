using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Arranges Settings into a Display, a Walking and a Sound tab.
// Safe to run again. It replaces only the objects it made.
public static class BuildSettings
{
    const float Gap = 126;

    [MenuItem("Zuppi/Rebuild settings")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EnchantedForest.unity");
        Place(Object.FindAnyObjectByType<ForestWalk>());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Settings rebuilt");
    }

    internal static void Place(ForestWalk walk)
    {
        var panel = (RectTransform)walk.transform.Find("Explorer HUD/Safe area/Forest settings/Preferences");
        var settings = walk.GetComponent<ForestSettings>();
        foreach (var name in new[] { "Heading", "Turn page", "Music", "Sounds", "Voice", "Read aloud", "Walk by", "Walk by note" })
            BuildMission.Remove(panel, name);
        panel.sizeDelta = new Vector2(922, 660);
        ((RectTransform)panel.Find("Done")).anchoredPosition = new Vector2(333, 2 * Gap);

        var data = new SerializedObject(settings);
        var names = new[] { "Display", "Walking", "Sound" };
        var tabs = new Object[names.Length];
        for (var i = 0; i < names.Length; i++)
            tabs[i] = BuildSounds.Copy(panel.Find("Text size/125%").GetComponent<TrailButton>(), names[i] + " tab", panel,
                new Vector2(-334 + i * 222, 2 * Gap), new Vector2(206, 96), names[i]);
        Fill(data, "tabs", tabs);

        // Display
        Fill(data, "displayRows", Row(panel, "Text size", 1), Row(panel, "Controls", 0), Row(panel, "Effects", -1));

        // Walking
        var walkBy = TwoChoices(panel, "Walk by", 1, "Stick", "Tap", out var stick, out var tap);
        // The stick itself is called Stick, so these buttons have fuller names.
        stick.name = "Walk by stick";
        tap.name = "Walk by tap";
        var note = Object.Instantiate(panel.Find("Effects/Name").gameObject, panel).GetComponent<Text>();
        note.name = "Walk by note";
        note.text = "With Tap, touch a place and your explorer walks there. You can still use the stick.";
        note.rectTransform.anchoredPosition = new Vector2(0, -1.4f * Gap);
        note.rectTransform.sizeDelta = new Vector2(840, 190);
        note.gameObject.SetActive(false);
        Fill(data, "walkStyles", stick, tap);
        Fill(data, "walkingRows", walkBy, Row(panel, "Camera", 0), note.gameObject);
        panel.Find("Camera").gameObject.SetActive(false);

        // Sound
        Level(panel, data.FindProperty("music"), "Music", 1 * Gap, 6);
        Level(panel, data.FindProperty("sounds"), "Sounds", 0, 7);
        Level(panel, data.FindProperty("voice"), "Voice", -1 * Gap, 10);
        data.FindProperty("readAloudRow").objectReferenceValue = TwoChoices(panel, "Read aloud", -2, "On", "Off", out var on, out var off);
        Fill(data, "readAloud", on, off);
        data.ApplyModifiedPropertiesWithoutUndo();
        foreach (var screen in new[] { "Forest settings", "Paused", "Start over" }) Shade(panel.parent.parent.Find(screen));
        if (!settings.Ready) throw new System.InvalidOperationException("Settings are incomplete.");
    }

    // Moves a screen's dimming onto a child that also reaches past the safe area, around a camera cutout.
    static void Shade(Transform screen)
    {
        if (!screen.TryGetComponent<Image>(out var old)) return;
        var shade = BuildMission.Area("Shade", screen, Vector2.zero, new Vector2(800, 800));
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.SetAsFirstSibling();
        shade.gameObject.AddComponent<Image>().color = old.color;
        Object.DestroyImmediate(old);
    }

    static void Fill(SerializedObject data, string field, params Object[] items)
    {
        var list = data.FindProperty(field);
        list.arraySize = items.Length;
        for (var i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static GameObject Row(Transform panel, string name, int line)
    {
        var row = (RectTransform)panel.Find(name);
        row.anchoredPosition = new Vector2(0, line * Gap);
        return row.gameObject;
    }

    static GameObject TwoChoices(Transform panel, string name, int line, string first, string second,
        out TrailButton firstButton, out TrailButton secondButton)
    {
        var made = Object.Instantiate(panel.Find("Effects").gameObject, panel);
        made.name = name;
        made.transform.Find("Name").GetComponent<Text>().text = name;
        TrailButton Choice(string from, string to)
        {
            var button = made.transform.Find(from).GetComponent<TrailButton>();
            button.name = to;
            button.GetComponentInChildren<Text>(true).text = to;
            return button;
        }

        firstButton = Choice("Full", first);
        secondButton = Choice("Reduced", second);
        made.SetActive(false);
        Row(panel, name, line);
        return made;
    }

    static void Level(RectTransform panel, SerializedProperty slot, string name, float y, int usual)
    {
        var row = Object.Instantiate(panel.Find("Effects").gameObject, panel).transform;
        row.name = name;
        ((RectTransform)row).anchoredPosition = new Vector2(0, y);
        foreach (var button in row.GetComponentsInChildren<TrailButton>(true)) Object.DestroyImmediate(button.gameObject);
        var label = row.Find("Name").GetComponent<Text>();
        label.text = name;

        var look = panel.Find("Done").GetComponent<Image>();
        Image Paint(string name, Transform parent, Vector2 size, Color color)
        {
            var image = BuildMission.Area(name, parent, Vector2.zero, size).gameObject.AddComponent<Image>();
            image.sprite = look.sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = look.pixelsPerUnitMultiplier;
            image.color = color;
            return image;
        }

        const float knob = 72;
        var area = BuildMission.Area(name + " level", row, new Vector2(66, 0), new Vector2(428, 96));
        // The whole height accepts a finger, not only the thin bar.
        var touch = area.gameObject.AddComponent<Image>();
        touch.color = Color.clear;
        Paint("Bar", area, new Vector2(428, 28), new Color32(206, 232, 207, 255)).raycastTarget = false;
        var track = BuildMission.Area("Track", area, Vector2.zero, new Vector2(428 - knob, 28));
        var fill = Paint("Fill", track, new Vector2(knob, 0), look.color);
        fill.raycastTarget = false;
        var handle = Paint("Handle", track, new Vector2(knob, knob - 28), new Color32(255, 189, 87, 255));
        var edge = handle.gameObject.AddComponent<Outline>();
        edge.effectColor = label.color;
        edge.effectDistance = new Vector2(2, -2);

        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.minValue = 0;
        slider.maxValue = ForestSounds.Loudest;
        slider.wholeNumbers = true;
        slider.value = usual;

        var number = Object.Instantiate(label.gameObject, row).GetComponent<Text>();
        number.name = name + " number";
        number.text = usual.ToString();
        number.alignment = TextAnchor.MiddleCenter;
        number.rectTransform.anchoredPosition = new Vector2(352, 0);
        number.rectTransform.sizeDelta = new Vector2(120, 94);

        row.gameObject.SetActive(false);
        slot.FindPropertyRelative("row").objectReferenceValue = row.gameObject;
        slot.FindPropertyRelative("slider").objectReferenceValue = slider;
        slot.FindPropertyRelative("number").objectReferenceValue = number;
    }
}
