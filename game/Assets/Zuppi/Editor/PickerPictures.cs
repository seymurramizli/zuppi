using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Exploration;

// Draws the picker's hair and coat pictures from the real explorer, so they match what a child gets.
// Run again after changing the explorer model or its materials.
public static class PickerPictures
{
    const string Picker = "Assets/Zuppi/Blockout/ExplorerPicker.prefab";
    const string Explorer = "Assets/Zuppi/Blockout/TrailExplorer.prefab";
    const string Folder = "Assets/Zuppi/Art/Interface/";
    const int Width = 240, Height = 168;

    static readonly string[] StyleNames = { "Bun", "Puffs", "Curls" };

    [MenuItem("Zuppi/Rebuild picker pictures")]
    public static void Run()
    {
        Directory.CreateDirectory(Folder);
        var root = PrefabUtility.LoadPrefabContents(Picker);
        var stage = EditorSceneManager.NewPreviewScene();
        try
        {
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(Explorer), stage);
            var look = actor.GetComponent<ExplorerAppearance>();
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Zuppi/Art/Characters/Explorer/Explorer.fbx")
                .OfType<AnimationClip>().First(clip => clip.name.EndsWith("Idle"));
            idle.SampleAnimation(actor.GetComponentInChildren<Animator>().gameObject, 0);
            var parts = actor.GetComponentsInChildren<Renderer>(true);
            var lens = Studio(stage);

            var picker = new SerializedObject(root.GetComponentInChildren<AvatarPicker>(true));
            var skin = picker.FindProperty("skin");
            var colors = picker.FindProperty("colors");
            var styles = picker.FindProperty("styles");
            var outfits = picker.FindProperty("outfits");
            if (styles.arraySize != StyleNames.Length) throw new System.InvalidOperationException("Name every hairstyle.");

            look.SetSkin(Paint(skin.GetArrayElementAtIndex(skin.arraySize / 2)));
            look.SetHair(Paint(colors.GetArrayElementAtIndex(0)));
            Show(parts, "Skin", "Eyes", "Bun", "Puffs", "Curls");
            var head = Around(parts, "Bun", "Puffs", "Curls");
            // A style's first render in a new stage can miss its hair color. Draw each once before saving.
            for (var i = 0; i < styles.arraySize; i++)
            {
                look.SetStyle(i);
                Shoot(lens, head, 1.12f, "Hair " + StyleNames[i]);
            }
            for (var i = 0; i < styles.arraySize; i++)
            {
                look.SetStyle(i);
                var button = (TrailButton)styles.GetArrayElementAtIndex(i).objectReferenceValue;
                button.name = "Style " + StyleNames[i];
                var picture = Shoot(lens, head, 1.12f, "Hair " + StyleNames[i]);
                CheckHair(picture);
                Place(button, picture);
            }

            Show(parts, "Jacket", "Scarf");
            var coat = Around(parts, "Jacket", "Scarf");
            for (var i = 0; i < outfits.arraySize; i++)
            {
                var item = outfits.GetArrayElementAtIndex(i);
                var material = Paint(item);
                look.SetOutfit(material, (Material)item.FindPropertyRelative("scarf").objectReferenceValue);
                var button = Button(item);
                button.name = material.name.Replace("Coat", "Outfit");
                Place(button, Shoot(lens, coat, 1.08f, material.name));
            }

            Dots(skin, parts.First(part => part.name == "Skin"));
            Dots(colors, parts.First(part => part.name == "Bun"));
            PrefabUtility.SaveAsPrefabAsset(root, Picker);
            Debug.Log("Picker pictures rebuilt");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            EditorSceneManager.ClosePreviewScene(stage);
        }
    }

    static Material Paint(SerializedProperty item) =>
        (Material)item.FindPropertyRelative("material").objectReferenceValue;
    static TrailButton Button(SerializedProperty item) =>
        (TrailButton)item.FindPropertyRelative("button").objectReferenceValue;

    static void Show(Renderer[] parts, params string[] names)
    {
        foreach (var part in parts) part.enabled = names.Contains(part.name);
    }

    internal static Bounds Around(Renderer[] parts, params string[] names)
    {
        Bounds? total = null;
        var baked = new Mesh();
        foreach (var part in parts.Where(part => names.Contains(part.name)).Cast<SkinnedMeshRenderer>())
        {
            part.BakeMesh(baked, true);
            foreach (var point in baked.vertices)
            {
                var world = part.transform.TransformPoint(point);
                if (total == null) total = new Bounds(world, Vector3.zero);
                var grown = total.Value;
                grown.Encapsulate(world);
                total = grown;
            }
        }
        Object.DestroyImmediate(baked);
        return total.Value;
    }

    internal static Camera Studio(UnityEngine.SceneManagement.Scene stage)
    {
        var holder = new GameObject("Lens");
        EditorSceneManager.MoveGameObjectToScene(holder, stage);
        var lens = holder.AddComponent<Camera>();
        lens.scene = stage;
        lens.orthographic = true;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.allowHDR = false;
        lens.enabled = false;
        foreach (var (angle, power) in new[] { (new Vector3(35, 205, 0), 1.25f), (new Vector3(10, 150, 0), 0.5f) })
        {
            var lamp = new GameObject("Lamp");
            EditorSceneManager.MoveGameObjectToScene(lamp, stage);
            lamp.transform.eulerAngles = angle;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = power;
        }
        return lens;
    }

    internal static Sprite Shoot(Camera lens, Bounds subject, float margin, string name,
        int width = Width, int height = Height)
    {
        lens.aspect = (float)width / height;
        lens.orthographicSize = Mathf.Max(subject.extents.y, subject.extents.x / lens.aspect) * margin;
        // The explorer faces +Z.
        lens.transform.SetPositionAndRotation(subject.center + Vector3.forward * 3, Quaternion.Euler(0, 180, 0));
        // Rendering on black and on white recovers clean transparency.
        var dark = Render(lens, Color.black, width, height);
        var light = Render(lens, Color.white, width, height);
        var pixels = new Color[dark.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            var alpha = Mathf.Clamp01(1 - (light[i].g - dark[i].g));
            pixels[i] = alpha < 0.01f ? Color.clear
                : new Color(dark[i].r / alpha, dark[i].g / alpha, dark[i].b / alpha, alpha);
        }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        image.SetPixels(pixels);
        var file = Folder + name + ".png";
        File.WriteAllBytes(file, image.EncodeToPNG());
        Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(file);
        var import = (TextureImporter)AssetImporter.GetAtPath(file);
        import.textureType = TextureImporterType.Sprite;
        import.spriteImportMode = SpriteImportMode.Single;
        import.alphaIsTransparency = true;
        import.mipmapEnabled = true;
        import.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(file);
    }

    // The topmost solid pixels are hair. The sample color is dark, so anything bright is a bad render.
    static void CheckHair(Sprite picture)
    {
        var image = new Texture2D(2, 2);
        image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(picture)));
        var pixels = image.GetPixels();
        Object.DestroyImmediate(image);
        var top = System.Array.FindLastIndex(pixels, pixel => pixel.a > 0.99f) / Width;
        var hair = pixels.Skip((top - 6) * Width).Take(6 * Width).Where(pixel => pixel.a > 0.99f).ToArray();
        if (hair.Average(pixel => pixel.grayscale) > 0.5f)
            throw new System.InvalidOperationException(picture.name + " has the wrong hair color.");
    }

    static Color[] Render(Camera lens, Color back, int width, int height)
    {
        var target = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var small = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        lens.backgroundColor = back;
        lens.targetTexture = target;
        lens.Render();
        lens.targetTexture = null;
        Graphics.Blit(target, small);
        RenderTexture.active = small;
        var read = new Texture2D(width, height, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = null;
        var pixels = read.GetPixels();
        Object.DestroyImmediate(read);
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(small);
        return pixels;
    }

    static void Place(TrailButton button, Sprite sprite)
    {
        while (button.transform.childCount > 0) Object.DestroyImmediate(button.transform.GetChild(0).gameObject);
        var picture = new GameObject("Picture", typeof(RectTransform), typeof(Image)) { layer = button.gameObject.layer };
        var rect = (RectTransform)picture.transform;
        rect.SetParent(button.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(4, 4);
        rect.offsetMax = new Vector2(-4, -4);
        var image = picture.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    // The top dot in each color button shows the average color that the material paints on the model.
    static void Dots(SerializedProperty row, Renderer part)
    {
        var mesh = ((SkinnedMeshRenderer)part).sharedMesh;
        for (var i = 0; i < row.arraySize; i++)
        {
            var item = row.GetArrayElementAtIndex(i);
            var material = Paint(item);
            var source = (Texture2D)material.GetTexture("_BaseMap");
            var paint = new Color(1, 1, 1);
            if (source)
            {
                var readable = new Texture2D(2, 2);
                readable.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
                var sum = Color.clear;
                foreach (var uv in mesh.uv) sum += readable.GetPixelBilinear(uv.x, uv.y);
                paint = sum / mesh.uv.Length;
                Object.DestroyImmediate(readable);
            }
            var dot = Button(item).GetComponentsInChildren<Image>(true).Last(image => image.name == "Detail");
            var tint = material.GetColor("_BaseColor");
            var shown = (paint.linear * tint.linear).gamma;
            shown.a = 1;
            Debug.Log($"DOT {material.name} was {ColorUtility.ToHtmlStringRGB(dot.color)} now {ColorUtility.ToHtmlStringRGB(shown)}");
            dot.color = shown;
        }
    }
}
