using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vuforia;
using Image = UnityEngine.UI.Image;

/// <summary>
/// Builds every DareTiles scene (START, INST, LEVELS, LEVEL 1-5, END), the build list, and the
/// Android player settings. Menu: DareTiles/... or batch mode via -executeMethod.
/// Re-running overwrites the scenes, so make manual tweaks after the last rebuild.
/// </summary>
public static class DareTilesBuilder
{
    const string ScenesDir = "Assets/Scenes";
    const string ApkPath = "Builds/DareTiles.apk";
    const string XcodePath = "Builds/iOS"; // Xcode project; open it on a Mac to build for iPhone
    const string LicenseFile = "VuforiaLicense.txt"; // project root, one line: your Vuforia license key

    static readonly Color Ink = new Color32(11, 6, 18, 255);
    static readonly Color Panel = new Color32(24, 12, 40, 235);
    static readonly Color Orange = new Color32(255, 122, 26, 255);
    static readonly Color Cream = new Color32(255, 241, 214, 255);
    static readonly Color Muted = new Color32(185, 167, 214, 255);
    static readonly Color Dim = new Color32(255, 255, 255, 40);

    static Font serif, sansBold, sans;
    static Sprite rounded, roundedOutline, circle, ring, star, fade, pumpkin, bgNight;
    static SceneChanger changer;

    // ───────────────────────── entry points ─────────────────────────

    [MenuItem("DareTiles/1. Build Scenes + Settings")]
    public static void BuildAll()
    {
        LoadAssets();
        ApplyLicense();

        BuildStart();
        BuildInstructions();
        BuildLevels();
        for (int i = 1; i <= DareData.Levels.Length; i++) BuildLevel(i);
        for (int i = 1; i <= DareData.Levels.Length; i++) DareTilesCards.AddToLevel(i);
        BuildEnd();

        string[] order = { "START", "INST", "LEVELS", "LEVEL 1", "LEVEL 2", "LEVEL 3", "LEVEL 4", "LEVEL 5", "END" };
        EditorBuildSettings.scenes = order.Select(n => new EditorBuildSettingsScene($"{ScenesDir}/{n}.unity", true)).ToArray();

        ApplyPlayerSettings();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene($"{ScenesDir}/START.unity");
        Debug.Log("[DareTiles] Scenes, build list and player settings are ready.");
    }

