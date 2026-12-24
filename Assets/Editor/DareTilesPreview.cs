using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Renders every scene's UI at 1080x1920 into Builds/previews/ for a quick look without a device.</summary>
public static class DareTilesPreview
{
    [MenuItem("DareTiles/3. Save UI Previews")]
    public static void SavePreviews()
    {
        Directory.CreateDirectory("Builds/previews");
        foreach (var s in EditorBuildSettings.scenes)
        {
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var camGo = new GameObject("PreviewCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.27f, 0.3f); // stands in for the camera feed
            cam.orthographic = true;

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"Builds/previews/{scene.name}.png", tex.EncodeToPNG());
            Debug.Log($"[DareTiles] Preview saved: {scene.name}");
        }
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path, OpenSceneMode.Single);
    }

    /// <summary>Top-down render of LEVEL 1's image targets with their dare cards.</summary>
    public static void SaveTargetsPreview()
    {
        Directory.CreateDirectory("Builds/previews");
        EditorSceneManager.OpenScene("Assets/Scenes/LEVEL 1.unity", OpenSceneMode.Single);
        var cam = new GameObject("PreviewCam", typeof(Camera)).GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3.6f;
        cam.transform.position = new Vector3(3.25f, 10f, 2.4f);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.18f);
        var rt = new RenderTexture(1600, 1200, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 1200, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 1200), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes("Builds/previews/LEVEL 1 targets.png", tex.EncodeToPNG());
        Debug.Log("[DareTiles] Targets preview saved");
    }
}
