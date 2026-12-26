using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Places the forest's sounds, the Listen button and the light behind spoken words, and rebuilds Settings with their levels.
// Safe to run again. It replaces only the objects it made.
public static class BuildSounds
{
    const string Clips = "Assets/Zuppi/Sound/", Recordings = "Assets/Zuppi/Voice";
    // One recording for each instruction on the board and each clue. See art/source/Voice/RECORDING.md.
    static readonly string[] Lines =
    {
        "choose-plan", "count", "other-bundles", "same-number", "one-bundle-two-bundles", "one-bundle-three-bundles",
        "add-two-bundles", "add-three-bundles", "answer-two-bundles", "answer-three-bundles",
        "tap-number", "tap-hint", "tap-show-me", "tap-check", "tap-build",
        "clue-round-door", "clue-river-turtle", "clue-tall-mushrooms", "clue-river-frog", "clue-square-door",
        "clue-old-stump", "clue-night-light", "clue-shady-turtle", "clue-bees-love",
        "clue-read", "clue-found", "clue-missed", "clue-hinted", "clue-shown"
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
        BuildMission.Set(board, ("voice", voice), ("listen", ListenButton(walk)),
            ("questionLight", WordLight(walk, "Question")), ("cueLight", WordLight(walk, "Cue")));
        ButtonRings(walk, board);
        BuildTreasure.Speak(walk, voice);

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
            new Vector3(-9, 6, 21), new Vector3(12, 6, 22), new Vector3(-14, 6, 31), new Vector3(-7, 6, 41), new Vector3(-4.6f, 5, 28.4f)
        };
        var perches = data.FindProperty("perches");
        perches.arraySize = spots.Length;
        for (var i = 0; i < spots.Length; i++) perches.GetArrayElementAtIndex(i).vector3Value = spots[i];
        data.ApplyModifiedPropertiesWithoutUndo();

        BuildSettings.Place(walk);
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
            Debug.LogWarning("No line in the game is called " + clip.name + ". Check the recording's file name.", clip);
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

    internal static TrailButton Copy(TrailButton like, string name, Transform parent, Vector2 at, Vector2 size, string text)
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
            new Vector2(156, 262), new Vector2(196, 90), "Listen");
        listen.gameObject.SetActive(false);
        return listen;
    }

    // A soft gold band behind words while they are spoken.
    static Image WordLight(ForestWalk walk, string words)
    {
        var card = walk.transform.Find("Explorer HUD/Safe area/Plan board/Card");
        BuildMission.Remove(card, words + " light");
        var label = (RectTransform)card.Find(words);
        var light = BuildMission.Area(words + " light", card, label.anchoredPosition, label.sizeDelta).gameObject.AddComponent<Image>();
        var look = card.Find("Leave").GetComponent<Image>();
        light.sprite = look.sprite;
        light.type = look.type;
        light.pixelsPerUnitMultiplier = look.pixelsPerUnitMultiplier;
        light.color = new Color32(255, 224, 160, 255);
        light.raycastTarget = false;
        // Behind the words, the pictures and the buttons.
        light.transform.SetAsFirstSibling();
        light.gameObject.SetActive(false);
        return light;
    }

    // A gold ring around each button that the voice explains.
    static void ButtonRings(ForestWalk walk, PlanBoard board)
    {
        var card = walk.transform.Find("Explorer HUD/Safe area/Plan board/Card");
        var names = new[] { "Answer 1", "Answer 2", "Answer 3", "Hint", "Show me", "Check", "Build" };
        var data = new SerializedObject(board);
        var rings = data.FindProperty("rings");
        rings.arraySize = names.Length;
        for (var i = 0; i < names.Length; i++)
        {
            var button = card.Find(names[i]);
            BuildMission.Remove(button, names[i] + " ring");
            var area = BuildMission.Area(names[i] + " ring", button, Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = Vector2.one * -9;
            area.offsetMax = Vector2.one * 9;
            var ring = area.gameObject.AddComponent<Image>();
            ring.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Zuppi/Art/Interface/Outline.png");
            ring.type = Image.Type.Sliced;
            ring.color = new Color32(255, 189, 87, 0);
            ring.raycastTarget = false;
            area.gameObject.SetActive(false);
            rings.GetArrayElementAtIndex(i).objectReferenceValue = ring;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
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
}
