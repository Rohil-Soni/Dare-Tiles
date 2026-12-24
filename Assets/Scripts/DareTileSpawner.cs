using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vuforia;
using Image = UnityEngine.UI.Image;

/// <summary>
/// DareTiles: overlays a random dare (text, per level) on every Vuforia Image Target (poster) in the scene.
/// Drop this on ONE GameObject in each LEVEL scene next to the ARCamera and the Image Targets.
/// The level is taken from the scene name ("LEVEL 1" etc.). Each poster shows a different dare;
/// Reshuffle() deals new ones.
/// </summary>
public class DareTileSpawner : MonoBehaviour
{
    [Tooltip("Database path inside StreamingAssets (only used if the scene has no Image Targets)")]
    public string databasePath = "Vuforia/Dare_Tiles.xml";

    [Tooltip("Target names in Dare_Tiles.xml (5 and 19 are not in the database)")]
    public string[] targetNames =
        { "1", "2", "3", "4", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "20" };

    [Tooltip("Show the dare while the tile is extended-tracked (out of view)")]
    public bool showWhenExtendedTracked = false;

    public enum CardMode { Image, Text, Both }

    [Tooltip("What appears on a scanned poster: the dare image from Resources/DARES/LEVEL N, the text card, or both")]
    public CardMode cardMode = CardMode.Image;

    [Tooltip("How much of the poster the dare image covers")]
    [Range(0.3f, 1.2f)] public float imageScale = 0.95f;

    [Tooltip("Headings on the AR card (falls back to Resources/Fonts/NotoSerifDisplay-Black)")]
    public Font titleFont;

    [Tooltip("Dare text on the AR card (falls back to Resources/Fonts/NotoSans-Bold)")]
    public Font bodyFont;

    [Tooltip("Small AR status line at the bottom of the screen")]
    public bool showStatus = true;

    /// <summary>Raised with the dare number when a tile comes into view, or 0 when no tile is visible.</summary>
    public event Action<int> OnDareFocused;

    class Tile
    {
        public ImageTargetBehaviour target;
        public Canvas overlay;
        public Text number, body;
        public Renderer imageCard;
        public Vector2 size;
        public int dare;
        public bool inView;
    }

    readonly List<Tile> tiles = new List<Tile>();
    int level = 1;
    string status = "Starting AR…";
    string lastSeen = "none";
    bool runtimeTargetsTried;
    string initResult = "waiting";

    void Start()
    {
        level = Mathf.Clamp(DareData.LevelFromName(SceneManager.GetActiveScene().name), 1, DareData.Levels.Length);
        Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (titleFont == null) titleFont = Resources.Load<Font>("Fonts/NotoSerifDisplay-Black") ?? fallback;
        if (bodyFont == null) bodyFont = Resources.Load<Font>("Fonts/NotoSans-Bold") ?? fallback;
        VuforiaApplication.Instance.OnVuforiaInitialized += OnVuforiaInitialized;

        foreach (var t in FindObjectsByType<ImageTargetBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            AddTile(t);
        Debug.Log($"[DareTiles] LEVEL {level}: {tiles.Count} image targets in scene");

        if (tiles.Count == 0)
        {
            if (VuforiaApplication.Instance.IsRunning) CreateRuntimeTargets();
            else VuforiaApplication.Instance.OnVuforiaStarted += CreateRuntimeTargets;
        }
        Reshuffle();
    }

    void OnDestroy()
    {
        if (VuforiaApplication.Instance != null)
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= CreateRuntimeTargets;
            VuforiaApplication.Instance.OnVuforiaInitialized -= OnVuforiaInitialized;
        }
    }

    void OnVuforiaInitialized(VuforiaInitError error)
    {
        initResult = error.ToString();
        Debug.Log($"[DareTiles] Vuforia initialized: {error}");
    }

    void CreateRuntimeTargets()
    {
        if (runtimeTargetsTried) return;
        runtimeTargetsTried = true;
        foreach (string name in targetNames)
        {
            var t = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(databasePath, name);
            if (t == null) { Debug.LogError($"[DareTiles] Could not create target '{name}'"); continue; }
            t.gameObject.name = "Tile_" + name;
            AddTile(t);
        }
        Reshuffle();
    }

