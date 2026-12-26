using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Zuppi.Exploration;

// Places the treasure trail across the bridge: its ground and edges, the clue places, the basket's note and the clue card.
// BuildForest grows the wood around it. Safe to run again. It replaces only the objects it made.
public static class BuildTreasure
{
    const string Forest = "Assets/Zuppi/Art/Forest/";

    internal readonly struct Place
    {
        public readonly string id, group, name;
        public readonly Vector3 at;
        // Zero faces the child who comes from the bridge.
        public readonly float yaw;

        public Place(string id, string name, float x, float z, float yaw)
        {
            this.id = id;
            this.name = name;
            this.yaw = yaw;
            at = new Vector3(x, 0, z);
            group = id.Split('.')[0] switch { "door" => "doors", "stone" => "stones", _ => "leaves" };
        }
    }

    // The same names as in Content/follow-clues.json.
    internal static readonly Place[] Spots =
    {
        new Place("door.round-bird", "Round door and bird", -9.2f, 24.8f, -56),
        new Place("door.round-lantern", "Round door and lantern", -11.2f, 30, -76),
        new Place("door.square-bird", "Square door and bird", -10.1f, 35.2f, -62),
        new Place("stone.turtle-river", "Turtle by the river", 4.6f, 25.8f, 40),
        new Place("stone.frog-river", "Frog by the river", 5, 31.8f, 50),
        new Place("stone.turtle-tree", "Turtle under the tree", BuildForest.Arch.x, BuildForest.Arch.z, -28),
        new Place("leaves.mushrooms", "Leaves by the mushrooms", -6, 38, 12),
        new Place("leaves.stump", "Leaves by the stump", -2.5f, 38.5f, 0),
        new Place("leaves.flowers", "Leaves by the flowers", 1.4f, 37.7f, -14)
    };

    // From art/source/Forest/Trail/ASSET.md, turned from Blender's axes to Unity's.
    static readonly Vector3 DoorHinge = new Vector3(-0.43f, 0.25f, -0.64f), Ornament = new Vector3(0, 1.7f, 0.035f), LidHinge = new Vector3(0, 0.4f, 0.275f);

    internal static TreasureStory Build(ForestWalk walk, Transform hud, NotePanel note, RectTransform goalWords)
    {
        foreach (var path in new[] { "StumpHouseRound", "StumpHouseSquare", "DoorRound", "DoorSquare", "TopBird", "TopLantern", "StoneTurtle",
            "StoneFrog", "MushroomTall", "OldStump", "LeafPile", "LeafPileOpen", "Chest", "ChestLid", "TreasureLantern", "TreasureShell", "TreasureBell", "NoteScroll" })
            BuildForest.Import(Forest + "Models/" + path + ".fbx");

        Ground();
        var old = GameObject.Find("Treasure trail");
        if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Treasure trail").transform;
        var views = Spots.Select(spot => Spot(spot, root)).ToArray();

        var basket = BuildMission.Node("Note basket", root);
        basket.transform.position = new Vector3(1, 0, 19.5f);
        var box = basket.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.35f, 0);
        box.size = new Vector3(0.6f, 0.7f, 0.6f);
        // Standing up out of the basket, so a child sees it from the bridge.
        var scroll = Piece("NoteScroll", basket.transform, new Vector3(-0.04f, 0.42f, 0.02f));
        scroll.transform.localRotation = Quaternion.Euler(0, 18, 62) * scroll.transform.localRotation;
        scroll.transform.localScale *= 1.35f;

