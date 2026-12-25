using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Places the forest's sounds, their levels and the Read aloud choice in Settings.
// Safe to run again. It replaces only the objects it made.
public static class BuildSounds
{
    const string Clips = "Assets/Zuppi/Sound/", Recordings = "Assets/Zuppi/Voice";
    // One recording for each instruction on the board. See art/source/Voice/RECORDING.md.
    static readonly string[] Lines =
    {
        "choose-plan", "count", "other-bundles", "same-number", "one-bundle-two-bundles", "one-bundle-three-bundles",
        "add-two-bundles", "add-three-bundles", "answer-two-bundles", "answer-three-bundles"
    };

    [MenuItem("Zuppi/Rebuild sounds")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EnchantedForest.unity");
        var folders = new[] { Clips.TrimEnd('/'), Recordings }.Where(AssetDatabase.IsValidFolder).ToArray();
        foreach (var path in AssetDatabase.FindAssets("t:AudioClip", folders).Select(AssetDatabase.GUIDToAssetPath))
            Import(path);

        var walk = Object.FindAnyObjectByType<ForestWalk>();
        var ear = Camera.main;
        if (!ear.GetComponent<AudioListener>()) ear.gameObject.AddComponent<AudioListener>();

        BuildMission.Remove(walk.transform, "Sounds");
        var root = BuildMission.Node("Sounds", walk.transform).transform;
        var air = Source("Air", root, 0, 1, 10);
        air.clip = Clip("ForestAir");
        air.loop = true;
        air.priority = 1;
        // Heard softly from the trailhead, so the river draws a child forward.
        var river = Source("River", root, 1, 5, 60);
        river.clip = Clip("River");
        river.loop = true;
        river.spread = 110;
        river.priority = 0;

        var voice = Voice(walk, root);
        var board = walk.GetComponent<PlanBoard>();
        BuildMission.Set(board, ("voice", voice), ("listen", ListenButton(walk)));

        var tune = Source("Music", root, 0, 1, 10);
        tune.clip = Clip("HarpTune");
        tune.priority = 2;
        if (walk.TryGetComponent<ForestMusic>(out var older)) Object.DestroyImmediate(older);
        var music = walk.gameObject.AddComponent<ForestMusic>();
        BuildMission.Set(music, ("source", tune), ("voice", voice), ("board", board));

        if (walk.TryGetComponent<ForestSounds>(out var old)) Object.DestroyImmediate(old);
        var sounds = walk.gameObject.AddComponent<ForestSounds>();
        BuildMission.Set(sounds, ("walker", Object.FindAnyObjectByType<TrailWalker>()), ("deck", Object.FindAnyObjectByType<BridgeDeck>()),
            ("ear", ear.transform), ("voice", voice), ("air", air), ("river", river), ("bird", Source("Bird", root, 1, 7, 60)),
            ("steps", Source("Steps", root, 0, 1, 10)), ("wood", Source("Wood", root, 0, 1, 10)), ("uncovered", Clip("PlanksUncovered")));
        var data = new SerializedObject(sounds);
        Fill(data, "calls", "Bird");
        Fill(data, "trail", "StepTrail");
        Fill(data, "boards", "StepBoards");
        Fill(data, "planks", "Plank", "PlanksUncovered");
        // Among the trees on both banks, never right beside the path.
        var spots = new[]
        {
            new Vector3(-13, 5, -4), new Vector3(9, 5, -5), new Vector3(-13, 6, 5), new Vector3(10, 6, 5),
            new Vector3(-9, 6, 21), new Vector3(12, 6, 22)
        };
        var perches = data.FindProperty("perches");
        perches.arraySize = spots.Length;
        for (var i = 0; i < spots.Length; i++) perches.GetArrayElementAtIndex(i).vector3Value = spots[i];
        data.ApplyModifiedPropertiesWithoutUndo();

        Levels(walk);
        BuildMission.Set(walk, ("sounds", sounds), ("music", music), ("voice", voice));
        if (!sounds.Ready || !music.Ready || !voice.Ready || !walk.GetComponent<ForestSettings>().Ready) throw new System.InvalidOperationException("The forest sounds are incomplete.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Forest sounds rebuilt");
    }

    static AudioClip Clip(string name) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>(Clips + name + ".wav") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(Clips + name + ".ogg");