    void AddTile(ImageTargetBehaviour target)
    {
        try
        {
            Vector2 size = new Vector2(1f, 1.4f);
            try { Vector2 s = target.GetSize(); if (s.x > 0f && s.y > 0f) size = s; } catch (Exception) { }

            var tile = new Tile { target = target, size = size };

            // Dare image card: the "Dare" quad placed in the scene, or a new one lying flat on the poster.
            Transform card = target.transform.Find("Dare");
            if (card == null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = "Dare";
                card = quad.transform;
                card.SetParent(target.transform, false);
                card.localPosition = new Vector3(0f, 0.002f, 0f);
                card.localRotation = Quaternion.Euler(90f, 0f, 0f);
                quad.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            }
            tile.imageCard = card.GetComponent<Renderer>();
            tile.imageCard.enabled = false;
            BuildOverlay(tile, size);
            tiles.Add(tile);
        }
        catch (Exception e)
        {
            Debug.LogError($"[DareTiles] Could not set up {target.name}: {e}");
        }
    }

    /// <summary>World-space UI panel lying flat on the poster (facing up), sized to the poster.</summary>
    void BuildOverlay(Tile tile, Vector2 size)
    {
        var lv = DareData.Levels[level - 1];
        const float unitsPerMeter = 1000f;

        var go = new GameObject("DareOverlay", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(tile.target.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.004f, 0f);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = Vector3.one / unitsPerMeter;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(size.x * unitsPerMeter * 0.96f, size.y * unitsPerMeter * 0.96f);

        tile.overlay = go.GetComponent<Canvas>();
        tile.overlay.renderMode = RenderMode.WorldSpace;
        tile.overlay.worldCamera = Camera.main;
        tile.overlay.enabled = false;

        var bg = Child<Image>(go.transform, "Background");
        bg.color = new Color(0.06f, 0.03f, 0.1f, 0.92f);
        Stretch(bg.rectTransform, 0f);

        var border = Child<Image>(go.transform, "Border");
        border.color = lv.color;
        Stretch(border.rectTransform, 0f);
        border.rectTransform.anchorMin = new Vector2(0f, 1f);
        border.rectTransform.offsetMin = new Vector2(0f, -110f);

        var title = Child<Text>(border.transform, "Level");
        Stretch(title.rectTransform, 10f);
        Style(title, $"LEVEL {level}  ·  {lv.title}", 44, new Color(0.04f, 0.02f, 0.07f), titleFont);

        tile.number = Child<Text>(go.transform, "Number");
        Stretch(tile.number.rectTransform, 40f);
        tile.number.rectTransform.anchorMin = new Vector2(0f, 1f);
        tile.number.rectTransform.offsetMin = new Vector2(40f, -260f);
        tile.number.rectTransform.offsetMax = new Vector2(-40f, -130f);
        Style(tile.number, "DARE", 100, lv.color, titleFont);
        Glow(tile.number, new Color(0f, 0f, 0f, 0.85f), 5f);

        tile.body = Child<Text>(go.transform, "Dare");
        Stretch(tile.body.rectTransform, 60f);
        tile.body.rectTransform.offsetMax = new Vector2(-60f, -280f);
        tile.body.rectTransform.offsetMin = new Vector2(60f, 160f);
        Style(tile.body, "", 110, new Color(1f, 0.95f, 0.84f), bodyFont);
        tile.body.lineSpacing = 1.05f;
        Glow(tile.body, new Color(0f, 0f, 0f, 0.9f), 4f);
        tile.body.resizeTextForBestFit = true;
        tile.body.resizeTextMinSize = 30;
        tile.body.resizeTextMaxSize = 110;

        var time = Child<Text>(go.transform, "Time");
        Stretch(time.rectTransform, 0f);
        time.rectTransform.anchorMax = new Vector2(1f, 0f);
        time.rectTransform.offsetMax = new Vector2(0f, 140f);
        Style(time, $"TIME  {lv.timeLabel}", 52, lv.color, bodyFont);
    }

    T Child<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(T));
        go.transform.SetParent(parent, false);
        var g = go.GetComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    void Style(Text t, string text, int size, Color color, Font f)
    {
        t.font = f;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Normal; // the fonts are already heavy; faux bold blurs them
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    /// <summary>Dark outline plus drop shadow so text stays readable over the camera image.</summary>
    static void Glow(Text t, Color color, float size)
    {
        var outline = t.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(size, -size);
        var shadow = t.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(0f, -size * 2.5f);
    }

    static void Stretch(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }

    void Update()
    {
        bool running = VuforiaApplication.Instance != null && VuforiaApplication.Instance.IsRunning;
        int tracked = 0;
        Tile focusChanged = null;
        bool lostOne = false;

        foreach (var tile in tiles)
        {
            if (tile.target == null) continue;
            var s = tile.target.TargetStatus.Status;
            bool inView = s == Status.TRACKED || s == Status.LIMITED;
            bool show = inView || (showWhenExtendedTracked && s == Status.EXTENDED_TRACKED);

            bool showText = show && cardMode != CardMode.Image;
            if (tile.overlay.enabled != showText) tile.overlay.enabled = showText;
            if (tile.imageCard != null) tile.imageCard.enabled = show && cardMode != CardMode.Text;
            if (inView) { tracked++; lastSeen = $"{tile.target.name} {s}"; }

            if (inView && !tile.inView) focusChanged = tile;
            if (!inView && tile.inView) lostOne = true;
            tile.inView = inView;
        }

        if (focusChanged != null) OnDareFocused?.Invoke(focusChanged.dare);
        else if (lostOne)
        {
            var still = tiles.Find(t => t.inView);
            OnDareFocused?.Invoke(still != null ? still.dare : 0);
        }

        // Diagnostics: how many targets Vuforia actually loaded (ID >= 0) and its reason for the best one.
        int loaded = 0;
        string info = "-";
        foreach (var tile in tiles)
        {
            if (tile.target == null) continue;
            if (tile.target.ID >= 0) loaded++;
            var ts = tile.target.TargetStatus;
            if (info == "-" || ts.Status != Status.NO_POSE) info = $"{tile.target.name}: {ts.Status}/{ts.StatusInfo}";
        }
        status = $"Init: {initResult} · Vuforia {(running ? "running" : "NOT running")} · targets {tiles.Count} · loaded {loaded} · tracking {tracked}\n" +
                 $"Info: {info} · last seen: {lastSeen}";
    }

    /// <summary>Deal every poster a different random dare from this level.</summary>
    public void Reshuffle()
    {
        int first = (level - 1) * 20 + 1;
        var pool = new List<int>();
        for (int i = 0; i < 20; i++) pool.Add(first + i);
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        for (int i = 0; i < tiles.Count; i++)
        {
            var tile = tiles[i];
            tile.dare = pool[i % pool.Count];
            tile.number.text = $"DARE #{tile.dare - first + 1:00}";
            tile.body.text = DareData.Text(tile.dare);

            if (tile.imageCard != null)
            {
                var tex = Resources.Load<Texture2D>($"DARES/LEVEL {level}/{tile.dare:000}");
                if (tex != null) ApplyImage(tile, tex);
                else Debug.LogError($"[DareTiles] Missing image Resources/DARES/LEVEL {level}/{tile.dare:000}");
            }
        }

        var focused = tiles.Find(t => t.inView);
        if (focused != null) OnDareFocused?.Invoke(focused.dare);
    }

    /// <summary>Puts the dare image on the poster, fitted inside it without stretching.</summary>
    void ApplyImage(Tile tile, Texture2D tex)
    {
        tile.imageCard.material.mainTexture = tex;

        float aspect = (float)tex.width / tex.height;
        float w = tile.size.x * imageScale, h = w / aspect;
        if (h > tile.size.y * imageScale)
        {
            h = tile.size.y * imageScale;
            w = h * aspect;
        }

        // Works whether or not Vuforia scales the target transform.
        float s = tile.target.transform.lossyScale.x;
        if (Mathf.Approximately(s, 0f)) s = 1f;
        tile.imageCard.transform.localScale = new Vector3(w / s, h / s, 1f);
    }

    void OnGUI()
    {
        if (!showStatus) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.height / 70), normal = { textColor = Color.white } };
        var rect = new Rect(16, Screen.height - style.fontSize * 3.6f, Screen.width - 32, style.fontSize * 3.2f);
        GUI.color = new Color(0, 0, 0, 0.55f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 10, rect.y + 4, rect.width - 20, rect.height), status, style);
    }
}