    [MenuItem("DareTiles/2. Build Android APK")]
    public static void BuildApk()
    {
        ApplyPlayerSettings();
        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });
        Debug.Log($"[DareTiles] Build {report.summary.result}: {ApkPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    [MenuItem("DareTiles/3. Export iOS Xcode Project")]
    public static void BuildIos()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
        {
            Debug.LogError("[DareTiles] iOS Build Support is not installed. Unity Hub → Installs → 6000.3.23f1 → Add modules → iOS Build Support.");
            return;
        }
        ApplyPlayerSettings();
        Directory.CreateDirectory(XcodePath);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = XcodePath,
            target = BuildTarget.iOS,
            options = BuildOptions.None,
        });
        Debug.Log($"[DareTiles] iOS export {report.summary.result}: {XcodePath} (open Unity-iPhone.xcodeproj on a Mac)");
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    /// <summary>Batch mode: build everything, then the APK.</summary>
    public static void BuildAllAndApk()
    {
        BuildAll();
        BuildApk();
    }

    // ───────────────────────── settings ─────────────────────────

    static void ApplyLicense()
    {
        if (!File.Exists(LicenseFile)) return;
        string key = File.ReadAllText(LicenseFile).Trim();
        if (key.Length == 0) return;
        VuforiaConfiguration.Instance.Vuforia.LicenseKey = key;
        EditorUtility.SetDirty(VuforiaConfiguration.Instance);
        Debug.Log("[DareTiles] Vuforia license key applied.");
    }

    static void ApplyPlayerSettings()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.companyName = "VRARMR";
        PlayerSettings.productName = "Dare Tiles";
        PlayerSettings.SetApplicationIdentifier(android, "com.VRARMR.Daretiles");
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        // iOS: Vuforia needs the camera permission text (iOS refuses camera access without it), ARM64 + Metal.
        var ios = NamedBuildTarget.iOS;
        PlayerSettings.SetApplicationIdentifier(ios, "com.VRARMR.Daretiles");
        PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.cameraUsageDescription = "Dare Tiles uses the camera to scan the posters and show your dares in AR.";
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.buildNumber = "1";
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, true);

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/app_icon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        // Sprites/Default is used for the dare cards at runtime.
        var graphics = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphics);
        var list = so.FindProperty("m_AlwaysIncludedShaders");
        Shader sprite = Shader.Find("Sprites/Default");
        bool has = false;
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == sprite) has = true;
        if (!has && sprite != null)
        {
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sprite;
            so.ApplyModifiedProperties();
        }
    }

    // ───────────────────────── scenes ─────────────────────────

    static void BuildStart()
    {
        var root = NewMenuScene(out var canvas);

        var p = Img(canvas, "Pumpkin", pumpkin, Color.white);
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 560), new Vector2(260, 260));
        Motion(p.gameObject, bob: 14f, speed: 1.6f);

        var title = new GameObject("Title", typeof(RectTransform));
        title.transform.SetParent(canvas, false);
        Place((RectTransform)title.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1000, 520));
        var dare = Label(title.transform, "DARE", serif, 250, Orange, TextAnchor.MiddleCenter);
        Place(dare.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1000, 300));
        Glow(dare.gameObject, new Color(1f, 0.35f, 0f, 0.55f));
        var tiles = Label(title.transform, "TILES", serif, 170, Cream, TextAnchor.MiddleCenter);
        Place(tiles.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1000, 220));
        Glow(tiles.gameObject, new Color(0f, 0f, 0f, 0.7f));
        Motion(title, bob: 8f, speed: 1.1f);

        var tag = Label(canvas, "Scan a tile.  Face the dare.", sans, 46, Muted, TextAnchor.MiddleCenter);
        Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1000, 80));

        var play = Btn(canvas, "PLAY", Orange, Ink, 70, new Vector2(0, -330), new Vector2(640, 170));
        Go(play, "INST");
        Motion(play.gameObject, pulse: 0.025f, speed: 1.8f);
        var quit = OutlineBtn(canvas, "QUIT", Cream, 44, new Vector2(0, -530), new Vector2(420, 120));
        UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(changer.Quit));

        var foot = Label(canvas, "HALLOWEEN EDITION  •  5 LEVELS  •  100 DARES", sansBold, 30, Muted, TextAnchor.MiddleCenter);
        Place(foot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(1000, 60));

        Save(root, "START");
    }

    static void BuildInstructions()
    {
        var root = NewMenuScene(out var canvas, dim: true);
        Header(canvas, "HOW TO PLAY", "Survive the night, one dare at a time.");

        string[,] steps =
        {
            { "Pick a level", "5 levels, 20 dares each. It gets scarier as you climb." },
            { "Scan a tile", "Point the camera at any Dare Tile. A random dare rises from it." },
            { "Start the timer", "Every level has a time limit. Perform before it runs out!" },
            { "Next dare", "Tap NEXT DARE for a fresh shuffle, or scan another tile." },
        };
        for (int i = 0; i < 4; i++)
        {
            var card = Img(canvas, $"Step {i + 1}", rounded, Panel, sliced: true);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 430 - i * 270), new Vector2(960, 240));
            var border = Img(card.transform, "Border", roundedOutline, new Color(1f, 0.48f, 0.1f, 0.35f), sliced: true);
            Stretch(border.rectTransform);

            var num = Img(card.transform, "Num", circle, Orange);
            Place(num.rectTransform, new Vector2(0f, 0.5f), new Vector2(110, 0), new Vector2(130, 130));
            var n = Label(num.transform, (i + 1).ToString(), serif, 76, Ink, TextAnchor.MiddleCenter);
            Stretch(n.rectTransform);

            var t = Label(card.transform, steps[i, 0].ToUpper(), sansBold, 46, Cream, TextAnchor.LowerLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(560, 40), new Vector2(700, 70));
            var b = Label(card.transform, steps[i, 1], sans, 34, Muted, TextAnchor.UpperLeft);
            Place(b.rectTransform, new Vector2(0f, 0.5f), new Vector2(560, -40), new Vector2(700, 100));
        }

        var back = OutlineBtn(canvas, "BACK", Cream, 44, new Vector2(-250, -640), new Vector2(380, 140));
        Go(back, "START");
        var go = Btn(canvas, "LET'S GO", Orange, Ink, 50, new Vector2(210, -640), new Vector2(460, 140));
        Go(go, "LEVELS");
        Motion(go.gameObject, pulse: 0.02f, speed: 1.8f);

        Save(root, "INST");
    }

    static void BuildLevels()
    {
        var root = NewMenuScene(out var canvas, dim: true);
        Header(canvas, "PICK YOUR LEVEL", "Difficulty rises with every level.");

        for (int i = 0; i < DareData.Levels.Length; i++)
        {
            var lv = DareData.Levels[i];
            var card = Img(canvas, $"Level {i + 1}", rounded, Panel, sliced: true);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 470 - i * 225), new Vector2(960, 200));
            var border = Img(card.transform, "Border", roundedOutline, new Color(lv.color.r, lv.color.g, lv.color.b, 0.6f), sliced: true);
            Stretch(border.rectTransform);
            card.raycastTarget = true;
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            Go(btn, $"LEVEL {i + 1}");
            Motion(card.gameObject);

            var badge = Img(card.transform, "Badge", circle, lv.color);
            Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(105, 0), new Vector2(130, 130));
            var n = Label(badge.transform, (i + 1).ToString(), serif, 78, Ink, TextAnchor.MiddleCenter);
            Stretch(n.rectTransform);

            var t = Label(card.transform, $"LEVEL {i + 1}", serif, 50, lv.color, TextAnchor.LowerLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(430, 32), new Vector2(420, 70));
            var s = Label(card.transform, lv.title, sansBold, 28, Cream, TextAnchor.UpperLeft);
            Place(s.rectTransform, new Vector2(0f, 0.5f), new Vector2(510, -20), new Vector2(580, 44));
            Stars(card.transform, lv.stars, lv.color, new Vector2(237, -64), 34, alignLeft: true);

            var time = Img(card.transform, "Time", rounded, new Color(1f, 1f, 1f, 0.08f), sliced: true);
            Place(time.rectTransform, new Vector2(1f, 0.5f), new Vector2(-120, 0), new Vector2(180, 80));
            var tt = Label(time.transform, lv.seconds + "s", sansBold, 38, Cream, TextAnchor.MiddleCenter);
            Stretch(tt.rectTransform);
        }

        var back = OutlineBtn(canvas, "BACK", Cream, 44, new Vector2(0, -660), new Vector2(420, 130));
        Go(back, "START");

        Save(root, "LEVELS");
    }

    static void BuildLevel(int n)
    {
        var lv = DareData.Levels[n - 1];
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject cam = CreateARCamera();
        cam.name = "ARCamera";

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var spawner = new GameObject("DareTiles").AddComponent<DareTileSpawner>();

        var canvas = MakeCanvas("HUD", out changer);
        MakeEventSystem();
        var hud = canvas.gameObject.AddComponent<LevelHUD>();
        hud.spawner = spawner;

        // Top fade + bar
        var topFade = Img(canvas, "TopFade", fade, new Color(0.04f, 0.02f, 0.07f, 0.9f));
        topFade.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
        Place(topFade.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -200), new Vector2(1080, 400), stretchX: true);

        var back = CircleBtn(canvas, "‹", new Vector2(0f, 1f), new Vector2(100, -130));
        Go(back, "LEVELS");

        var title = Label(canvas, $"LEVEL {n}", serif, 76, lv.color, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(600, 100));
        Glow(title.gameObject, new Color(0, 0, 0, 0.7f));
        var sub = Label(canvas, lv.title, sansBold, 30, Cream, TextAnchor.MiddleCenter);
        Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -165), new Vector2(640, 50));
        var starRow = new GameObject("Stars", typeof(RectTransform));
        starRow.transform.SetParent(canvas, false);
        Place((RectTransform)starRow.transform, new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(300, 40));
        Stars(starRow.transform, lv.stars, lv.color, Vector2.zero, 30, alignLeft: false);

        string nextScene = n < DareData.Levels.Length ? $"LEVEL {n + 1}" : "END";
        var next = Btn(canvas, n < DareData.Levels.Length ? "NEXT ›" : "FINISH ›", new Color(1, 1, 1, 0.12f), Cream, 34,
            Vector2.zero, new Vector2(210, 90));
        Place((RectTransform)next.transform, new Vector2(1f, 1f), new Vector2(-130, -130), new Vector2(210, 90));
        Go(next, nextScene);

        // Scan hint: corner frame + pill
        var hintGo = new GameObject("ScanHint", typeof(RectTransform), typeof(CanvasGroup));
        hintGo.transform.SetParent(canvas, false);
        Stretch((RectTransform)hintGo.transform);
        hud.hint = hintGo.GetComponent<CanvasGroup>();
        var frame = new GameObject("Frame", typeof(RectTransform));
        frame.transform.SetParent(hintGo.transform, false);
        Place((RectTransform)frame.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(620, 820));
        Corners(frame.transform, lv.color, 620, 820);
        Motion(frame, pulse: 0.015f, speed: 1.6f, press: false);
        var pill = Img(hintGo.transform, "Pill", rounded, new Color(0.04f, 0.02f, 0.07f, 0.85f), sliced: true);
        Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 260), new Vector2(860, 130));
        var hintText = Label(pill.transform, "Point your camera at a Dare Tile", sansBold, 40, Cream, TextAnchor.MiddleCenter);
        Stretch(hintText.rectTransform);
        var meta = Label(hintGo.transform, $"{lv.timeLabel} per dare  •  {lv.goal}", sans, 30, Muted, TextAnchor.MiddleCenter);
        Place(meta.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1000, 60));
        Glow(meta.gameObject, new Color(0, 0, 0, 0.9f));

        // Dare sheet
        var sheet = Img(canvas, "DareSheet", rounded, new Color(0.07f, 0.03f, 0.12f, 0.95f), sliced: true);
        var sheetRt = sheet.rectTransform;
        sheetRt.anchorMin = sheetRt.anchorMax = new Vector2(0.5f, 0f);
        sheetRt.pivot = new Vector2(0.5f, 0f);
        sheetRt.anchoredPosition = new Vector2(0, 40);
        sheetRt.sizeDelta = new Vector2(1010, 700);
        hud.sheet = sheetRt;
        var sb = Img(sheet.transform, "Border", roundedOutline, lv.color, sliced: true);
        Stretch(sb.rectTransform);
        var handle = Img(sheet.transform, "Handle", rounded, Dim, sliced: true);
        Place(handle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(140, 12));

        hud.dareNumberText = Label(sheet.transform, "DARE #01", sansBold, 44, lv.color, TextAnchor.MiddleLeft);
        Place(hud.dareNumberText.rectTransform, new Vector2(0f, 1f), new Vector2(290, -95), new Vector2(480, 70));
        var tp = Img(sheet.transform, "TimePill", rounded, new Color(1, 1, 1, 0.1f), sliced: true);
        Place(tp.rectTransform, new Vector2(1f, 1f), new Vector2(-180, -95), new Vector2(260, 70));
        var tpt = Label(tp.transform, lv.timeLabel, sansBold, 30, Cream, TextAnchor.MiddleCenter);
        Stretch(tpt.rectTransform);

        hud.dareText = Label(sheet.transform, "Dare text", sansBold, 54, Cream, TextAnchor.MiddleCenter);
        hud.dareText.resizeTextForBestFit = true;
        hud.dareText.resizeTextMinSize = 30;
        hud.dareText.resizeTextMaxSize = 56;
        Place(hud.dareText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -290), new Vector2(900, 300));

        var start = Btn(sheet.transform, "START TIMER", lv.color, Ink, 50, Vector2.zero, new Vector2(900, 150));
        Place((RectTransform)start.transform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(900, 150));
        UnityEventTools.AddPersistentListener(start.onClick, new UnityAction(hud.StartTimer));
        hud.startButton = start.gameObject;

        var timerRow = new GameObject("TimerRow", typeof(RectTransform));
        timerRow.transform.SetParent(sheet.transform, false);
        Place((RectTransform)timerRow.transform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(900, 170));
        hud.timerRow = timerRow;
        var ringBg = Img(timerRow.transform, "RingBg", ring, Dim);
        Place(ringBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(85, 0), new Vector2(170, 170));
        hud.timerFill = Img(ringBg.transform, "RingFill", ring, lv.color);
        Stretch(hud.timerFill.rectTransform);
        hud.timerFill.type = Image.Type.Filled;
        hud.timerFill.fillMethod = Image.FillMethod.Radial360;
        hud.timerFill.fillOrigin = (int)Image.Origin360.Top;
        hud.timerFill.fillClockwise = false;
        hud.timerText = Label(ringBg.transform, lv.seconds.ToString(), serif, 66, Cream, TextAnchor.MiddleCenter);
        Stretch(hud.timerText.rectTransform);
        hud.timerCaption = Label(timerRow.transform, "PERFORM!", serif, 54, Cream, TextAnchor.MiddleLeft);
        Place(hud.timerCaption.rectTransform, new Vector2(0f, 0.5f), new Vector2(390, 0), new Vector2(380, 100));
        var done = Btn(timerRow.transform, "NEXT DARE", lv.color, Ink, 36, Vector2.zero, new Vector2(300, 130));
        Place((RectTransform)done.transform, new Vector2(1f, 0.5f), new Vector2(-150, 0), new Vector2(300, 130));
        UnityEventTools.AddPersistentListener(done.onClick, new UnityAction(hud.FinishDare));
        timerRow.SetActive(false);

        Save(canvas.root.gameObject, $"LEVEL {n}", scene);
        InjectImageTargets($"{ScenesDir}/LEVEL {n}.unity");
    }

    static void BuildEnd()
    {
        var root = NewMenuScene(out var canvas);

        var p = Img(canvas, "Pumpkin", pumpkin, Color.white);
        Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 470), new Vector2(340, 340));
        Motion(p.gameObject, bob: 18f, speed: 1.4f);

        var t1 = Label(canvas, "YOU", serif, 150, Cream, TextAnchor.MiddleCenter);
        Place(t1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1000, 180));
        var t2 = Label(canvas, "SURVIVED!", serif, 170, Orange, TextAnchor.MiddleCenter);
        Place(t2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1060, 200));
        Glow(t2.gameObject, new Color(1f, 0.35f, 0f, 0.55f));
        Motion(t2.gameObject, pulse: 0.02f, speed: 1.4f, press: false);

        var msg = Label(canvas, "All 5 levels conquered.\nOnly legends make it this far.", sans, 44, Muted, TextAnchor.MiddleCenter);
        Place(msg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(1000, 140));

        var again = Btn(canvas, "PLAY AGAIN", Orange, Ink, 56, new Vector2(0, -400), new Vector2(640, 160));
        Go(again, "LEVELS");
        Motion(again.gameObject, pulse: 0.02f, speed: 1.8f);
        var menu = OutlineBtn(canvas, "MAIN MENU", Cream, 44, new Vector2(0, -590), new Vector2(480, 130));
        Go(menu, "START");

        Save(root, "END");
    }

    // ───────────────────────── scene helpers ─────────────────────────

    static GameObject NewMenuScene(out Transform canvas, bool dim = false)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Ink;
        cam.transform.position = new Vector3(0, 0, -10);

        canvas = MakeCanvas("Canvas", out changer);
        MakeEventSystem();

        var bg = Img(canvas, "Background", bgNight, Color.white);
        bg.raycastTarget = false;
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1080f / 1920f;
        Stretch(bg.rectTransform);
        if (dim) Stretch(Img(canvas, "Dim", null, new Color(0.03f, 0.01f, 0.06f, 0.55f)).rectTransform);
        return canvas.root.gameObject;
    }

    static Transform MakeCanvas(string name, out SceneChanger sceneChanger)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        sceneChanger = go.AddComponent<SceneChanger>();
        return go.transform;
    }

    static void MakeEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static GameObject CreateARCamera()
    {
        Selection.activeGameObject = null;
        if (EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera"))
        {
            var vb = UnityEngine.Object.FindFirstObjectByType<VuforiaBehaviour>();
            if (vb != null) return vb.gameObject;
        }

        // Fallback: assemble the AR camera by hand.
        var go = new GameObject("ARCamera", typeof(Camera));
        go.tag = "MainCamera";
        var cam = go.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        go.AddComponent<VuforiaBehaviour>();
        var handler = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DefaultInitializationErrorHandler")).FirstOrDefault(t => t != null);
        if (handler != null) go.AddComponent(handler);
        return go;
    }

    /// <summary>
    /// Writes one Vuforia Image Target (From Database: Dare_Tiles) per XML target straight into the saved
    /// scene file. Vuforia's own "Image Target" menu needs its native library, which the Linux editor lacks.
    /// </summary>
    static void InjectImageTargets(string scenePath)
    {
        const string dataSet = "Vuforia/Dare_Tiles.xml";
        const string vuforiaDll = "guid: 8a9a760f95896c34689febc965510927, type: 3";
        string yaml = File.ReadAllText(scenePath);
        if (yaml.Contains("m_Name: Tile_")) return;

        var xml = new System.Xml.XmlDocument();
        xml.Load("Assets/StreamingAssets/" + dataSet);
        var rng = new System.Random(scenePath.GetHashCode());
        long Id() => rng.Next(1000000000, int.MaxValue);
        var inv = System.Globalization.CultureInfo.InvariantCulture;

        var objects = new System.Text.StringBuilder();
        var children = new System.Text.StringBuilder();
        int i = 0;
        foreach (System.Xml.XmlElement node in xml.GetElementsByTagName("ImageTarget"))
        {
            string name = node.GetAttribute("name");
            var size = node.GetAttribute("size").Split(' ').Select(v => float.Parse(v, inv)).ToArray();
            long go = Id(), tr = Id(), beh = Id(), prev = Id();
            children.Append($"  - {{fileID: {tr}}}\n");
            string x = ((i % 6) * 1.3f).ToString(inv), z = ((i / 6) * 2f).ToString(inv);
            objects.Append(
$@"--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {tr}}}
  - component: {{fileID: {beh}}}
  - component: {{fileID: {prev}}}
  m_Layer: 0
  m_Name: Tile_{name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tr}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: {x}, y: 0, z: {z}}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!114 &{beh}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: -1631628248, {vuforiaDll}}}
  m_Name: 
  m_EditorClassIdentifier: Vuforia.Unity.Engine.dll::Vuforia.ImageTargetBehaviour
  PreviewVisible: 1
  RuntimeOcclusion: 0
  RuntimeCollider: 0
  mTrackableName: {name}
  mInitializedInEditor: 1
  mDataSetPath: {dataSet}
  mAspectRatio: {(size[1] / size[0]).ToString(inv)}
  mImageTargetType: 0
  mWidth: {size[0].ToString(inv)}
  mHeight: {size[1].ToString(inv)}
  mRuntimeTexture: {{fileID: 0}}
  mMotionHint: 1
  mTrackingOptimization: 0
  mTrackingOptimizationNeedsUpgrade: 0
  mPreview: {{fileID: {prev}}}
--- !u!114 &{prev}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 1778676317, {vuforiaDll}}}
  m_Name: 
  m_EditorClassIdentifier: Vuforia.Unity.Engine.dll::Vuforia.ImageTargetPreview
  mObserverBehaviour: {{fileID: {beh}}}
  mHiddenRoot: {{fileID: 0}}
  mTargetName: {name}
  mDatasetName: {dataSet}
  mCastedBehaviour: {{fileID: {beh}}}
  mMeshFilter: {{fileID: 0}}
  mMeshRenderer: {{fileID: 0}}
