using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Zuppi.Exploration;

// Places the ring that shows where a tap leads, and connects tap to walk.
// Safe to run again. It replaces only the objects it made.
public static class BuildGuide
{
    const string Art = "Assets/Zuppi/Art/Forest/";

    [MenuItem("Zuppi/Rebuild tap to walk")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EnchantedForest.unity");
        var walk = Object.FindAnyObjectByType<ForestWalk>();
        BuildSettings.Place(walk);

        BuildMission.Remove(walk.transform, "Walk marker");
        var marker = BuildMission.Node("Walk marker", walk.transform);
        // Just above the trail and the new deck.
        marker.transform.position = new Vector3(0, 0.05f, 0);
        marker.AddComponent<MeshFilter>().sharedMesh = Ring();
        var look = marker.AddComponent<MeshRenderer>();
        look.sharedMaterials = new[]
        {
            Plain("Walk marker", new Color32(255, 189, 87, 255)), Plain("Walk marker edge", new Color32(23, 59, 60, 255))
        };
        look.shadowCastingMode = ShadowCastingMode.Off;
        look.receiveShadows = false;
        marker.SetActive(false);

        if (walk.TryGetComponent<TrailGuide>(out var old)) Object.DestroyImmediate(old);
        var guide = walk.gameObject.AddComponent<TrailGuide>();
        BuildMission.Set(guide, ("walker", Object.FindAnyObjectByType<TrailWalker>()), ("view", Object.FindAnyObjectByType<TrailCamera>()),
            ("focus", walk.GetComponent<ForestFocus>()), ("marker", marker));
        BuildMission.Set(walk, ("guide", guide));
        if (!guide.Ready) throw new System.InvalidOperationException("Tap to walk is incomplete.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Tap to walk rebuilt");
    }

    // A gold ring between two dark ones, so it stands out on sunlit sand and on shaded grass.
    // Wide enough to show on both sides of the explorer when the child taps straight ahead.
    static Mesh Ring()
    {
        const int around = 40;
        var radii = new[] { 0.32f, 0.39f, 0.56f, 0.63f };
        var points = new Vector3[(around + 1) * radii.Length];
        for (var i = 0; i <= around; i++)
        {
            var angle = i * 2 * Mathf.PI / around;
            for (var r = 0; r < radii.Length; r++)
                points[i * radii.Length + r] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radii[r];
        }

        int[] Bands(params int[] inner)
        {
            var faces = new int[around * inner.Length * 6];
            var at = 0;
            for (var i = 0; i < around; i++)
                foreach (var r in inner)
                {
                    int a = i * radii.Length + r, b = a + 1, c = a + radii.Length, d = c + 1;
                    foreach (var corner in new[] { a, b, c, c, b, d }) faces[at++] = corner;
                }
            return faces;
        }

        const string path = Art + "Models/WalkMarker.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh(), path);
        mesh.Clear();
        mesh.name = "WalkMarker";
        mesh.vertices = points;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(Bands(1), 0);
        mesh.SetTriangles(Bands(0, 2), 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Material Plain(string name, Color color)
    {
        var path = Art + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Zuppi/Marker")), path);
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }
}
