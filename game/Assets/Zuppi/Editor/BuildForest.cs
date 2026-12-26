using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Rebuilds the forest's visible layer. Colliders, landmarks and scripts stay where they are.
public static class BuildForest
{
    const string Art = "Assets/Zuppi/Art/Forest/";
    static readonly Rect Area = new Rect(-33, -24, 66, 64);
    const int Size = 1024;
    static float[] trail;
    static Transform art;
    static Dictionary<string, Material> looks;
    static readonly List<(string piece, Matrix4x4 at)> small = new List<(string, Matrix4x4)>();
    static System.Random random;

    static float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();

    [MenuItem("Zuppi/Rebuild forest art")]
    public static void Run()
    {
        random = new System.Random(12);
        small.Clear();
        Models();
        Materials();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EnchantedForest.unity");
        var stale = GameObject.Find("Forest art");
        if (stale) Object.DestroyImmediate(stale);
        art = new GameObject("Forest art").transform;
        Prefabs();
        Trail();
        Ground();
        Trees();
        Crossing();
        Planting();
        FarWood();
        Distance();
        Light();
        Merge();
        BuildMission.Place();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Forest rebuilt");
    }

    static void Models()
    {
        foreach (var path in Directory.GetFiles(Art + "Models", "*.fbx")) Import(path);
    }

    internal static void Import(string path)
    {
        var model = (ModelImporter)AssetImporter.GetAtPath(path);
        model.bakeAxisConversion = true;
        model.importAnimation = false;
        model.animationType = ModelImporterAnimationType.None;
        model.importCameras = model.importLights = false;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
        model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        model.isReadable = true;
        model.SaveAndReimport();
    }

    static Material Look(string name, string shader)
    {
        var path = Art + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = Shader.Find(shader);
        material.enableInstancing = true;
        return looks[name] = material;
    }