    static BoardVoice Voice(ForestWalk walk, Transform root)
    {
        if (walk.TryGetComponent<BoardVoice>(out var old)) Object.DestroyImmediate(old);
        var voice = walk.gameObject.AddComponent<BoardVoice>();
        BuildMission.Set(voice, ("source", Source("Voice", root, 0, 1, 10)));
        if (!AssetDatabase.IsValidFolder(Recordings)) return voice;

        var found = AssetDatabase.FindAssets("t:AudioClip", new[] { Recordings }).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        foreach (var clip in found.Where(clip => !Lines.Contains(clip.name)))
            Debug.LogWarning("No line on the board is called " + clip.name + ". Check the recording's file name.", clip);
        var missing = Lines.Where(line => found.All(clip => clip.name != line)).ToArray();
        if (missing.Length > 0) Debug.Log("Still to record: " + string.Join(", ", missing));
        var used = Lines.Select(line => found.FirstOrDefault(clip => clip.name == line)).Where(clip => clip).ToArray();
        var data = new SerializedObject(voice);
        var list = data.FindProperty("lines");
        list.arraySize = used.Length;
        for (var i = 0; i < used.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = used[i];
        data.ApplyModifiedPropertiesWithoutUndo();
        return voice;
    }

    static TrailButton Copy(TrailButton like, string name, Transform parent, Vector2 at, Vector2 size, string text)
    {
        BuildMission.Remove(parent, name);
        var made = Object.Instantiate(like.gameObject, parent).GetComponent<TrailButton>();
        made.name = name;
        made.gameObject.SetActive(true);
        var rect = (RectTransform)made.transform;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        made.GetComponentInChildren<Text>(true).text = text;
        // The dark border marks a selected choice, and these are plain actions.
        made.GetComponent<Outline>().enabled = false;
        return made;
    }

    static TrailButton ListenButton(ForestWalk walk)
    {
        var card = walk.transform.Find("Explorer HUD/Safe area/Plan board/Card");
        var listen = Copy(card.Find("Change plan").GetComponent<TrailButton>(), "Listen", card,
            new Vector2(122, 262), new Vector2(196, 90), "Listen");
        listen.gameObject.SetActive(false);
        return listen;
    }

    static void Fill(SerializedObject data, string field, string prefix, string except = null)
    {
        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Clips.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => clip.name.StartsWith(prefix) && clip.name != except)
            .OrderBy(clip => clip.name, System.StringComparer.Ordinal).ToArray();
        var list = data.FindProperty(field);
        list.arraySize = clips.Length;
        for (var i = 0; i < clips.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
    }

    static void Import(string path)
    {
        var import = (AudioImporter)AssetImporter.GetAtPath(path);
        var settings = import.defaultSampleSettings;
        var isLong = path.EndsWith(".ogg") || path.StartsWith(Recordings);
        // Short sounds start without a decoding delay. Long ones and speech stay compressed in memory.
        settings.loadType = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = isLong ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        settings.quality = 0.6f;
        settings.preloadAudioData = true;
        import.defaultSampleSettings = settings;
        import.SaveAndReimport();
    }

    static AudioSource Source(string name, Transform root, float space, float near, float far)
    {
        var source = BuildMission.Node(name, root).AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = space;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = near;
        source.maxDistance = far;
        source.dopplerLevel = 0;
        return source;
    }

    // Settings has a page for the display and controls, and one for sound.
    static void Levels(ForestWalk walk)
    {
        var panel = (RectTransform)walk.transform.Find("Explorer HUD/Safe area/Forest settings/Preferences");
        var settings = walk.GetComponent<ForestSettings>();
        foreach (var name in new[] { "Music", "Sounds", "Voice", "Read aloud" }) BuildMission.Remove(panel, name);
        const float gap = 126;
        panel.sizeDelta = new Vector2(922, 660);
        var heading = (RectTransform)panel.Find("Heading");
        heading.sizeDelta = new Vector2(270, 92);
        heading.anchoredPosition = new Vector2(-280, 2 * gap);
        var done = (RectTransform)panel.Find("Done");
        done.anchoredPosition = new Vector2(316, 2 * gap);
        var rows = new[] { "Text size", "Controls", "Camera", "Effects" };
        for (var i = 0; i < rows.Length; i++) ((RectTransform)panel.Find(rows[i])).anchoredPosition = new Vector2(0, (1 - i) * gap);

        var turn = Copy(panel.Find("Text size/125%").GetComponent<TrailButton>(), "Turn page", panel,
            new Vector2(84, 2 * gap), new Vector2(216, 96), "Sound");
        turn.image.color = new Color32(206, 232, 207, 255);
        BuildMission.Set(settings, ("turnPage", turn), ("turnPageLabel", turn.GetComponentInChildren<Text>(true)));

        var data = new SerializedObject(settings);
        var display = data.FindProperty("displayRows");
        display.arraySize = rows.Length;
        for (var i = 0; i < rows.Length; i++) display.GetArrayElementAtIndex(i).objectReferenceValue = panel.Find(rows[i]).gameObject;
        Level(panel, data.FindProperty("music"), "Music", 1 * gap, 6);
        Level(panel, data.FindProperty("sounds"), "Sounds", 0, 7);
        Level(panel, data.FindProperty("voice"), "Voice", -1 * gap, 10);
        data.ApplyModifiedPropertiesWithoutUndo();
        ReadAloud(panel, settings, -2 * gap);
    }

    static void ReadAloud(RectTransform panel, ForestSettings settings, float y)
    {
        var row = Object.Instantiate(panel.Find("Effects").gameObject, panel).transform;
        row.name = "Read aloud";
        ((RectTransform)row).anchoredPosition = new Vector2(0, y);
        row.Find("Name").GetComponent<Text>().text = "Read aloud";
        TrailButton Choice(string from, string to)
        {
            var button = row.Find(from).GetComponent<TrailButton>();
            button.name = to;
            button.GetComponentInChildren<Text>(true).text = to;
            return button;
        }

        TrailButton on = Choice("Full", "On"), off = Choice("Reduced", "Off");
        row.gameObject.SetActive(false);
        var data = new SerializedObject(settings);
        data.FindProperty("readAloudRow").objectReferenceValue = row.gameObject;
        var choices = data.FindProperty("readAloud");
        choices.arraySize = 2;
        choices.GetArrayElementAtIndex(0).objectReferenceValue = on;
        choices.GetArrayElementAtIndex(1).objectReferenceValue = off;
        data.ApplyModifiedPropertiesWithoutUndo();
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