");
            i++;
        }

        int roots = yaml.IndexOf("--- !u!1660057539", StringComparison.Ordinal);
        yaml = yaml.Insert(roots, objects.ToString().Replace("\r", ""));
        yaml = yaml.Replace("  m_Roots:\n", "  m_Roots:\n" + children);
        File.WriteAllText(scenePath, yaml);
        AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
        Debug.Log($"[DareTiles] Added {i} image targets to {scenePath}");
    }

    static void Save(GameObject anyRoot, string name, Scene scene = default)
    {
        if (!scene.IsValid()) scene = anyRoot.scene;
        Directory.CreateDirectory(ScenesDir);
        EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{name}.unity");
    }

    static void Header(Transform canvas, string title, string subtitle)
    {
        var t = Label(canvas, title, serif, 92, Orange, TextAnchor.MiddleCenter);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(1040, 140));
        Glow(t.gameObject, new Color(1f, 0.35f, 0f, 0.45f));
        var s = Label(canvas, subtitle, sans, 40, Muted, TextAnchor.MiddleCenter);
        Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -285), new Vector2(1000, 60));
    }

    static void Stars(Transform parent, int count, Color color, Vector2 pos, float size, bool alignLeft)
    {
        for (int i = 0; i < 5; i++)
        {
            var s = Img(parent, $"Star {i + 1}", star, i < count ? color : Dim);
            float x = alignLeft ? pos.x + i * (size + 8) : (i - 2) * (size + 8);
            Place(s.rectTransform, new Vector2(alignLeft ? 0f : 0.5f, 0.5f), new Vector2(x, pos.y), new Vector2(size, size));
        }
    }

    static void Corners(Transform parent, Color color, float w, float h)
    {
        const float len = 110f, thick = 12f;
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? 1 : -1;
            var a = Img(parent, $"Corner {i}H", null, color);
            Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(sx * (w / 2 - len / 2), sy * (h / 2 - thick / 2)), new Vector2(len, thick));
            var b = Img(parent, $"Corner {i}V", null, color);
            Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(sx * (w / 2 - thick / 2), sy * (h / 2 - len / 2)), new Vector2(thick, len));
        }
    }

    // ───────────────────────── UI primitives ─────────────────────────

    static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    static Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Button Btn(Transform parent, string label, Color fill, Color textColor, int fontSize, Vector2 pos, Vector2 size)
    {
        var img = Img(parent, label + " Button", rounded, fill, sliced: true);
        img.raycastTarget = true;
        Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        var shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.5f);
        shadow.effectDistance = new Vector2(0, -8);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        b.colors = colors;
        var t = Label(img.transform, label, sansBold, fontSize, textColor, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        Motion(img.gameObject);
        return b;
    }

    static Button OutlineBtn(Transform parent, string label, Color color, int fontSize, Vector2 pos, Vector2 size)
    {
        var b = Btn(parent, label, new Color(0.04f, 0.02f, 0.07f, 0.6f), color, fontSize, pos, size);
        var o = Img(b.transform, "Outline", roundedOutline, new Color(color.r, color.g, color.b, 0.7f), sliced: true);
        Stretch(o.rectTransform);
        o.transform.SetAsFirstSibling();
        return b;
    }

    static Button CircleBtn(Transform parent, string label, Vector2 anchor, Vector2 pos)
    {
        var img = Img(parent, "Back Button", circle, new Color(1, 1, 1, 0.12f));
        img.raycastTarget = true;
        Place(img.rectTransform, anchor, pos, new Vector2(110, 110));
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var t = Label(img.transform, label, sansBold, 80, Cream, TextAnchor.MiddleCenter);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-3, 8), new Vector2(110, 120));
        Motion(img.gameObject);
        return b;
    }

    static void Go(Button b, string scene)
    {
        UnityEventTools.AddStringPersistentListener(b.onClick, new UnityAction<string>(changer.LoadScene), scene);
    }

    static void Glow(GameObject go, Color color)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(4, -4);
        var s = go.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.6f);
        s.effectDistance = new Vector2(0, -10);
    }

    static void Motion(GameObject go, float bob = 0f, float pulse = 0f, float speed = 1.5f, bool press = true)
    {
        var m = go.GetComponent<UIMotion>();
        if (m == null) m = go.AddComponent<UIMotion>();
        m.bobAmount = bob;
        m.pulseAmount = pulse;
        m.speed = speed;
        m.pressSquash = press;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, bool stretchX = false)
    {
        rt.anchorMin = stretchX ? new Vector2(0f, anchor.y) : anchor;
        rt.anchorMax = stretchX ? new Vector2(1f, anchor.y) : anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = stretchX ? new Vector2(0f, size.y) : size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void LoadAssets()
    {
        AssetDatabase.ImportAsset("Assets/UI", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Assets/Resources/DARES", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

        serif = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSerifDisplay-Black.ttf");
        sansBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSans-Bold.ttf");
        sans = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSans-Regular.ttf");
        rounded = Sprite("rounded.png");
        roundedOutline = Sprite("rounded_outline.png");
        circle = Sprite("circle.png");
        ring = Sprite("ring.png");
        star = Sprite("star.png");
        fade = Sprite("fade.png");
        pumpkin = Sprite("pumpkin.png");
        bgNight = Sprite("bg_night.jpg");
    }

    static Sprite Sprite(string file)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/" + file);
        if (s == null) Debug.LogError("[DareTiles] Missing sprite Assets/UI/" + file);
        return s;
    }
}