        var ring = BuildMission.Node("Clue ring", root);
        ring.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Forest + "Models/WalkMarker.asset");
        var look = ring.AddComponent<MeshRenderer>();
        look.sharedMaterials = new[] { Material("Walk marker"), Material("Walk marker edge") };
        look.shadowCastingMode = ShadowCastingMode.Off;
        look.receiveShadows = false;
        ring.transform.localScale = Vector3.one * 1.3f;
        ring.SetActive(false);

        var voice = walk.GetComponent<BoardVoice>();
        var card = Card(walk, hud, voice, out var panel);
        var story = BuildMission.Fresh<TreasureStory>(walk);
        BuildMission.Set(story, ("content", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Zuppi/Content/follow-clues.json")),
            ("focus", walk.GetComponent<ForestFocus>()), ("note", note), ("card", card), ("voice", voice), ("scroll", scroll),
            ("patch", Object.FindAnyObjectByType<ExplorerAppearance>().GetComponentsInChildren<Transform>(true).First(part => part.name == "Trail patch").gameObject),
            ("patchPicture", BuildMission.Picture("TrailPatch")), ("ring", ring), ("read", ReadButton(goalWords)), ("goalWords", goalWords));
        var data = new SerializedObject(story);
        var list = data.FindProperty("spots");
        list.arraySize = views.Length;
        for (var i = 0; i < views.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = views[i];
        data.ApplyModifiedPropertiesWithoutUndo();
        BuildMission.Set(walk, ("clueCard", panel));
        if (!story.Ready) throw new System.InvalidOperationException("The treasure trail is incomplete.");
        return story;
    }

    // Rebuilding the sounds makes a new voice.
    internal static void Speak(ForestWalk walk, BoardVoice voice)
    {
        BuildMission.Set(walk.GetComponent<ClueCard>(), ("voice", voice));
        BuildMission.Set(walk.GetComponent<TreasureStory>(), ("voice", voice));
    }

    internal static void AddLandmarks(SerializedProperty list)
    {
        void Add(string name, string id)
        {
            list.arraySize++;
            var item = list.GetArrayElementAtIndex(list.arraySize - 1);
            item.FindPropertyRelative("bounds").objectReferenceValue = GameObject.Find("Treasure trail").transform.Find(name).GetComponent<BoxCollider>();
            item.FindPropertyRelative("id").stringValue = id;
            item.FindPropertyRelative("verb").stringValue = "Look";
        }
        Add("Note basket", "basket");
        foreach (var spot in Spots) Add(spot.name, spot.id);
    }

    // ---- ground ------------------------------------------------------------
    static void Ground()
    {
        var overlook = GameObject.Find("Overlook").transform;
        BuildMission.Remove(overlook, "Far ground");
        var root = BuildMission.Node("Far ground", overlook).transform;
        const float south = 17.9f, west = BuildForest.FarWest, north = BuildForest.FarNorth;
        var ground = root.gameObject.AddComponent<BoxCollider>();
        ground.center = new Vector3((west + 7) / 2, -0.5f, (south + north) / 2);
        ground.size = new Vector3(8 - west, 1, north - south + 1);

        BuildMission.Wall(root, new Vector3(west - 0.5f, 1, (south + north) / 2), new Vector3(1, 3, north - south + 2));
        BuildMission.Wall(root, new Vector3((west + 7) / 2, 1, north + 0.5f), new Vector3(8 - west, 3, 1));
        // Either side of the bridge.
        BuildMission.Wall(root, new Vector3((west - 1.55f) / 2, 1, south), new Vector3(-1.55f - west, 3, 0.6f));
        BuildMission.Wall(root, new Vector3(2.6f, 1, south), new Vector3(2.1f, 3, 0.6f));
        // The river bends, so its edge is a row of short walls that overlap at the corners.
        const float stretch = 1.5f;
        for (var z = south; z < north; z += stretch)
        {
            Vector3 a = new Vector3(BuildForest.FarEast(z), 1, z), b = new Vector3(BuildForest.FarEast(z + stretch), 1, z + stretch);
            BuildMission.Wall(root, Vector3.zero, new Vector3(1, 3, (b - a).magnitude + 0.7f));
            var wall = root.GetChild(root.childCount - 1);
            wall.rotation = Quaternion.LookRotation(b - a);
            wall.position = (a + b) / 2 + wall.right * 0.5f;
        }

        // Trunks also hold the camera back, as they do on the near bank.
        foreach (var tree in BuildForest.FarTrees) Trunk(root, new Vector3(tree.x, 0, tree.y), 0.38f * tree.z, 4);
        var turn = Quaternion.Euler(0, 12, 0);
        // The legs of the bent tree lean a little, so one post each side is enough.
        Trunk(root, BuildForest.Arch + turn * new Vector3(-2.15f, 0, 0) * BuildForest.ArchSize, 0.6f, 2.9f);
        Trunk(root, BuildForest.Arch + turn * new Vector3(2.0f, 0, 0) * BuildForest.ArchSize, 0.48f, 2.3f);
    }

    static void Trunk(Transform root, Vector3 at, float radius, float height)
    {
        var post = BuildMission.Node("Trunk", root).AddComponent<CapsuleCollider>();
        post.transform.position = at;
        post.radius = radius;
        post.height = height;
        post.center = new Vector3(0, height / 2, 0);
    }

    // ---- the clue places ---------------------------------------------------
    static ClueSpotView Spot(Place place, Transform root)
    {
        var made = BuildMission.Node(place.name, root);
        made.transform.SetPositionAndRotation(place.at, Quaternion.Euler(0, place.yaw, 0));
        var box = made.AddComponent<BoxCollider>();
        (box.center, box.size) = place.group switch
        {
            "doors" => (new Vector3(0, 0.85f, 0), new Vector3(1.5f, 1.7f, 1.35f)),
            "stones" => (new Vector3(0, 0.42f, 0), new Vector3(1.35f, 0.84f, 1.1f)),
            _ => (new Vector3(0, 0.25f, 0), new Vector3(1, 0.5f, 0.9f))
        };
        Transform hinge = null, treasure = null;
        GameObject covered = null, revealed = null;
        var opened = Vector3.zero;
        switch (place.group)
        {
            case "doors":
                var shape = place.id.Contains("round") ? "Round" : "Square";
                Piece("StumpHouse" + shape, made.transform, Vector3.zero);
                hinge = Hinge("Hinge", made.transform, DoorHinge);
                Piece("Door" + shape, hinge, Vector3.zero);
                opened = new Vector3(0, 100, 0);
                Piece(place.id.EndsWith("lantern") ? "TopLantern" : "TopBird", made.transform, Ornament);
                break;
            case "stones":
                Piece(place.id.Contains("turtle") ? "StoneTurtle" : "StoneFrog", made.transform, Vector3.zero);
                break;
            default:
                covered = Piece("LeafPile", made.transform, Vector3.zero);
                revealed = BuildMission.Node("Chest found", made.transform);
                Piece("LeafPileOpen", revealed.transform, Vector3.zero);
                Piece("Chest", revealed.transform, Vector3.zero);
                hinge = Hinge("Hinge", revealed.transform, LidHinge);
                Piece("ChestLid", hinge, Vector3.zero);
                opened = new Vector3(108, 0, 0);
                treasure = BuildMission.Node("Treasure", revealed.transform).transform;
                treasure.localPosition = new Vector3(0, 0.262f, 0);
                Piece(place.id switch { "leaves.mushrooms" => "TreasureLantern", "leaves.stump" => "TreasureShell", _ => "TreasureBell" }, treasure, Vector3.zero);
                revealed.SetActive(false);
                if (place.id == "leaves.mushrooms")
                    foreach (var side in new[] { -1, 1 })
                        Beside("MushroomTall", made.transform, new Vector3(side * 0.98f, 0, 0.12f), side * 40, side < 0 ? 1.08f : 0.94f, 0.16f, 1.1f);
                if (place.id == "leaves.stump") Beside("OldStump", made.transform, new Vector3(1.12f, 0, 0.16f), 25, 1, 0.42f, 0.9f);
                break;
        }
        var view = made.AddComponent<ClueSpotView>();
        var data = new SerializedObject(view);
        data.FindProperty("id").stringValue = place.id;
        data.FindProperty("group").stringValue = place.group;
        data.FindProperty("hinge").objectReferenceValue = hinge;
        data.FindProperty("opened").vector3Value = opened;
        data.FindProperty("covered").objectReferenceValue = covered;
        data.FindProperty("revealed").objectReferenceValue = revealed;
        data.FindProperty("treasure").objectReferenceValue = treasure;
        data.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    static Transform Hinge(string name, Transform parent, Vector3 at)
    {
        var hinge = BuildMission.Node(name, parent).transform;
        hinge.localPosition = at;
        return hinge;
    }

    static void Beside(string piece, Transform parent, Vector3 at, float yaw, float scale, float radius, float height)
    {
        var made = Piece(piece, parent, at);
        made.transform.localRotation = Quaternion.Euler(0, yaw, 0) * made.transform.localRotation;
        made.transform.localScale *= scale;
        Trunk(parent, parent.TransformPoint(at), radius, height);
    }

    static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(Forest + "Materials/" + name + ".mat");

    static GameObject Piece(string name, Transform parent, Vector3 at)
    {
        var made = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Forest + "Models/" + name + ".fbx"), parent);
        made.name = name;
        made.transform.localPosition = at;
        foreach (var part in made.GetComponentsInChildren<Renderer>())
            part.sharedMaterials = part.sharedMaterials.Select(slot => Material(slot.name.Split(' ', '.')[0])).ToArray();
        return made;
    }

    // ---- interface ---------------------------------------------------------
    static TrailButton ReadButton(RectTransform goalWords)
    {
        var button = BuildMission.Press(BuildMission.Teal, "Read clue", goalWords.parent, new Vector2(116, 0), new Vector2(116, 84), "Read");
        button.gameObject.SetActive(false);
        return button;
    }

    static ClueCard Card(ForestWalk walk, Transform hud, BoardVoice voice, out Transform root)
    {
        BuildMission.Remove(hud, "Clue card");
        var panel = BuildMission.Area("Clue card", hud, Vector2.zero, Vector2.zero);
        root = panel;
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.SetSiblingIndex(hud.Find("Plan board").GetSiblingIndex());
        var shade = BuildMission.Area("Shade", panel, Vector2.zero, Vector2.zero);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.one * -400;
        shade.offsetMax = Vector2.one * 400;
        shade.gameObject.AddComponent<Image>().color = new Color32(17, 48, 51, 150);

        var card = BuildMission.Area("Card", panel, Vector2.zero, new Vector2(1200, 690));
        card.gameObject.AddComponent<Image>().sprite = BuildMission.Picture("Board");
        card.gameObject.AddComponent<FitPanel>();
        BuildMission.Show("Zuppi", card, new Vector2(-655, -20), new Vector2(270, 270), BuildMission.Picture("ZuppiPeek"));
        var title = BuildMission.Words("Clue title", card, new Vector2(-250, 262), new Vector2(560, 90), 32, BuildMission.Ink);
        var clueLight = Light("Clue light", card, new Vector2(0, 62), hud);
        var cueLight = Light("Help light", card, new Vector2(0, -138), hud);
        var clue = BuildMission.Words("Clue", card, new Vector2(0, 62), new Vector2(1090, 300), 44, BuildMission.Ink);
        clue.supportRichText = true;
        var cue = BuildMission.Words("Clue help", card, new Vector2(0, -138), new Vector2(1100, 72), 28, new Color32(31, 96, 93, 255));

        const string choice = "Forest settings/Preferences/Text size/100%";
        var listen = BuildMission.Press(choice, "Listen to clue", card, new Vector2(156, 262), new Vector2(196, 90), "Listen");
        listen.GetComponent<Outline>().enabled = false;
        var hint = BuildMission.Press(choice, "Clue hint", card, new Vector2(-478, -238), new Vector2(148, 96), "Hint");
        hint.GetComponent<Outline>().enabled = false;
        var showMe = BuildMission.Press(choice, "Show me the place", card, new Vector2(-292, -238), new Vector2(188, 96), "Show me");
        showMe.GetComponent<Outline>().enabled = false;
        var go = BuildMission.Press("Exploration/Interact", "Go and look", card, new Vector2(400, -238), new Vector2(306, 96), "Go and look");
        go.GetComponentInChildren<Text>(true).fontSize = 30;

        var area = BuildMission.Area("Listen ring", listen.transform, Vector2.zero, Vector2.zero);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = Vector2.one * -9;
        area.offsetMax = Vector2.one * 9;
        var ring = area.gameObject.AddComponent<Image>();
        ring.sprite = BuildMission.Picture("Outline");
        ring.type = Image.Type.Sliced;
        ring.color = new Color32(255, 189, 87, 255);
        ring.raycastTarget = false;
        area.gameObject.SetActive(false);

        var made = BuildMission.Fresh<ClueCard>(walk);
        BuildMission.Set(made, ("panel", panel.gameObject), ("title", title), ("clue", clue), ("cue", cue), ("go", go), ("listen", listen),
            ("hint", hint), ("showMe", showMe), ("voice", voice), ("clueLight", clueLight), ("cueLight", cueLight), ("listenRing", ring));
        panel.gameObject.SetActive(false);
        return made;
    }

    // A soft gold band behind words while they are spoken, as on the work board.
    static Image Light(string name, Transform card, Vector2 at, Transform hud)
    {
        var light = BuildMission.Area(name, card, at, Vector2.zero).gameObject.AddComponent<Image>();
        var look = hud.Find("Discovery").GetComponent<Image>();
        light.sprite = look.sprite;
        light.type = look.type;
        light.pixelsPerUnitMultiplier = look.pixelsPerUnitMultiplier;
        light.color = new Color32(255, 224, 160, 255);
        light.raycastTarget = false;
        light.gameObject.SetActive(false);
        return light;
    }
}