    static Texture2D Map(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/" + name + ".png");

    static void Materials()
    {
        looks = new Dictionary<string, Material>();
        foreach (var name in new[] { "Bark", "Stone", "Timber" })
        {
            var solid = Look(name, "Zuppi/Painted");
            solid.SetTexture("_BaseMap", Map(name));
            solid.SetFloat("_Wrap", 0.3f);
        }
        var leaf = Look("Leaf", "Zuppi/Painted");
        leaf.SetFloat("_Leaf", 1);
        leaf.SetFloat("_Glow", 0.3f);
        leaf.SetFloat("_Wrap", 0.5f);
        var ground = Look("Ground", "Zuppi/Ground");
        ground.SetTexture("_Grass", Map("Grass"));
        ground.SetTexture("_Path", Map("Path"));
        ground.SetVector("_Area", new Vector4(Area.x, Area.y, Area.width, Area.height));
        Look("River", "Zuppi/Water");
        Look("Water", "Zuppi/Water").SetFloat("_Fall", 1);
        Look("Sky", "Zuppi/Sky");
        Look("Rays", "Zuppi/Rays").SetColor("_Color", new Color(1, 0.84f, 0.48f, 0.34f));
        // The deep teal coat needs a lift to read against shaded ground.
        AssetDatabase.LoadAssetAtPath<Material>("Assets/Zuppi/Art/Characters/Zuppi/Zuppi_Velvet.mat")
            .SetColor("_BaseColor", new Color(1.4f, 1.4f, 1.35f));
    }

    static GameObject Put(string piece, Vector3 at, float yaw = 0, float scale = 1, Transform parent = null)
    {
        var made = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + piece + ".fbx"), parent ? parent : art);
        made.name = piece;
        made.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0) * made.transform.localRotation);
        made.transform.localScale *= scale;
        Dress(made);
        return made;
    }

    static void Dress(GameObject made)
    {
        foreach (var part in made.GetComponentsInChildren<Renderer>())
            part.sharedMaterials = part.sharedMaterials.Select(m => looks[m.name.Split(' ')[0]]).ToArray();
    }

    static void Scatter(string piece, Vector3 at, float yaw, float scale) =>
        small.Add((piece, Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * scale)));

    // Remove visible children only. Colliders belong to the landmark roots and must survive.
    static void Strip(GameObject root)
    {
        if (root.GetComponentsInChildren<Collider>(true).Any(hit => hit.gameObject != root))
            throw new System.InvalidOperationException(root.name + " has a collider below its root.");
        while (root.transform.childCount > 0) Object.DestroyImmediate(root.transform.GetChild(0).gameObject);
    }

    static void Prefabs()
    {
        // Trees keep their trunk and crown colliders. The scene draws the visible trees separately.
        foreach (var name in new[] { "Broadleaf", "Fern" })
        {
            var path = "Assets/Zuppi/Blockout/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            Strip(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- ground ------------------------------------------------------------
    static void Trail()
    {
        var file = Art + "Textures/Trail.png";
        trail = new float[Size * Size];
        foreach (var name in new[] { "Sunlit trail", "Fern trail" })
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Zuppi/Blockout/" + name + ".asset");
            var place = GameObject.Find(name).transform;
            var v = mesh.vertices.Select(p => place.TransformPoint(p)).ToArray();
            var t = mesh.triangles;
            for (var i = 0; i < t.Length; i += 3) Fill(v[t[i]], v[t[i + 1]], v[t[i + 2]]);
        }
        Dot(new Vector2(0, 21.4f), new Vector2(3.1f, 3.3f));
        Dot(new Vector2(-8.4f, 8.4f), new Vector2(1.9f, 1.8f));
        foreach (var path in FarPaths) Stroke(path, 1.05f);
        Dot(new Vector2(-2.4f, 36.6f), new Vector2(3.6f, 1.9f));
        for (var pass = 0; pass < 3; pass++) Blur(4);
        var image = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
        image.SetPixels(trail.Select(x => new Color(x, x, x)).ToArray());
        File.WriteAllBytes(file, image.EncodeToPNG());
        AssetDatabase.ImportAsset(file);
        var import = (TextureImporter)AssetImporter.GetAtPath(file);
        import.sRGBTexture = false;
        import.wrapMode = TextureWrapMode.Clamp;
        import.SaveAndReimport();
        looks["Ground"].SetTexture("_Trail", Map("Trail"));
    }

    static Vector2 Pixel(Vector3 p) => new Vector2((p.x - Area.x) / Area.width, (p.z - Area.y) / Area.height) * Size;

    static void Fill(Vector3 a3, Vector3 b3, Vector3 c3)
    {
        Vector2 a = Pixel(a3), b = Pixel(b3), c = Pixel(c3);
        float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
        var area = Cross(b - a, c - a);
        if (Mathf.Abs(area) < 1e-6f) return;
        var min = Vector2.Min(a, Vector2.Min(b, c));
        var max = Vector2.Max(a, Vector2.Max(b, c));
        for (var y = Mathf.Max(0, (int)min.y); y <= Mathf.Min(Size - 1, (int)max.y + 1); y++)
            for (var x = Mathf.Max(0, (int)min.x); x <= Mathf.Min(Size - 1, (int)max.x + 1); x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var u = Cross(b - p, c - p) / area;
                var v = Cross(c - p, a - p) / area;
                if (u >= -0.01f && v >= -0.01f && u + v <= 1.01f) trail[y * Size + x] = 1;
            }
    }

    static void Dot(Vector2 center, Vector2 radius)
    {
        for (var i = 0; i < trail.Length; i++)
        {
            var at = new Vector2((i % Size + 0.5f) / Size * Area.width + Area.x, (i / Size + 0.5f) / Size * Area.height + Area.y);
            var d = (at - center) / radius;
            if (d.sqrMagnitude < 1) trail[i] = 1;
        }
    }

    // A path through the given corners, rounded like a walked trail.
    static void Stroke(Vector2[] corners, float half)
    {
        for (var i = 0; i < corners.Length - 1; i++)
            for (var t = 0f; t < 1; t += 0.04f)
            {
                Vector2 a = corners[Mathf.Max(0, i - 1)], b = corners[i], c = corners[i + 1], d = corners[Mathf.Min(corners.Length - 1, i + 2)];
                var at = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                Dot(at, Vector2.one * (half * (0.9f + 0.1f * Mathf.Sin(at.y * 1.7f))));
            }
    }

    static void Blur(int r)
    {
        for (var axis = 0; axis < 2; axis++)
        {
            var from = (float[])trail.Clone();
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    float sum = 0;
                    for (var k = -r; k <= r; k++)
                    {
                        var u = axis == 0 ? Mathf.Clamp(x + k, 0, Size - 1) : x;
                        var v = axis == 1 ? Mathf.Clamp(y + k, 0, Size - 1) : y;
                        sum += from[v * Size + u];
                    }
                    trail[y * Size + x] = sum / (2 * r + 1);
                }
        }
    }

    static float OnTrail(float x, float z)
    {
        var p = Pixel(new Vector3(x, 0, z));
        return trail[Mathf.Clamp((int)p.y, 0, Size - 1) * Size + Mathf.Clamp((int)p.x, 0, Size - 1)];
    }

    // Two ways through the far wood, one beside the river and one past the little doors. They meet at the waterfall view.
    static readonly Vector2[][] FarPaths =
    {
        new[] { new Vector2(0, 20.5f), new Vector2(2.1f, 24), new Vector2(3.4f, 28), new Vector2(3.2f, 32), new Vector2(1, 35.4f), new Vector2(-2.4f, 36.8f) },
        new[] { new Vector2(0, 20.5f), new Vector2(-3.6f, 23.2f), new Vector2(-6.9f, 26), new Vector2(-8.6f, 30), new Vector2(-7.4f, 34), new Vector2(-2.4f, 36.8f) }
    };

    // Trees a child can walk up to, with their trunks. The others stand behind the edge of the wood.
    internal static readonly Vector3[] FarTrees =
    {
        new Vector3(-3.8f, 20.4f, 1.05f), new Vector3(-10.6f, 21.4f, 1.2f), new Vector3(-15f, 20f, 1.1f), new Vector3(-4.6f, 28.4f, 1.15f),
        new Vector3(-15.2f, 29f, 1.3f), new Vector3(0.4f, 25.6f, 1.05f)
    };
    internal static readonly Vector3 Arch = new Vector3(-1.9f, 0, 31.6f);
    internal const float ArchSize = 1.15f;
    internal const float FarWest = -12.6f, FarNorth = 39.4f;
    // The walkable edge beside the river.
    internal static float FarEast(float z) => RiverBend(z) - Mathf.Lerp(2.6f, 3.6f, Mathf.InverseLerp(18, 45, z)) - 1;
    static bool InFarWood(float x, float z) => z > 18 && z < FarNorth + 2 && x > FarWest - 2 && x < FarEast(z) + 1;

    // The river turns away behind the crossing and winds back toward the waterfall.
    internal static float RiverBend(float z) => 6.4f + 3.0f * Mathf.Sin((z - 18) * 0.13f) + (z - 18) * 0.06f;

    static float Height(float x, float z)
    {
        var walk = Mathf.Clamp01(Mathf.Max(Mathf.Max(-12 - x, x - 9), -8 - z) / 5);
        var bumps = (Mathf.PerlinNoise(x * 0.16f + 40, z * 0.16f + 40) - 0.25f) * 1.5f;
        if (z < 15) return walk * walk * bumps;
        var bend = Mathf.Abs(x - RiverBend(z));
        var width = Mathf.Lerp(2.6f, 3.6f, Mathf.InverseLerp(18, 45, z));
        var land = Mathf.SmoothStep(-1.1f, 0, Mathf.InverseLerp(width - 0.6f, width + 0.9f, bend));
        var rise = Mathf.Clamp01((z - 24) / 18) * Mathf.Clamp01((bend - width - 0.5f) / 6);
        // The far wood is level where a child can walk. Hills begin behind it.
        if (x < RiverBend(z)) rise *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Max(FarWest - 1 - x, z - FarNorth - 1) / 6));
        return land + rise * (0.8f + bumps * 1.3f);
    }

    static Mesh Sheet(string name, float x0, float x1, float z0, float z1, float step)
    {
        int nx = Mathf.RoundToInt((x1 - x0) / step) + 1, nz = Mathf.RoundToInt((z1 - z0) / step) + 1;
        var v = new Vector3[nx * nz];
        var f = new List<int>();
        for (var j = 0; j < nz; j++)
            for (var i = 0; i < nx; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (nx - 1f)), z = Mathf.Lerp(z0, z1, j / (nz - 1f));
                v[j * nx + i] = new Vector3(x, Height(x, z), z);
                if (i == 0 || j == 0) continue;
                int a = (j - 1) * nx + i - 1, b = a + 1, c = j * nx + i - 1, d = c + 1;
                f.AddRange(new[] { a, c, b, b, c, d });
            }
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = v, triangles = f.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return Save(mesh, name);
    }

    static Mesh Save(Mesh mesh, string name)
    {
        var path = Art + "Models/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject Draw(string name, Mesh mesh, Material material, bool casts = false)
    {
        var made = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        made.transform.SetParent(art, false);
        made.GetComponent<MeshFilter>().sharedMesh = mesh;
        var part = made.GetComponent<MeshRenderer>();
        part.sharedMaterial = material;
        part.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return made;
    }

    static void Hide(string name)
    {
        foreach (var part in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            if (part.name == name) part.enabled = false;
    }

    static void Ground()
    {
        foreach (var name in new[] { "Meadow", "Sunlit trail", "Fern trail", "Far bank", "Landing", "Stream", "Hill", "Hedge", "Boulder", "Parcel", "Tie" })
            Hide(name);
        Draw("Near meadow", Sheet("NearMeadow", -33, 33, -24, 12.05f, 0.75f), looks["Ground"]);
        Draw("Far meadow", Sheet("FarMeadow", -40, 40, 17.95f, 62, 0.75f), looks["Ground"]);
        var water = new Mesh
        {
            name = "River",
            vertices = new[] { new Vector3(-45, -0.17f, 11.6f), new Vector3(45, -0.17f, 11.6f), new Vector3(-45, -0.17f, 64), new Vector3(45, -0.17f, 64) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
            triangles = new[] { 0, 2, 1, 1, 2, 3 }
        };
        water.RecalculateNormals();
        water.RecalculateBounds();
        Draw("River surface", Save(water, "RiverSurface"), looks["River"]);
        for (var i = 0; i < 12; i++)
        {
            var x = -22 + i * 4f;
            if (Mathf.Abs(x) > 1.9f) Put(i % 2 == 0 ? "BankA" : "BankB", new Vector3(x, 0, 12.05f), 180);
            if (Mathf.Abs(x - RiverBend(18)) > 4.4f) Put(i % 2 == 0 ? "BankB" : "BankA", new Vector3(x, 0, 17.95f), 0);
        }
    }

    // ---- trees and crossing ------------------------------------------------
    static void Trees()
    {
        var index = 0;
        foreach (var trunk in Object.FindObjectsByType<CapsuleCollider>().Where(c => c.name == "Broadleaf")
            .OrderBy(c => c.transform.position.z).ThenBy(c => c.transform.position.x))
        {
            var at = trunk.transform.position;
            if (at.z > 15)
            {
                // Trees left from the first blockout. They are not drawn, so nobody should bump into them.
                trunk.gameObject.SetActive(false);
                continue;
            }
            var scale = trunk.transform.lossyScale.y;
            // Turn the lean away from the trail so the crowns frame the view.
            var hero = index++ % 2 == 0;
            Put(hero ? "HeroTreeA" : "HeroTreeB", at, (at.x < 0) == hero ? Range(150, 210) : Range(-30, 30), scale);
        }
        foreach (var (x, z, s) in FarTrees.Select(tree => (tree.x, tree.y, tree.z)).Concat(new[] {
            (13.5f, 20.5f, 1.15f), (17.5f, 24f, 1.25f), (14.5f, 29f, 1.1f), (21f, 19.5f, 1.2f), (-21f, 25f, 1.3f) }))
            Put("MidTree", new Vector3(x, Height(x, z) - 0.05f, z), Range(0, 360), s);
        for (var i = 0; i < 60; i++)
        {
            float x = Range(-34, 36), z = Range(31, 56);
            if (Mathf.Abs(x - RiverBend(z)) < 6.2f) continue;
            // Draw the numbers either way, so the near bank stays exactly as it was.
            float yaw = Range(0, 360), size = Range(0.85f, 1.45f);
            if (!InFarWood(x, z)) Scatter("FarTree", new Vector3(x, Height(x, z) - 0.1f, z), yaw, size);
        }
        foreach (var (x, z) in new[] { (-14.6f, -9f), (-14.8f, -4.5f), (-15f, 0f), (-14.8f, 4.6f), (-14.6f, 9f), (12f, -9f), (12.2f, -4.4f), (12f, 0.2f), (12.3f, 4.8f), (12f, 9.6f),
            (-11f, -11.4f), (-6.6f, -11.2f), (-2.2f, -11.5f), (2.4f, -11.2f), (6.8f, -11.4f) })
            Put(Range(0, 1) > 0.5f ? "BushA" : "BushB", new Vector3(x, 0, z), Range(0, 360), Range(1.15f, 1.6f));
    }

    static void Crossing()
    {
        foreach (var deck in new[] { "Near deck", "Far deck" })
        {
            var root = GameObject.Find(deck).transform;
            Strip(root.gameObject);
            Put(deck == "Near deck" ? "NearDeck" : "FarDeck", Vector3.zero, 180, 1, root);
        }
        var stack = GameObject.Find("Covered planks").transform;
        Strip(stack.gameObject);
        Put("PlankStack", Vector3.zero, 0, 1.12f, stack);
        var board = GameObject.Find("Work board").transform;
        Strip(board.gameObject);
        Put("WorkBoard", Vector3.zero, 0, 1, board);
        Put("BoardExample", Vector3.zero, 0, 1, board);
        Put("Basket", new Vector3(1.0f, 0, 19.5f), 20, 1.15f);
    }

    static bool Free(float x, float z, float room)
    {
        if (OnTrail(x, z) > 0.12f || z > 11.6f && z < 18.5f) return false;
        foreach (var (at, r) in new[] { (new Vector2(3, 10.3f), 1.5f), (new Vector2(-2.7f, 10.9f), 1.5f), (new Vector2(-8.5f, 8.5f), 2.1f), (new Vector2(1, 19.5f), 0.7f) })
            if ((new Vector2(x, z) - at).magnitude < r + room) return false;
        return true;
    }

    static void Planting()
    {
        foreach (Transform fern in GameObject.Find("Fern clearing").transform)
            if (fern.name == "Fern")
                Scatter("FernLarge", fern.position, Range(0, 360), Range(0.8f, 1f));
        // Lawn is densest beside the path, where the child looks.
        for (var i = 0; i < 2600; i++)
        {
            float x = Range(-13, 11), z = Range(-9, 11.7f);
            if (!Free(x, z, -0.6f) || OnTrail(x + 0.5f, z) > 0.4f || OnTrail(x - 0.5f, z) > 0.4f ||
                OnTrail(x, z + 0.5f) > 0.4f || OnTrail(x, z - 0.5f) > 0.4f) continue;
            var near = 0f;
            for (var a = 0; a < 6; a++) near = Mathf.Max(near, OnTrail(x + Mathf.Cos(a) * 1.1f, z + Mathf.Sin(a) * 1.1f));
            if (Range(0, 1) > 0.09f + near * 0.42f) continue;
            Scatter("GrassPatch", new Vector3(x, 0, z), Range(0, 360), Range(0.8f, 1.25f));
        }
        var kinds = new[] { ("FlowersCoral", 46, 1.15f), ("FlowersCream", 46, 1.15f), ("FernSmall", 26, 1.05f), ("BroadPlant", 26, 0.8f), ("RockSmall", 40, 1f), ("RockMedium", 12, 0.45f) };
        foreach (var (piece, count, size) in kinds)
            for (int i = 0, tries = 0; i < count && tries < 4000; tries++)
            {
                float x = Range(-12.5f, 9.8f), z = Range(-8.5f, 11.4f);
                if (!Free(x, z, piece == "RockMedium" || piece == "BroadPlant" ? 0.5f : 0.1f)) continue;
                var near = 0f;
                for (var a = 0; a < 8; a++) near = Mathf.Max(near, OnTrail(x + Mathf.Cos(a * 0.785f) * 1.3f, z + Mathf.Sin(a * 0.785f) * 1.3f));
                if (piece == "RockMedium" ? near > 0.25f : near < 0.25f && Range(0, 1) > 0.12f) continue;
                Scatter(piece, new Vector3(x, 0, z), Range(0, 360), size * Range(0.8f, 1.2f));
                i++;
            }
        for (var i = 0; i < 70; i++)
        {
            float x = Range(-14, 18), z = Range(18.6f, 27);
            if (Height(x, z) < -0.05f || OnTrail(x, z) > 0.1f) continue;
            Scatter(new[] { "FernLarge", "FlowersCream", "FlowersCoral", "GrassPatch", "GrassPatch" }[random.Next(5)], new Vector3(x, Height(x, z), z), Range(0, 360), Range(1, 1.5f));
        }
        foreach (var (x, z, s) in new[] { (-4.6f, 14.2f, 1.1f), (4.7f, 13.4f, 1.2f), (6.6f, 15.4f, 1f), (3.6f, 16.6f, 0.8f), (-7.5f, 15.8f, 1.2f), (9f, 13.7f, 1f), (6.2f, 22f, 0.9f), (9.8f, 26f, 1.2f) })
            Put("RockLarge", new Vector3(x, -0.42f, z), Range(0, 360), s);
    }

    // ---- the far wood ------------------------------------------------------
    static void FarWood()
    {
        // Its own numbers, so changes here never move a plant on the near bank.
        var before = random;
        random = new System.Random(31);
        Put("ArchTree", Arch, 12, ArchSize);
        // Close the wood off softly to the west and north, and leave the waterfall in view.
        foreach (var (x, z, s) in new[] { (-14.6f, 24.4f, 1.15f), (-15.4f, 33.5f, 1.25f), (-14.4f, 37.6f, 1.1f), (-11f, 41.6f, 1.2f), (-6.6f, 42.4f, 1.1f), (-17.5f, 41f, 1.3f), (-10.4f, 46f, 1.3f) })
            Put("MidTree", new Vector3(x, Height(x, z) - 0.05f, z), Range(0, 360), s);
        foreach (var (x, z) in new[] { (-14.2f, 19.4f), (-14.4f, 22.2f), (-14.3f, 26.8f), (-14.6f, 31f), (-14.2f, 35.6f), (-12.6f, 40.6f), (-9.2f, 41.4f), (-5.4f, 42f), (-1.6f, 42.4f) })
            Put(Range(0, 1) > 0.5f ? "BushA" : "BushB", new Vector3(x, Height(x, z), z), Range(0, 360), Range(0.95f, 1.35f));

        float Near(float x, float z, float reach)
        {
            var near = 0f;
            for (var a = 0; a < 8; a++) near = Mathf.Max(near, OnTrail(x + Mathf.Cos(a * 0.785f) * reach, z + Mathf.Sin(a * 0.785f) * reach));
            return near;
        }
        bool Clear(float x, float z, float room)
        {
            if (!InFarWood(x, z) || x > FarEast(z) + 0.6f || OnTrail(x, z) > 0.12f) return false;
            if (BuildTreasure.Spots.Any(spot => (new Vector2(x, z) - new Vector2(spot.at.x, spot.at.z)).magnitude < 1.25f + room ||
                // Keep the way in front of each place open, so it can be seen from the path.
                (new Vector2(x, z) - Front(spot)).magnitude < 0.9f + room)) return false;
            return (new Vector2(x, z) - new Vector2(1, 19.5f)).magnitude > 0.8f + room && (new Vector2(x, z) - new Vector2(Arch.x, Arch.z)).magnitude > 1.4f;
        }
        Vector2 Front(BuildTreasure.Place spot)
        {
            var at = spot.at + Quaternion.Euler(0, spot.yaw, 0) * Vector3.back * 1.7f;
            return new Vector2(at.x, at.z);
        }
        for (var i = 0; i < 2300; i++)
        {
            float x = Range(-14, 7), z = Range(18.4f, 41);
            if (!Clear(x, z, -0.5f) || Near(x, z, 0.5f) > 0.4f) continue;
            if (Range(0, 1) > 0.08f + Near(x, z, 1.1f) * 0.4f) continue;
            Scatter("GrassPatch", new Vector3(x, 0, z), Range(0, 360), Range(0.8f, 1.25f));
        }
        foreach (var (piece, count, size) in new[] { ("FlowersCoral", 26, 1.15f), ("FlowersCream", 30, 1.15f), ("FernSmall", 26, 1.05f), ("FernLarge", 16, 0.9f), ("BroadPlant", 18, 0.8f), ("RockSmall", 26, 1f) })
            for (int i = 0, tries = 0; i < count && tries < 3000; tries++)
            {
                float x = Range(-13.6f, 6.4f), z = Range(18.6f, 40.6f);
                if (!Clear(x, z, piece == "BroadPlant" || piece == "FernLarge" ? 0.5f : 0.1f)) continue;
                if (piece == "FernLarge" ? Near(x, z, 1.2f) > 0.3f : Near(x, z, 1.3f) < 0.25f && Range(0, 1) > 0.2f) continue;
                // Flowers mark one of the places, so none grow beside the others.
                if (piece.StartsWith("Flowers") && z > 35.2f) continue;
                Scatter(piece, new Vector3(x, 0, z), Range(0, 360), size * Range(0.8f, 1.2f));
                i++;
            }
        foreach (var spot in BuildTreasure.Spots.Where(spot => spot.id == "leaves.flowers"))
            for (var i = 0; i < 16; i++)
            {
                var angle = i * 0.393f + Range(-0.1f, 0.1f);
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                // Leave the front open for the child.
                if (Vector3.Dot(way, Quaternion.Euler(0, spot.yaw, 0) * Vector3.back) > 0.72f) continue;
                Scatter(i % 2 == 0 ? "FlowersCoral" : "FlowersCream", spot.at + way * Range(0.95f, 1.35f), Range(0, 360), Range(1.2f, 1.5f));
            }
        random = before;
    }

    static void Distance()
    {
        Put("RidgeNear", new Vector3(-20, -1, 58), 180);
        Put("RidgeNear", new Vector3(36, -1, 60), 180, 1.05f);
        Put("RidgeFar", new Vector3(-8, 0, 76), 180, 1.35f);
        Put("WaterfallCliff", new Vector3(12.5f, -0.6f, 58), 0, 1.05f);
        Put("Waterfall", new Vector3(12.5f, -0.6f, 58), 0, 1.05f);
    }

    // ---- light -------------------------------------------------------------
    static void Light()
    {
        var sun = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
        sun.transform.rotation = Quaternion.Euler(43, 58, 0);
        sun.color = new Color(1, 0.865f, 0.64f);
        sun.intensity = 2.0f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.86f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.84f);
        RenderSettings.ambientEquatorColor = new Color(0.60f, 0.66f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.50f, 0.46f, 0.34f);
        RenderSettings.fogColor = new Color(0.60f, 0.83f, 0.87f);
        RenderSettings.fogStartDistance = 17;
        RenderSettings.fogEndDistance = 105;
        RenderSettings.skybox = looks["Sky"];
        RenderSettings.sun = sun;

        var camera = Camera.main;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.farClipPlane = 130;
        var extra = camera.GetComponent<UniversalAdditionalCameraData>();
        extra.renderPostProcessing = true;
        var rig = new SerializedObject(camera.GetComponent("TrailCamera"));
        rig.FindProperty("pitch").floatValue = 12;
        rig.ApplyModifiedPropertiesWithoutUndo();

        var path = Art + "Materials/ForestLook.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        Effect<Tonemapping>().mode.value = TonemappingMode.Neutral;
        var bloom = Effect<Bloom>();
        bloom.threshold.value = 1.0f;
        bloom.intensity.value = 0.35f;
        bloom.scatter.value = 0.62f;
        bloom.tint.value = new Color(1, 0.94f, 0.8f);
        var grade = Effect<ColorAdjustments>();
        grade.postExposure.value = 0.2f;
        grade.contrast.value = 10;
        grade.saturation.value = 2;
        grade.colorFilter.value = Color.white;
        var volume = new GameObject("Forest look", typeof(Volume)).GetComponent<Volume>();
        volume.transform.SetParent(art, false);
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        volume.gameObject.AddComponent<Zuppi.Exploration.FramePacing>();

        // Slanted shafts between the left trees, as in Forest A.
        var shaft = new Mesh
        {
            name = "LightShaft",
            vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 1, 0) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
            triangles = new[] { 0, 2, 1, 1, 2, 3 }
        };
        shaft.RecalculateBounds();
        Save(shaft, "LightShaft");
        var rays = new List<Renderer>();
        foreach (var (x, z, w) in new[] { (-6.2f, 6.8f, 1.3f), (-7.6f, 7.6f, 0.8f), (-4.9f, 8.0f, 0.7f), (-9.2f, 6.4f, 1.1f), (-1.6f, 5.6f, 0.7f),
            (-10.4f, 27.2f, 1.2f), (-9.4f, 33.4f, 0.9f), (-3.4f, 31.8f, 0.8f) })
        {
            var ray = Draw("Light ray", shaft, looks["Rays"]);
            ray.transform.position = new Vector3(x, 0.1f, z);
            ray.transform.rotation = Quaternion.Euler(0, 0, 33);
            ray.transform.localScale = new Vector3(w, 8, 1);
            rays.Add(ray.GetComponent<Renderer>());
        }
        var settings = new SerializedObject(Object.FindObjectsByType<MonoBehaviour>().First(b => b.GetType().Name == "ForestSettings"));
        var list = settings.FindProperty("ripples");
        for (var i = list.arraySize - 1; i >= 0; i--)
            if (!list.GetArrayElementAtIndex(i).objectReferenceValue) list.DeleteArrayElementAtIndex(i);
        foreach (var ray in rays)
        {
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ray;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        var tier = new SerializedObject(pipeline);
        tier.FindProperty("m_RenderScale").floatValue = 1;
        tier.FindProperty("m_MSAA").intValue = 4;
        tier.FindProperty("m_SoftShadowsSupported").boolValue = true;
        tier.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
        tier.FindProperty("m_ShadowDistance").floatValue = 32;
        tier.FindProperty("m_ShadowCascadeCount").intValue = 2;
        tier.ApplyModifiedPropertiesWithoutUndo();
    }

    // Join small plants into 8 m tiles so a phone draws tens of meshes, not hundreds.
    static void Merge()
    {
        var parts = new Dictionary<string, List<CombineInstance>>();
        foreach (var (piece, at) in small)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + piece + ".fbx");
            var part = model.GetComponentInChildren<MeshRenderer>();
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            var place = at.GetPosition();
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                var key = part.sharedMaterials[i].name.Split(' ')[0] + (piece == "GrassPatch" ? " grass " : " plants ") +
                    Mathf.FloorToInt(place.x / 8) + " " + Mathf.FloorToInt(place.z / 8);
                if (!parts.TryGetValue(key, out var list)) parts[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = at * part.transform.localToWorldMatrix });
            }
        }
        var tiles = new Mesh { name = "Planting" };
        var path = Art + "Models/Planting.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(tiles, path);
        long total = 0;
        foreach (var pair in parts)
        {
            var mesh = new Mesh { name = pair.Key, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            AssetDatabase.AddObjectToAsset(mesh, tiles);
            total += mesh.triangles.Length / 3;
            Draw(pair.Key, mesh, looks[pair.Key.Split(' ')[0]], !pair.Key.Contains("grass"));
        }
        var all = Object.FindObjectsByType<MeshFilter>().Where(f => f.GetComponent<Renderer>() && f.GetComponent<Renderer>().enabled && f.sharedMesh);
        Debug.Log("Forest planting tiles " + parts.Count + " triangles " + total + " scene triangles " +
            all.Sum(f => (long)f.sharedMesh.triangles.Length / 3) + " renderers " + all.Count());
    }
}
