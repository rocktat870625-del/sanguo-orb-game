#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

// 历史科普转珠：竖屏 720x1280，旧相片复古色调。
public static class HistoryOrbBuilder
{
    const string ART = "Assets/OrbPuzzle/HistoryArt";
    const string SCENE = "Assets/Scenes/HistoryOrbPuzzle.unity";
    static Font font;

    static void Folder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int i = path.LastIndexOf('/');
            Folder(path.Substring(0, i));
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }
    }

    static Sprite Sp(string name)
    {
        string path = ART + "/" + name + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            if (name == "paper_panel") imp.spriteBorder = new Vector4(20, 20, 20, 20);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Text Txt(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 wh, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = wh;
        var tx = go.AddComponent<Text>();
        tx.font = font; tx.fontSize = size; tx.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        tx.color = color; tx.alignment = anchor; tx.text = text; tx.raycastTarget = false;
        return tx;
    }

    static Image Img(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 wh, Color color, Image.Type type = Image.Type.Simple)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = wh;
        var im = go.AddComponent<Image>();
        im.sprite = sp; im.type = type; im.color = color; im.raycastTarget = false;
        return im;
    }

    static Image Pic(Transform parent, string name, string sprite, Vector2 pos, float width, Color color)
    {
        var s = Sp(sprite);
        float h = s != null ? width * s.rect.height / s.rect.width : width * 0.2f;
        return Img(parent, name, s, pos, new Vector2(width, h), color);
    }

    public static void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Folder("Assets/OrbPuzzle");
        Folder("Assets/Scenes");
        AssetDatabase.Refresh();

        var gemSprites = new Sprite[6];
        var names = new[] { "gem3_fire", "gem3_water", "gem3_wood", "gem3_light", "gem3_dark", "gem3_heart" };
        for (int i = 0; i < 6; i++) gemSprites[i] = Sp(names[i]);
        var colors = new[]
        {
            new Color(0.92f,0.34f,0.22f), new Color(0.34f,0.68f,0.94f), new Color(0.44f,0.80f,0.38f),
            new Color(0.96f,0.76f,0.28f), new Color(0.60f,0.36f,0.78f), new Color(0.94f,0.50f,0.68f)
        };
        var map = Sp("map_bg");
        var paper = Sp("paper_panel");
        var glow = Sp("glow");
        var boardBg = Sp("board_bg");
        var ring = Sp("ring");
        var resIcons = new Sprite[5];
        var resNames = new[] { "res_intel", "res_medical", "res_food", "res_ammo", "res_comm" };
        for (int i = 0; i < 5; i++) resIcons[i] = Sp(resNames[i]);
        AssetDatabase.SaveAssets();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 相机 + 低饱和旧相片后处理
        var camGO = new GameObject("HistoryCamera");
        camGO.transform.position = new Vector3(0, 0, -10);
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.14f, 0.12f);
        cam.fieldOfView = 60f;
        cam.allowHDR = true;
        var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        string ppPath = ART + "/HistoryPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ppPath);
        if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, ppPath); }
        profile.components.Clear();
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.42f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.62f);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.42f); ca.contrast.Override(12f); ca.saturation.Override(6f);
        ca.colorFilter.Override(new Color(1f, 0.99f, 0.95f));
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.22f); vig.smoothness.Override(0.72f);
        vig.color.Override(new Color(0.14f, 0.11f, 0.08f));
        EditorUtility.SetDirty(profile);
        var volGO = new GameObject("HistoryPostVolume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = profile;

        // Canvas 竖屏
        var canvasGO = new GameObject("HistoryCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam; canvas.planeDistance = 1f;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform root = canvasGO.transform;

        // 底纸
        Img(root, "PaperBase", null, Vector2.zero, new Vector2(760, 1320), new Color(0.21f, 0.19f, 0.16f, 1f));

        // 顶部免责引言（固定）
        Img(root, "DisclaimerBar", paper, new Vector2(0, 606), new Vector2(706, 74), new Color(0.88f, 0.82f, 0.72f, 0.97f), Image.Type.Sliced);
        Pic(root, "DisclaimerText", "txt_disclaimer_v3", new Vector2(0, 606), 682, Color.white);

        // 标题
        Img(root, "TitleBar", paper, new Vector2(0, 552), new Vector2(330, 54), new Color(0.72f, 0.62f, 0.46f, 0.96f), Image.Type.Sliced);
        Pic(root, "TitleText", "txt_title", new Vector2(0, 552), 248, Color.white);

        // HUD: 回合 / 限时 / 体力 / 档案
        Img(root, "HudBar", paper, new Vector2(0, 502), new Vector2(706, 44), new Color(0.62f, 0.54f, 0.42f, 0.92f), Image.Type.Sliced);
        var round = Txt(root, "RoundText", "ROUND 1", 19, new Color(0.98f, 0.93f, 0.80f), new Vector2(-248, 502), new Vector2(150, 36), TextAnchor.MiddleLeft, true);
        var timer = Txt(root, "TimerText", "TIME 5.0s", 19, new Color(1f, 0.80f, 0.62f), new Vector2(-72, 502), new Vector2(150, 36), TextAnchor.MiddleCenter, true);
        var stam = Txt(root, "StaminaText", "STAMINA 5/5", 18, new Color(0.86f, 0.94f, 0.82f), new Vector2(112, 502), new Vector2(180, 36), TextAnchor.MiddleCenter, true);
        var arch = Txt(root, "ArchiveText", "ARCHIVES 0", 18, new Color(0.94f, 0.88f, 0.72f), new Vector2(270, 502), new Vector2(140, 36), TextAnchor.MiddleRight, true);

        // 战场地图草图
        Img(root, "MapFrame", paper, new Vector2(0, 350), new Vector2(690, 288), new Color(1f, 0.98f, 0.92f, 1f), Image.Type.Sliced);
        Img(root, "Map", map, new Vector2(0, 350), new Vector2(674, 274), new Color(0.92f, 0.88f, 0.80f, 1f));

        // 任务进度
        Pic(root, "TaskLabel", "txt_task", new Vector2(-268, 188), 92, new Color(0.96f, 0.90f, 0.76f, 1f));
        Img(root, "ProgressBg", paper, new Vector2(46, 188), new Vector2(548, 34), new Color(0.36f, 0.30f, 0.24f, 0.96f), Image.Type.Sliced);
        var pfill = Img(root, "ProgressFill", null, new Vector2(46, 188), new Vector2(538, 26), new Color(0.70f, 0.52f, 0.26f));
        pfill.type = Image.Type.Filled; pfill.fillMethod = Image.FillMethod.Horizontal; pfill.fillAmount = 0f;
        var ptxt = Txt(root, "ProgressText", "0 / 360", 18, new Color(1f, 0.96f, 0.86f), new Vector2(46, 188), new Vector2(520, 30), TextAnchor.MiddleCenter, true);

        // 战役支援资源组（5 类）
        Pic(root, "ResourceTitle", "txt_resource", new Vector2(0, 140), 160, new Color(0.94f, 0.86f, 0.70f, 1f));
        var resourceIcons = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2f) * 132f;
            Img(root, "ResFrame" + i, paper, new Vector2(x, 70), new Vector2(116, 118), new Color(0.80f, 0.73f, 0.60f, 0.94f), Image.Type.Sliced);
            resourceIcons[i] = Img(root, "ResIcon" + i, resIcons[i], new Vector2(x, 84), new Vector2(60, 60), Color.white);
            Img(root, "ResLabelBg" + i, paper, new Vector2(x, 34), new Vector2(100, 30), new Color(0.34f, 0.28f, 0.20f, 0.92f), Image.Type.Sliced);
            Pic(root, "ResLabel" + i, "txt_res_" + i, new Vector2(x, 34), 84, new Color(0.98f, 0.92f, 0.78f, 1f));
        }

        // 棋盘
        var boardGO = new GameObject("Board");
        boardGO.transform.SetParent(root, false);
        var br = boardGO.AddComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(0, -242);
        br.sizeDelta = new Vector2(620, 516);
        Img(boardGO.transform, "BoardFrame", paper, Vector2.zero, new Vector2(620, 516), new Color(0.52f, 0.42f, 0.30f, 1f), Image.Type.Sliced);
        Img(boardGO.transform, "BoardInner", boardBg, Vector2.zero, new Vector2(588, 484), Color.white);

        var orbs = new Image[30];
        var rects = new RectTransform[30];
        var halos = new Image[30];
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 6; c++)
            {
                int i = r * 6 + c;
                var cell = new GameObject("Orb_" + r + "_" + c);
                cell.transform.SetParent(boardGO.transform, false);
                var crt = cell.AddComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2((c - 2.5f) * 96f, (2 - r) * 96f);
                crt.sizeDelta = new Vector2(100, 100);
                var halo = Img(cell.transform, "Halo", ring, Vector2.zero, new Vector2(120, 120), new Color(1f, 0.88f, 0.40f, 1f));
                halo.gameObject.SetActive(false);
                var orb = Img(cell.transform, "Orb", gemSprites[(r * 2 + c) % 6], Vector2.zero, new Vector2(100, 100), Color.white);
                rects[i] = crt; orbs[i] = orb; halos[i] = halo;
            }

        // Combo 横幅（中间偏上，放棋盘上方）
        var banner = new GameObject("ComboBanner");
        banner.transform.SetParent(root, false);
        var bRT = banner.AddComponent<RectTransform>();
        bRT.anchorMin = bRT.anchorMax = new Vector2(0.5f, 0.5f);
        bRT.anchoredPosition = new Vector2(0, -222);
        bRT.sizeDelta = new Vector2(500, 150);
        Img(banner.transform, "BannerBg", paper, Vector2.zero, new Vector2(500, 130), new Color(0.22f, 0.16f, 0.12f, 0.94f), Image.Type.Sliced);
        var combo = Txt(banner.transform, "ComboText", "", 46, new Color(1f, 0.90f, 0.58f), new Vector2(0, 26), new Vector2(460, 62), TextAnchor.MiddleCenter, true);
        var eff = Txt(banner.transform, "EffectText", "", 20, new Color(0.88f, 0.94f, 0.84f), new Vector2(0, -28), new Vector2(470, 38), TextAnchor.MiddleCenter, true);
        banner.SetActive(false);

        // 底部提示 + 免责小字
        Pic(root, "HintText", "txt_hint", new Vector2(0, -518), 360, new Color(0.86f, 0.80f, 0.68f, 1f));

        // 通关/史料页
        var result = new GameObject("ResultPanel");
        result.transform.SetParent(root, false);
        var resRT = result.AddComponent<RectTransform>();
        resRT.anchorMin = resRT.anchorMax = new Vector2(0.5f, 0.5f);
        resRT.sizeDelta = new Vector2(580, 330);
        Img(result.transform, "ResBg", paper, Vector2.zero, new Vector2(580, 330), new Color(0.98f, 0.94f, 0.84f, 1f), Image.Type.Sliced);
        Pic(result.transform, "ResTitle", "txt_success", new Vector2(0, 100), 230, Color.white);
        var resTx = Txt(result.transform, "ResDesc", "ARCHIVE RECORDED\nNO CASUALTIES  -  SUPPLY SECURED", 20, new Color(0.98f, 0.94f, 0.84f), new Vector2(0, 0), new Vector2(520, 110), TextAnchor.MiddleCenter, true);
        var retry = Txt(result.transform, "RetryBtn", "[ RETRY ]", 24, new Color(0.62f, 0.26f, 0.18f), new Vector2(0, -110), new Vector2(220, 50), TextAnchor.MiddleCenter, true);
        result.SetActive(false);

        var archive = new GameObject("ArchivePanel");
        archive.transform.SetParent(root, false);
        var arRT = archive.AddComponent<RectTransform>();
        arRT.anchorMin = arRT.anchorMax = new Vector2(0.5f, 0.5f);
        arRT.sizeDelta = new Vector2(600, 420);
        Img(archive.transform, "ArBg", paper, Vector2.zero, new Vector2(600, 420), new Color(0.90f, 0.84f, 0.72f, 0.98f), Image.Type.Sliced);
        Pic(archive.transform, "ArTitle", "txt_archive", new Vector2(0, 148), 200, new Color(0.42f, 0.30f, 0.18f, 1f));
        Txt(archive.transform, "ArDesc", "HISTORY ARCHIVE\n\nFILES  /  PHOTOS  /  ORAL RECORDS\n\nALL MATERIAL FROM OFFICIAL SOURCES", 20, new Color(0.34f, 0.28f, 0.22f), new Vector2(0, -10), new Vector2(540, 230), TextAnchor.MiddleCenter, true);
        Txt(archive.transform, "ArClose", "[ CLOSE ]", 22, new Color(0.62f, 0.26f, 0.18f), new Vector2(0, -160), new Vector2(200, 46), TextAnchor.MiddleCenter, true);
        archive.SetActive(false);

        // EventSystem + controller
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        var gm = new GameObject("HistoryOrbGame");
        var game = gm.AddComponent<HistoryOrbGame>();
        game.boardRect = br;
        game.orbImages = orbs; game.orbRects = rects; game.orbHalos = halos;
        game.orbSprites = gemSprites; game.orbColors = colors; game.glowSprite = Sp("glow");
        game.progressFill = pfill; game.progressText = ptxt;
        game.roundText = round; game.timerText = timer; game.staminaText = stam; game.resourceText = arch;
        game.comboText = combo; game.effectText = eff; game.comboBanner = banner;
        game.resourceIcons = resourceIcons;
        game.resultPanel = result; game.archivePanel = archive;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCENE);
        AssetDatabase.SaveAssets();
        Debug.Log("=== HISTORY ORB BUILT " + SCENE + " ===");
    }
}
#endif
