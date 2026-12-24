using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Puts a visible "Dare" card (one of the level's dare images) on every Image Target in LEVEL 1-5,
/// so the augmentation can be seen and tweaked in the Scene view. At runtime DareTileSpawner
/// reuses these cards and shuffles which dare each poster shows.
/// </summary>
public static class DareTilesCards
{
    const string MaterialsDir = "Assets/Materials/Dares";

    [MenuItem("DareTiles/Add Dare Cards To Image Targets")]
    public static void AddToAllLevels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        for (int n = 1; n <= DareData.Levels.Length; n++)
            AddToLevel(n);
        EditorSceneManager.OpenScene("Assets/Scenes/LEVEL 1.unity");
    }

    public static void AddToLevel(int n)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/LEVEL {n}.unity", OpenSceneMode.Single);
        var dares = Directory.GetFiles($"Assets/Resources/DARES/LEVEL {n}", "*.jpg")
            .OrderBy(p => p).Select(p => AssetDatabase.LoadAssetAtPath<Texture2D>(p)).Where(t => t != null).ToArray();
        if (dares.Length == 0)
        {
            Debug.LogError($"[DareTiles] No dare images in Assets/Resources/DARES/LEVEL {n}");
            return;
        }

        var tiles = scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name.StartsWith("Tile_"))
            .OrderBy(t => int.TryParse(t.name.Substring(5), out int k) ? k : 999)
            .ToArray();

        for (int i = 0; i < tiles.Length; i++)
        {
            Transform tile = tiles[i];
            Vector2 size = TileSize(tile);
            Texture2D tex = dares[i % dares.Length];

            Transform card = tile.Find("Dare");
            if (card == null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "Dare";
                card = quad.transform;
                card.SetParent(tile, false);
            }
            card.localPosition = new Vector3(0f, 0.002f, 0f);
            card.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Fit the dare image inside the poster, keeping its aspect ratio.
            float aspect = (float)tex.width / tex.height;
            float w = size.x * 0.95f, h = w / aspect;
            if (h > size.y * 0.95f) { h = size.y * 0.95f; w = h * aspect; }
            card.localScale = new Vector3(w, h, 1f);

            card.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(tex);
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[DareTiles] LEVEL {n}: dare cards on {tiles.Length} image targets");
    }

    /// <summary>Poster size from the serialized Image Target (no Vuforia native calls, so it works on Linux).</summary>
    static Vector2 TileSize(Transform tile)
    {
        foreach (var c in tile.GetComponents<Component>())
        {
            if (c == null) continue;
            var so = new SerializedObject(c);
            var w = so.FindProperty("mWidth");
            var h = so.FindProperty("mHeight");
            if (w != null && h != null && w.floatValue > 0f) return new Vector2(w.floatValue, h.floatValue);
        }
        return new Vector2(1f, 1.4f);
    }

    static Material MaterialFor(Texture2D tex)
    {
        Directory.CreateDirectory(MaterialsDir);
        string path = $"{MaterialsDir}/{tex.name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }
}
