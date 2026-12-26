using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Places the bridge mission in the forest: messages, work board, deck, far bank and backpack patch.
// Safe to run again. It replaces only the objects it made.
public static class BuildMission
{
    const string Scene = "Assets/Scenes/EnchantedForest.unity";
    const string Models = "Assets/Zuppi/Art/Forest/Models/";
    const string Interface = "Assets/Zuppi/Art/Interface/";
    const string Explorer = "Assets/Zuppi/Blockout/TrailExplorer.prefab";
    const string ExplorerArt = "Assets/Zuppi/Art/Characters/Explorer/";
    const string Picker = "Assets/Zuppi/Blockout/ExplorerPicker.prefab";

    static readonly Color Ink = new Color32(23, 59, 60, 255), Cream = new Color32(255, 244, 216, 255);
    static Transform hud;

    [MenuItem("Zuppi/Rebuild bridge mission")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        Place();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Bridge mission rebuilt");
    }

    internal static void Place()
    {
        foreach (var name in new[] { "PlankStack", "PlankCover", "DeckPlankBroad", "DeckPlankNarrow", "DeckBand", "DeckBeams" })
            BuildForest.Import(Models + name + ".fbx");
        Sprites();
        SavedOptions();
        Patch();

        var walk = Object.FindAnyObjectByType<ForestWalk>();
        hud = walk.transform.Find("Explorer HUD/Safe area");
        var stack = GameObject.Find("Covered planks").transform;
        Remove(stack, "PlankCover");
        var cover = Model("PlankCover", stack);
        cover.transform.localScale *= 1.12f;

        FarBank();
        var note = Notes();
        var board = Board(out var panel);
        var story = Fresh<BridgeStory>(walk);
        var focus = walk.GetComponent<ForestFocus>();
        Set(story,
            ("content", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Zuppi/Content/equal-groups.json")),
            ("focus", focus), ("note", note), ("board", board), ("deck", Deck()), ("cover", cover),
            ("patch", Object.FindAnyObjectByType<ExplorerAppearance>().GetComponentsInChildren<Transform>(true)
                .First(part => part.name == "Bridge patch").gameObject),
            ("goal", Goal(out var goalText)), ("goalText", goalText), ("retry", RetryButton()));

        var landmarks = new SerializedObject(focus);
        var list = landmarks.FindProperty("landmarks");
        for (var i = 0; i < list.arraySize; i++)
        {
            var item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("id").stringValue = item.FindPropertyRelative("bounds").objectReferenceValue.name switch
            {
                "RiverKeeper" => "keeper",
                "Covered planks" => "planks",
                "Work board" => "board",
                var other => throw new System.InvalidOperationException("Name the landmark " + other)
            };
        }
        landmarks.ApplyModifiedPropertiesWithoutUndo();

        Set(walk, ("story", story), ("workBoard", panel));
        StartOver(walk);
        var flow = new SerializedObject(walk);
        var places = flow.FindProperty("places");
        var spots = new (string id, Vector3 at, float yaw, bool across)[]
        {
            ("trailhead", new Vector3(0, 0, -4), 0, false),
            ("clearing", new Vector3(-7, 0, 3.6f), -70, false),
            ("planks", new Vector3(-7.4f, 0, 7.1f), -40, false),
            ("keeper", new Vector3(1.7f, 0, 9.1f), 45, false),
            ("board", new Vector3(-2.1f, 0, 9.3f), -20, false),
            ("bridge", new Vector3(0, 0, 10.7f), 0, false),
            ("overlook", new Vector3(0, 0, 20.3f), 0, true)
        };
        places.arraySize = spots.Length;
        for (var i = 0; i < spots.Length; i++)
        {
            var item = places.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("id").stringValue = spots[i].id;
            item.FindPropertyRelative("position").vector3Value = spots[i].at;
            item.FindPropertyRelative("yaw").floatValue = spots[i].yaw;
            item.FindPropertyRelative("acrossTheBridge").boolValue = spots[i].across;
        }
        flow.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- shared helpers ----------------------------------------------------
    internal static void Set(Object target, params (string field, Object value)[] links)
    {
        var data = new SerializedObject(target);
        foreach (var (field, value) in links)
        {
            if (!value) throw new System.InvalidOperationException(target.GetType().Name + " needs " + field);
            var slot = data.FindProperty(field) ?? throw new System.InvalidOperationException("No field " + field);
            slot.objectReferenceValue = value;
            if (slot.objectReferenceValue != value) throw new System.InvalidOperationException("Wrong type for " + field);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // A new component picks up the script's current default layout values.
    static T Fresh<T>(ForestWalk walk) where T : MonoBehaviour
    {
        if (walk.TryGetComponent<T>(out var old)) Object.DestroyImmediate(old);
        return walk.gameObject.AddComponent<T>();
    }

    internal static void Remove(Transform parent, string name)
    {
        for (var old = parent.Find(name); old; old = parent.Find(name)) Object.DestroyImmediate(old.gameObject);
    }

    // Fresh planks are lighter than the worn decks. Dark ties stand out from the river.
    static Material Tinted(string name, Color tint)
    {
        var path = "Assets/Zuppi/Art/Forest/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Zuppi/Art/Forest/Materials/Timber.mat"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        return material;
    }

    static GameObject Model(string name, Transform parent, Material wood = null)
    {
        var made = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx"), parent);
        made.name = name;
        if (!wood) wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Zuppi/Art/Forest/Materials/Timber.mat");
        foreach (var part in made.GetComponentsInChildren<Renderer>())
            part.sharedMaterials = part.sharedMaterials.Select(_ => wood).ToArray();
        return made;
    }

    internal static GameObject Node(string name, Transform parent)
    {
        var made = new GameObject(name);
        made.transform.SetParent(parent, false);
        return made;
    }

    // ---- crossing ----------------------------------------------------------
    static BridgeDeck Deck()
    {
        var bridge = GameObject.Find("Broken bridge").transform;
        Remove(bridge, "New deck");
        var root = Node("New deck", bridge);
        var surface = root.AddComponent<BoxCollider>();
        surface.center = new Vector3(0, -0.2f, 15);
        surface.size = new Vector3(3.3f, 0.4f, 4.2f);
        surface.enabled = false;
        foreach (var side in new[] { -1, 1 })
            Wall(root.transform, new Vector3(side * 1.6f, 1, 15), new Vector3(0.5f, 2, 5.3f));
        var beams = Model("DeckBeams", root.transform);
        beams.transform.localPosition = new Vector3(0, 0, 15);
        beams.SetActive(false);

        // A plain holder keeps stretching independent of the model's import rotation.
        // It sits just above the worn deck's splintered ends.
        GameObject Template(string piece, Material wood)
        {
            var holder = Node(piece + " template", root.transform);
            Model(piece, holder.transform, wood).transform.localPosition = Vector3.up * 0.015f;
            holder.SetActive(false);
            return holder;
        }
        var fresh = Tinted("New timber", new Color(1.42f, 1.34f, 1.22f));
        var ties = Tinted("Deck ties", new Color(0.62f, 0.66f, 0.68f));
        var deck = root.AddComponent<BridgeDeck>();
        Set(deck, ("barrier", bridge.Find("Gap barrier").GetComponent<Collider>()), ("surface", surface),
            ("beams", beams), ("broadPlank", Template("DeckPlankBroad", fresh)), ("narrowPlank", Template("DeckPlankNarrow", fresh)),
            ("band", Template("DeckBand", ties)));
        return deck;
    }

    // Boundaries sit on Ignore Raycast so they stop walking but not the camera.
    static void Wall(Transform parent, Vector3 center, Vector3 size)
    {
        var wall = Node("Trail boundary", parent);
        wall.layer = 2;
        wall.transform.position = center;
        wall.AddComponent<BoxCollider>().size = size;
    }

    static void FarBank()
    {
        var overlook = GameObject.Find("Overlook").transform;
        Remove(overlook, "Far ground");
        var root = Node("Far ground", overlook);
        var ground = root.AddComponent<BoxCollider>();
        ground.center = new Vector3(0, -0.5f, 21);
        ground.size = new Vector3(10, 1, 6.2f);
        Wall(root.transform, new Vector3(-3.6f, 1, 20.5f), new Vector3(1, 3, 6));
        Wall(root.transform, new Vector3(3.2f, 1, 20.5f), new Vector3(1, 3, 6));
        Wall(root.transform, new Vector3(0, 1, 23.2f), new Vector3(8, 3, 1));
        Wall(root.transform, new Vector3(-2.6f, 1, 17.9f), new Vector3(2.1f, 3, 0.6f));
        Wall(root.transform, new Vector3(2.6f, 1, 17.9f), new Vector3(2.1f, 3, 0.6f));
        // The parcel basket.
        Wall(root.transform, new Vector3(1, 0.5f, 19.5f), new Vector3(0.55f, 1, 0.55f));
    }

    // ---- pictures and saved options ----------------------------------------
    static void Sprites()
    {
        foreach (var (name, border) in new[] { ("Plank", 0), ("Band", 6), ("Outline", 26), ("Board", 0), ("BridgePatch", 0) })
        {
            var import = (TextureImporter)AssetImporter.GetAtPath(Interface + name + ".png");
            import.textureType = TextureImporterType.Sprite;
            import.spriteImportMode = SpriteImportMode.Single;
            import.spriteBorder = Vector4.one * border;
            import.alphaIsTransparency = true;
            import.mipmapEnabled = name != "Board";
            import.textureCompression = TextureImporterCompression.CompressedHQ;
            import.npotScale = TextureImporterNPOTScale.None;
            import.SaveAndReimport();
        }

        // Zuppi leans in beside the board, drawn from the real companion.
        var stage = EditorSceneManager.NewPreviewScene();
        try
        {
            var friend = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zuppi/Blockout/Zuppi.prefab"), stage);
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Zuppi/Art/Characters/Zuppi/Zuppi.fbx")
                .OfType<AnimationClip>().First(clip => clip.name.EndsWith("Idle"));
            idle.SampleAnimation(friend.GetComponentInChildren<Animator>().gameObject, 0.4f);
            friend.transform.rotation = Quaternion.Euler(0, -32, 0);
            var parts = friend.GetComponentsInChildren<Renderer>();
            var lens = PickerPictures.Studio(stage);
            // Match the forest's soft afternoon light, so the wings stay golden.
            foreach (var light in stage.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Light>()))
            {
                light.intensity *= 0.5f;
                light.color = new Color(1, 0.84f, 0.66f);
            }
            var around = PickerPictures.Around(parts, parts.Select(part => part.name).ToArray());
            for (var pass = 0; pass < 2; pass++) PickerPictures.Shoot(lens, around, 1.03f, "ZuppiPeek", 384, 384);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(stage);
        }
    }

    static Sprite Picture(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Interface + name + ".png");

    static void SavedOptions()
    {
        var root = PrefabUtility.LoadPrefabContents(Picker);
        var picker = new SerializedObject(root.GetComponentInChildren<AvatarPicker>(true));
        foreach (var (row, prefix) in new[] { ("skin", "skin."), ("colors", "hair."), ("outfits", "outfit.") })
        {
            var list = picker.FindProperty(row);
            for (var i = 0; i < list.arraySize; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("id").stringValue =
                    prefix + item.FindPropertyRelative("material").objectReferenceValue.name.Split(' ').Last().ToLowerInvariant();
            }
        }
        var styles = picker.FindProperty("styles");
        var ids = picker.FindProperty("styleIds");
        ids.arraySize = styles.arraySize;
        for (var i = 0; i < styles.arraySize; i++)
            ids.GetArrayElementAtIndex(i).stringValue =
                "style." + styles.GetArrayElementAtIndex(i).objectReferenceValue.name.Split(' ').Last().ToLowerInvariant();
        picker.FindProperty("exploreLabel").objectReferenceValue =
            ((TrailButton)picker.FindProperty("explore").objectReferenceValue).GetComponentInChildren<Text>(true);
        picker.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Picker);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // A padded badge that follows the backpack's overall curve, clears its buckle and moves with the chest bone.
    static void Patch()
    {
        var path = ExplorerArt + "Bridge patch.mat";
        var cloth = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!cloth)
        {
            cloth = new Material(AssetDatabase.LoadAssetAtPath<Material>(ExplorerArt + "Trail.mat"));
            AssetDatabase.CreateAsset(cloth, path);
        }
        cloth.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Interface + "BridgePatch.png"));
        cloth.SetColor("_BaseColor", Color.white);
        cloth.SetTexture("_BumpMap", null);
        cloth.DisableKeyword("_NORMALMAP");

        var root = PrefabUtility.LoadPrefabContents(Explorer);
        try
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            var chest = all.First(part => part.name == "Chest");
            var pack = all.First(part => part.name == "Trail").GetComponent<SkinnedMeshRenderer>();
            Remove(chest, "Bridge patch");
            var baked = new Mesh();
            pack.BakeMesh(baked, true);
            var points = baked.vertices.Select(point => pack.transform.TransformPoint(point)).ToArray();
            var faces = baked.triangles;
            Object.DestroyImmediate(baked);
            // The explorer faces +Z, so the pack's outer face has the lowest z between the hips and neck.
            var high = points.Where(point => Mathf.Abs(point.x) < 0.1f && point.y > 0.4f).ToArray();
            var back = high.Min(point => point.z);
            var flat = high.Where(point => point.z < back + 0.03f).ToArray();
            var middle = (flat.Min(point => point.y) + flat.Max(point => point.y)) / 2;
            Debug.Log($"PATCH back {back:F3} middle {middle:F3} from {flat.Min(p => p.y):F3} to {flat.Max(p => p.y):F3}");

            const float radius = 0.062f;
            const int rings = 5, spokes = 28;
            var offsets = new List<Vector2>();
            for (var ring = 0; ring <= rings; ring++)
                for (var spoke = 0; spoke < spokes; spoke++)
                {
                    var angle = spoke * Mathf.PI * 2 / spokes;
                    offsets.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * ring / rings));
                }
            var depths = offsets.Select(offset => Hit(new Vector3(offset.x, middle + offset.y, back - 1), points, faces) - 1).ToArray();
            // Bend slightly around the pack, then push out until nothing pokes through.
            float Bend(Vector2 offset) => offset.x * offset.x * 1.1f + offset.y * offset.y * 0.5f;
            var front = Enumerable.Range(0, offsets.Count).Min(i => depths[i] - Bend(offsets[i])) - 0.002f;
            Debug.Log($"PATCH rim {Enumerable.Range(offsets.Count - spokes, spokes).Max(i => depths[i] - front - Bend(offsets[i])):F3} m");
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            // The extra ring closes the edge down to the leather.
            for (var ring = 0; ring <= rings + 1; ring++)
                for (var spoke = 0; spoke < spokes; spoke++)
                {
                    var index = Mathf.Min(ring, rings) * spokes + spoke;
                    var offset = offsets[index];
                    var z = back + (ring > rings ? depths[index] + 0.004f : front + Bend(offset));
                    vertices.Add(chest.InverseTransformPoint(new Vector3(offset.x, middle + offset.y, z)));
                    // Seen from behind, right on screen is +x. Stay just inside the round picture.
                    uvs.Add(Vector2.one * 0.5f + offset / radius * 0.47f);
                    if (ring == 0) continue;
                    int a = (ring - 1) * spokes + spoke, b = (ring - 1) * spokes + (spoke + 1) % spokes;
                    int c = a + spokes, d = b + spokes;
                    triangles.AddRange(new[] { a, d, c, a, b, d });
                }
            var mesh = new Mesh { name = "Bridge patch" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // Show the outer side whichever way the bone's axes run.
            var outward = chest.InverseTransformDirection(Vector3.back);
            if (Vector3.Dot(mesh.normals[spokes * 2], outward) < 0)
            {
                triangles.Reverse();
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            var file = ExplorerArt + "Bridge patch.asset";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(mesh, file);

            var patch = new GameObject("Bridge patch", typeof(MeshFilter), typeof(MeshRenderer)) { layer = root.layer };
            patch.transform.SetParent(chest, false);
            patch.GetComponent<MeshFilter>().sharedMesh = mesh;
            patch.GetComponent<MeshRenderer>().sharedMaterial = cloth;
            patch.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, Explorer);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Distance forward to the first face.
    static float Hit(Vector3 from, Vector3[] points, int[] faces)
    {
        var nearest = float.PositiveInfinity;
        for (var i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]];
            var area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-9f) continue;
            var u = ((from.x - a.x) * (c.y - a.y) - (from.y - a.y) * (c.x - a.x)) / area;
            var v = ((b.x - a.x) * (from.y - a.y) - (b.y - a.y) * (from.x - a.x)) / area;
            if (u < 0 || v < 0 || u + v > 1) continue;
            nearest = Mathf.Min(nearest, a.z + (b.z - a.z) * u + (c.z - a.z) * v - from.z);
        }
        return !float.IsPositiveInfinity(nearest) ? nearest
            : throw new System.InvalidOperationException("The patch hangs over the edge of the backpack.");
    }

    // ---- interface ---------------------------------------------------------
    internal static RectTransform Area(string name, Transform parent, Vector2 at, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = 5 }.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        return rect;
    }

    static Image Show(string name, Transform parent, Vector2 at, Vector2 size, Sprite sprite)
    {
        var image = Area(name, parent, at, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    static Text Words(string name, Transform parent, Vector2 at, Vector2 size, int font, Color color, string text = "")
    {
        var label = Area(name, parent, at, size).gameObject.AddComponent<Text>();
        var like = hud.GetComponentInChildren<Text>(true);
        label.font = like.font;
        label.lineSpacing = like.lineSpacing;
        label.fontSize = font;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    // Copies an existing button, so new ones share its look and touch behavior.
    static TrailButton Press(string like, string name, Transform parent, Vector2 at, Vector2 size, string text)
    {
        var made = Object.Instantiate(hud.Find(like).gameObject, parent).GetComponent<TrailButton>();
        made.name = name;
        made.gameObject.SetActive(true);
        var rect = (RectTransform)made.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        var label = made.GetComponentInChildren<Text>(true);
        label.text = text;
        label.fontSize = 26;
        return made;
    }

    const string Teal = "Discovery/Back", Gold = "Exploration/Interact", Choice = "Forest settings/Preferences/Text size/100%";

    static NotePanel Notes()
    {
        var panel = hud.Find("Discovery");
        Remove(panel, "Answer");
        Remove(panel, "Reward");
        var back = panel.Find("Back").GetComponent<TrailButton>();
        var answer = Press(Gold, "Answer", panel, new Vector2(304, 0), new Vector2(146, 112), "Help");
        answer.GetComponentInChildren<Text>(true).fontSize = 28;
        var reward = Show("Reward", panel, new Vector2(112, 0), new Vector2(168, 168), Picture("BridgePatch"));
        reward.gameObject.SetActive(false);
        answer.gameObject.SetActive(false);
        // The panel turns itself off, so its controller lives beside the walk.
        var note = Fresh<NotePanel>(hud.GetComponentInParent<ForestWalk>());
        Set(note, ("panel", panel.gameObject), ("title", panel.Find("Speaker").GetComponent<Text>()),
            ("message", panel.Find("Observation").GetComponent<Text>()), ("back", back),
            ("backLabel", back.GetComponentInChildren<Text>(true)), ("action", answer),
            ("actionLabel", answer.GetComponentInChildren<Text>(true)), ("picture", reward.gameObject));
        return note;
    }

    // New adventure on the pause screen, with its own question so a paused message or board stays as it was.
    internal static void StartOver(ForestWalk walk)
    {
        hud = walk.transform.Find("Explorer HUD/Safe area");
        var paused = hud.Find("Paused");
        Remove(paused, "New adventure");
        Remove(hud, "Start over");
        // Four rows fit the shortest safe area, even with large controls.
        foreach (var (row, y) in new[] { ("Title", 222), ("Resume", 84), ("Settings", -48) })
            ((RectTransform)paused.Find(row)).anchoredPosition = new Vector2(0, y);
        ((RectTransform)paused.Find("Title")).sizeDelta = new Vector2(((RectTransform)paused.Find("Title")).sizeDelta.x, 144);
        var open = Press("Paused/Settings", "New adventure", paused, new Vector2(0, -176), new Vector2(256, 96), "New adventure");

        var cover = Object.Instantiate(paused.gameObject, hud).transform;
        cover.name = "Start over";
        cover.SetSiblingIndex(paused.GetSiblingIndex() + 1);
        foreach (var part in cover.Cast<Transform>().Where(part => part.name != "Shade").ToArray()) Object.DestroyImmediate(part.gameObject);
        var card = (RectTransform)Object.Instantiate(hud.Find("Discovery").gameObject, cover).transform;
        card.name = "Card";
        card.gameObject.SetActive(true);
        card.anchorMin = card.anchorMax = card.pivot = Vector2.one * 0.5f;
        card.anchoredPosition = Vector2.zero;
        TrailButton keep = card.Find("Back").GetComponent<TrailButton>(), start = card.Find("Answer").GetComponent<TrailButton>();
        keep.name = "Keep mine";
        start.name = "Start new";
        Text keepLabel = keep.GetComponentInChildren<Text>(true), startLabel = start.GetComponentInChildren<Text>(true);
        // Gold marks the choice that loses nothing.
        (keep.image.color, start.image.color) = (start.image.color, keep.image.color);
        (keepLabel.color, startLabel.color) = (startLabel.color, keepLabel.color);

        var ask = cover.gameObject.AddComponent<NotePanel>();
        Set(ask, ("panel", cover.gameObject), ("title", card.Find("Speaker").GetComponent<Text>()),
            ("message", card.Find("Observation").GetComponent<Text>()), ("back", keep), ("backLabel", keepLabel),
            ("action", start), ("actionLabel", startLabel), ("picture", card.Find("Reward").gameObject));
        cover.gameObject.SetActive(false);
        Set(walk, ("newAdventure", open), ("confirm", ask));
    }

    static GameObject Goal(out Text text)
    {
        var parent = hud.Find("Exploration");
        Remove(parent, "Goal");
        var strip = Area("Goal", parent, new Vector2(28, -146), new Vector2(396, 108));
        strip.anchorMin = strip.anchorMax = strip.pivot = Vector2.up;
        var back = strip.gameObject.AddComponent<Image>();
        var style = hud.Find("Discovery").GetComponent<Image>();
        back.sprite = style.sprite;
        back.type = style.type;
        back.pixelsPerUnitMultiplier = style.pixelsPerUnitMultiplier;
        back.color = new Color(Cream.r, Cream.g, Cream.b, 0.94f);
        back.raycastTarget = false;
        text = Words("Words", strip, new Vector2(2, 5), new Vector2(352, 104), 24, Ink);
        text.alignment = TextAnchor.MiddleLeft;
        strip.gameObject.SetActive(false);
        return strip.gameObject;
    }

    static TrailButton RetryButton()
    {
        Remove(hud, "Save again");
        var button = Press(Gold, "Save again", hud, new Vector2(0, 28), new Vector2(280, 84), "Not saved. Retry");
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, 28);
        button.transform.SetSiblingIndex(hud.Find("Discovery").GetSiblingIndex());
        button.gameObject.SetActive(false);
        return button;
    }

    static PlanBoard Board(out Transform root)
    {
        Remove(hud, "Plan board");
        var panel = Area("Plan board", hud, Vector2.zero, Vector2.zero);
        root = panel;
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        // Under the pause screen and the Pause button, over the walking controls.
        panel.SetSiblingIndex(hud.Find("Paused").GetSiblingIndex());
        var shade = Area("Shade", panel, Vector2.zero, Vector2.zero);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.one * -400;
        shade.offsetMax = Vector2.one * 400;
        shade.gameObject.AddComponent<Image>().color = new Color32(17, 48, 51, 150);

        var card = Area("Card", panel, Vector2.zero, new Vector2(1200, 690));
        card.gameObject.AddComponent<Image>().sprite = Picture("Board");
        card.gameObject.AddComponent<FitPanel>();
        Show("Zuppi", card, new Vector2(-655, -20), new Vector2(270, 270), Picture("ZuppiPeek"));
        var question = Words("Question", card, new Vector2(0, 172), new Vector2(1100, 90), 36, Ink);
        var bundles = Area("Bundles", card, new Vector2(0, 22), new Vector2(1060, 220));
        var cue = Words("Cue", card, new Vector2(0, -126), new Vector2(1100, 72), 28, new Color32(31, 96, 93, 255));

        var leave = Press(Teal, "Leave", card, new Vector2(-402, 262), new Vector2(300, 90), "Back to forest");
        var change = Press(Choice, "Change plan", card, new Vector2(-98, 262), new Vector2(276, 90), "Change plan");
        const float row = -238;
        var hint = Press(Choice, "Hint", card, new Vector2(-478, row), new Vector2(148, 96), "Hint");
        var showMe = Press(Choice, "Show me", card, new Vector2(-292, row), new Vector2(188, 96), "Show me");
        var check = Press(Teal, "Check", card, new Vector2(455, row), new Vector2(196, 96), "Check");
        check.GetComponentInChildren<Text>(true).fontSize = 28;
        var build = Press(Gold, "Build", card, new Vector2(0, row), new Vector2(320, 96), "Build");
        build.GetComponentInChildren<Text>(true).fontSize = 32;

        var plank = Picture("Plank");
        BundlePicture Draws(RectTransform area)
        {
            var picture = area.gameObject.AddComponent<BundlePicture>();
            Set(picture, ("plank", plank), ("band", Picture("Band")), ("outline", Picture("Outline")));
            return picture;
        }

        var board = Fresh<PlanBoard>(hud.GetComponentInParent<ForestWalk>());
        Set(board, ("panel", panel.gameObject), ("question", question), ("cue", cue), ("bundles", Draws(bundles)),
            ("leave", leave), ("change", change), ("hint", hint), ("showMe", showMe), ("check", check), ("build", build));
        var data = new SerializedObject(board);
        var plans = data.FindProperty("plans");
        plans.arraySize = 2;
        for (var i = 0; i < 2; i++)
        {
            var button = Press(Choice, "Plan " + (i + 1), card, new Vector2(i == 0 ? -272 : 272, -86), new Vector2(516, 392), "");
            var caption = button.GetComponentInChildren<Text>(true);
            caption.name = "Caption";
            caption.fontSize = 30;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.right;
            caption.rectTransform.pivot = new Vector2(0.5f, 0);
            caption.rectTransform.anchoredPosition = new Vector2(0, 14);
            caption.rectTransform.sizeDelta = new Vector2(-24, 76);
            var item = plans.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("button").objectReferenceValue = button;
            item.FindPropertyRelative("caption").objectReferenceValue = caption;
            item.FindPropertyRelative("picture").objectReferenceValue =
                Draws(Area("Picture", button.transform, new Vector2(0, 40), new Vector2(476, 270)));
        }
        var answers = data.FindProperty("answers");
        answers.arraySize = 3;
        for (var i = 0; i < 3; i++)
        {
            var button = Press(Choice, "Answer " + (i + 1), card, new Vector2(-96 + i * 152, row), new Vector2(132, 112), "0");
            var label = button.GetComponentInChildren<Text>(true);
            label.fontSize = 46;
            var item = answers.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("button").objectReferenceValue = button;
            item.FindPropertyRelative("label").objectReferenceValue = label;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
        return board;
    }
}
