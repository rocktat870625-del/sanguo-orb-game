#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

// Builds a standalone Puzzle & Dragons style orb-matching scene with URP + post processing.
public static class OrbPuzzleBuilder
{
    const string ART = "Assets/OrbPuzzle/Art";
    const string SCENE = "Assets/Scenes/OrbPuzzle.unity";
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

    static Sprite Save(string name, Texture2D tex, Vector4 border = default(Vector4))
    {
        Folder(ART);
        string path = ART + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        if (border != Vector4.zero) imp.spriteBorder = border;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D New(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false);
    }

    static Sprite OrbSprite(string name, Color baseCol)
    {
        const int S = 128;
        var t = New(S, S);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 63.5f) / 64f, dy = (y - 63.5f) / 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f) { px[y * S + x] = Color.clear; continue; }
                float ndl = Mathf.Clamp01(0.58f + 0.60f * (-dx * 0.55f + dy * 0.83f));
                Color c = baseCol * (0.42f + 0.88f * ndl);
                if (r > 0.84f) c = Color.Lerp(c, baseCol * 1.5f + Color.white * 0.18f, (r - 0.84f) / 0.16f * 0.65f);
                if (r > 0.70f && r < 0.78f) c *= 0.84f;
                float sd = Mathf.Sqrt((dx + 0.30f) * (dx + 0.30f) + (dy - 0.38f) * (dy - 0.38f));
                if (sd < 0.23f) c = Color.Lerp(c, Color.white, (1f - sd / 0.23f) * 0.78f);
                float a = r > 0.96f ? (1f - r) / 0.04f : 1f;
                px[y * S + x] = new Color(c.r, c.g, c.b, a);
            }
        }
        t.SetPixels(px); t.Apply();
        return Save(name, t);
    }

    static Sprite GlowSprite()
    {
        const int S = 96;
        var t = New(S, S);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 47.5f) / 48f, dy = (y - 47.5f) / 48f;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - r, 2.4f);
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px); t.Apply();
        return Save("glow", t);
    }

    static Sprite RingSprite()
    {
        const int S = 128;
        var t = New(S, S);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 63.5f) / 64f, dy = (y - 63.5f) / 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = (r > 0.72f && r < 0.92f) ? 1f : 0f;
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px); t.Apply();
        return Save("ring", t);
    }

    static Sprite PanelSprite()
    {
        const int S = 128;
        var t = New(S, S);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float rx = Mathf.Max(Mathf.Abs(x - 63.5f) - 40f, 0f);
                float ry = Mathf.Max(Mathf.Abs(y - 63.5f) - 40f, 0f);
                float r = Mathf.Sqrt(rx * rx + ry * ry);
                if (r > 23f) { px[y * S + x] = Color.clear; continue; }
                float a = Mathf.Clamp01((23f - r) / 2f);
                Color c = r > 18f ? new Color(0.72f, 0.52f, 0.24f) : Color.Lerp(new Color(0.10f, 0.07f, 0.16f), new Color(0.05f, 0.03f, 0.10f), (float)y / S);
                px[y * S + x] = new Color(c.r, c.g, c.b, a);
            }
        t.SetPixels(px); t.Apply();
        return Save("panel", t, new Vector4(24, 24, 24, 24));
    }

    static Sprite BackgroundSprite()
    {
        const int W = 512, H = 288;
        var t = New(W, H);
        var px = new Color[W * H];
        Random.InitState(20261127);
        var stars = new Vector2[90];
        for (int i = 0; i < stars.Length; i++) stars[i] = new Vector2(Random.Range(0, W), Random.Range(0, H));
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x - W * 0.5f) / W, dy = (y - H * 0.55f) / H;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = Color.Lerp(new Color(0.09f, 0.05f, 0.16f), new Color(0.17f, 0.08f, 0.24f), Mathf.Clamp01(1f - r * 1.6f));
                c += new Color(0.16f, 0.05f, 0.20f) * Mathf.Clamp01(1f - r * 3.2f) * 0.6f;
                foreach (var s in stars)
                {
                    float d = Vector2.Distance(new Vector2(x, y), s);
                    if (d < 1.6f) c += new Color(0.9f, 0.75f, 1f) * (1f - d / 1.6f) * 0.6f;
                }
                px[y * W + x] = new Color(c.r, c.g, c.b, 1f);
            }
        t.SetPixels(px); t.Apply();
        return Save("bg", t);
    }

    static Sprite EnemySprite()
    {
        const int S = 256;
        var t = New(S, S);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 128f) / 128f, dy = (y - 120f) / 128f;
                Color c = new Color(0.035f, 0.02f, 0.07f, 0f);
                // hood
                float hood = Mathf.Sqrt(dx * dx * 1.15f + dy * dy * 0.95f);
                if (hood < 0.86f) c = Color.Lerp(new Color(0.28f, 0.08f, 0.30f), new Color(0.09f, 0.03f, 0.13f), hood / 0.86f);
                // horns
                if (y > 150 && y < 232)
                {
                    float t0 = (y - 150f) / 82f;
                    float hx = 128f + (x < 128 ? -1 : 1) * (78f - t0 * 46f);
                    if (Mathf.Abs(x - hx) < 11f * (1f - t0) + 2f) c = new Color(0.55f, 0.32f, 0.16f);
                }
                // face
                float face = Mathf.Sqrt(dx * dx * 2.2f + (dy + 0.02f) * (dy + 0.02f) * 2.6f);
                if (face < 0.60f) c = Color.Lerp(new Color(0.68f, 0.52f, 0.48f), new Color(0.30f, 0.16f, 0.20f), face / 0.60f);
                // eyes glow
                foreach (float sx in new[] { -0.20f, 0.20f })
                {
                    float ex = (x - (128f + sx * 128f)) / 128f, ey = (y - 138f) / 128f;
                    float er = Mathf.Sqrt(ex * ex * 9f + ey * ey * 7f);
                    if (er < 1f) c = Color.Lerp(new Color(1.8f, 1.15f, 0.25f), new Color(0.85f, 0.20f, 0.05f), er);
                }
                // mouth
                if (Mathf.Abs(y - 84f) < 5f && Mathf.Abs(dx) < 0.22f) c = new Color(0.16f, 0.03f, 0.06f);
                // rim light
                if (hood > 0.80f && hood < 0.86f) c += new Color(0.35f, 0.12f, 0.30f);
                px[y * S + x] = new Color(Mathf.Min(c.r, 2f), Mathf.Min(c.g, 2f), Mathf.Min(c.b, 2f), hood < 0.86f ? 1f : c.a);
            }
        t.SetPixels(px); t.Apply();
        return Save("enemy", t);
    }

    static Text Txt(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 wh, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = wh;
        var tx = go.AddComponent<Text>();
        tx.font = font;
        tx.fontSize = size;
        tx.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        tx.color = color;
        tx.alignment = anchor;
        tx.text = text;
        tx.raycastTarget = false;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.85f);
        ol.effectDistance = new Vector2(2, -2);
        return tx;
    }

    static Image Img(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 wh, Color color, Image.Type type = Image.Type.Simple)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = wh;
        var im = go.AddComponent<Image>();
        im.sprite = sp;
        im.type = type;
        im.color = color;
        im.raycastTarget = false;
        return im;
    }

    public static void Build()
    {
        // Dynamic OS fonts do not rasterize in batchmode; use the built-in font asset.
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Folder("Assets/OrbPuzzle");
        AssetDatabase.Refresh();

        var colors = new[]
        {
            new Color(0.92f,0.94f,1.00f), new Color(0.30f,0.85f,0.42f), new Color(0.26f,0.60f,0.98f),
            new Color(0.98f,0.30f,0.22f), new Color(0.88f,0.65f,0.28f), new Color(1.00f,0.42f,0.66f)
        };
        var names = new[] { "orb_metal", "orb_wood", "orb_water", "orb_fire", "orb_earth", "orb_heart" };
        var sprites = new Sprite[6];
        for (int i = 0; i < 6; i++) sprites[i] = OrbSprite(names[i], colors[i]);
        var glow = GlowSprite();
        var ring = RingSprite();
        var panel = PanelSprite();
        var bg = BackgroundSprite();
        var enemySprite = EnemySprite();
        AssetDatabase.SaveAssets();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera + URP post
        var camGO = new GameObject("OrbCamera");
        camGO.transform.position = new Vector3(0, 0, -10);
        camGO.transform.rotation = Quaternion.identity;
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.015f, 0.06f);
        cam.fieldOfView = 60f;
        cam.allowHDR = true;
        var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        Folder(ART);
        string ppPath = ART + "/OrbPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ppPath);
        if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, ppPath); }
        profile.components.Clear();
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.85f); bloom.threshold.Override(0.68f); bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(0.85f, 0.92f, 1f));
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.08f); ca.contrast.Override(14f); ca.saturation.Override(12f);
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.48f); vig.smoothness.Override(0.5f);
        vig.color.Override(new Color(0.05f, 0.02f, 0.10f));
        EditorUtility.SetDirty(profile);
        var volGO = new GameObject("OrbPostVolume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = profile;

        // Canvas
        var canvasGO = new GameObject("OrbCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform root = canvasGO.transform;

        Img(root, "Background", bg, Vector2.zero, new Vector2(1300, 740), Color.white);
        Img(root, "BgGlow", glow, new Vector2(0, 40), new Vector2(700, 620), new Color(0.35f, 0.10f, 0.46f, 0.55f));

        // Enemy panel
        var enemyPanel = new GameObject("EnemyPanel");
        enemyPanel.transform.SetParent(root, false);
        var epr = enemyPanel.AddComponent<RectTransform>();
        epr.anchorMin = epr.anchorMax = new Vector2(0.5f, 1f);
        epr.anchoredPosition = new Vector2(0, -78);
        epr.sizeDelta = new Vector2(560, 140);
        Img(enemyPanel.transform, "EnemyFrame", panel, Vector2.zero, new Vector2(560, 140), new Color(0.25f, 0.18f, 0.35f, 0.92f), Image.Type.Sliced);
        Img(enemyPanel.transform, "EnemyGlow", glow, new Vector2(-195, 0), new Vector2(150, 150), new Color(0.65f, 0.18f, 0.55f, 0.8f));
        Img(enemyPanel.transform, "EnemyPortrait", enemySprite, new Vector2(-195, 0), new Vector2(122, 122), Color.white);
        var nameTx = Txt(enemyPanel.transform, "EnemyName", "DARK LORD  Lv.88", 26, new Color(1f, 0.82f, 0.42f), new Vector2(35, 32), new Vector2(300, 40), TextAnchor.MiddleLeft, true);
        Img(enemyPanel.transform, "EnemyHpBg", panel, new Vector2(40, -8), new Vector2(290, 24), new Color(0.1f, 0.08f, 0.12f), Image.Type.Sliced);
        var hpFill = Img(enemyPanel.transform, "EnemyHpFill", null, new Vector2(40, -8), new Vector2(284, 18), new Color(0.90f, 0.20f, 0.24f));
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal; hpFill.fillAmount = 1f;
        var hpTx = Txt(enemyPanel.transform, "EnemyHpText", "2400 / 2400", 16, Color.white, new Vector2(40, -40), new Vector2(290, 24));

        // Board
        var boardGO = new GameObject("Board");
        boardGO.transform.SetParent(root, false);
        var br = boardGO.AddComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(0, -60);
        br.sizeDelta = new Vector2(560, 520);
        Img(boardGO.transform, "BoardGlow", glow, Vector2.zero, new Vector2(620, 580), new Color(0.25f, 0.55f, 0.95f, 0.38f));
        Img(boardGO.transform, "BoardFrame", panel, Vector2.zero, new Vector2(560, 520), new Color(0.16f, 0.12f, 0.26f, 0.96f), Image.Type.Sliced);

        var orbs = new Image[30];
        var syms = new Text[30];
        var halos = new Image[30];
        var rects = new RectTransform[30];
        Color[] symCols = { new Color(0.18f,0.20f,0.28f), Color.white, Color.white, Color.white, Color.white, Color.white };
        for (int r = 0; r < 5; r++)
        {
            for (int c = 0; c < 6; c++)
            {
                int i = r * 6 + c;
                var cell = new GameObject("Orb_" + r + "_" + c);
                cell.transform.SetParent(boardGO.transform, false);
                var crt = cell.AddComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2((c - 2.5f) * 84f, (2 - r) * 84f);
                crt.sizeDelta = new Vector2(78, 78);
                var halo = Img(cell.transform, "Halo", ring, Vector2.zero, new Vector2(112, 112), new Color(1f, 0.88f, 0.35f, 1f));
                halo.gameObject.SetActive(false);
                var orb = Img(cell.transform, "Orb", sprites[0], Vector2.zero, new Vector2(76, 76), Color.white);
                var sym = Txt(cell.transform, "Symbol", "A", 28, Color.white, Vector2.zero, new Vector2(66, 66), TextAnchor.MiddleCenter, true);
                rects[i] = crt; orbs[i] = orb; syms[i] = sym; halos[i] = halo;
            }
        }

        // HUD texts
        var score = Txt(root, "ScoreText", "SCORE  0", 26, new Color(1f, 0.83f, 0.40f), new Vector2(-470, 300), new Vector2(280, 44), TextAnchor.MiddleLeft, true);

        var bannerGO = new GameObject("ComboBanner");
        bannerGO.transform.SetParent(root, false);
        var bannerRT = bannerGO.AddComponent<RectTransform>();
        bannerRT.anchorMin = bannerRT.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRT.anchoredPosition = new Vector2(0, 258);
        bannerRT.sizeDelta = new Vector2(640, 126);
        Img(bannerGO.transform, "BannerBg", panel, Vector2.zero, new Vector2(640, 126), new Color(0.08f, 0.04f, 0.14f, 0.88f), Image.Type.Sliced);
        var combo = Txt(bannerGO.transform, "ComboText", "", 58, new Color(1f, 0.92f, 0.48f), new Vector2(0, 26), new Vector2(600, 76), TextAnchor.MiddleCenter, true);
        var dmg = Txt(bannerGO.transform, "DamageText", "", 32, new Color(0.55f, 0.95f, 1f), new Vector2(0, -32), new Vector2(620, 50), TextAnchor.MiddleCenter, true);
        dmg.gameObject.SetActive(false);
        bannerGO.SetActive(false);
        Txt(root, "Hint", "DRAG ORBS  -  MATCH 3+ IN A LINE", 18, new Color(0.72f, 0.62f, 0.76f), new Vector2(0, -336), new Vector2(620, 34));

        // Player HP bottom-left
        Img(root, "PlayerPanel", panel, new Vector2(-455, -262), new Vector2(250, 76), new Color(0.12f, 0.22f, 0.30f, 0.92f), Image.Type.Sliced);
        Txt(root, "PlayerLabel", "PLAYER HP", 19, new Color(0.6f, 0.9f, 1f), new Vector2(-500, -240), new Vector2(150, 26), TextAnchor.MiddleLeft);
        Img(root, "PlayerHpBg", panel, new Vector2(-455, -276), new Vector2(210, 22), new Color(0.05f, 0.08f, 0.10f), Image.Type.Sliced);
        var pHp = Img(root, "PlayerHpFill", null, new Vector2(-455, -276), new Vector2(204, 18), new Color(0.25f, 0.90f, 0.45f));
        pHp.type = Image.Type.Filled; pHp.fillMethod = Image.FillMethod.Horizontal; pHp.fillAmount = 1f;
        var pHpTx = Txt(root, "PlayerHpText", "100 / 100", 15, Color.white, new Vector2(-455, -298), new Vector2(210, 22));

        // Result panel
        var resultGO = new GameObject("ResultPanel");
        resultGO.transform.SetParent(root, false);
        var rr = resultGO.AddComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
        rr.sizeDelta = new Vector2(560, 190);
        Img(resultGO.transform, "ResultFrame", panel, Vector2.zero, new Vector2(560, 190), new Color(0.18f, 0.12f, 0.28f, 0.97f), Image.Type.Sliced);
        var resultTx = Txt(resultGO.transform, "ResultText", "VICTORY!", 48, new Color(1f, 0.85f, 0.35f), Vector2.zero, new Vector2(520, 120), TextAnchor.MiddleCenter, true);
        resultGO.SetActive(false);

        // Event system
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        // Game controller
        var gm = new GameObject("OrbGame");
        var game = gm.AddComponent<OrbGame>();
        game.boardRect = br;
        game.orbImages = orbs; game.orbSymbols = syms; game.orbHalos = halos; game.orbRects = rects;
        game.orbSprites = sprites; game.orbColors = colors; game.glowSprite = glow;
        game.comboText = combo; game.damageText = dmg; game.comboBanner = bannerGO; game.scoreText = score;
        game.enemyNameText = nameTx; game.enemyHpText = hpTx; game.enemyHpFill = hpFill;
        game.playerHpFill = pHp; game.playerHpText = pHpTx;
        game.resultPanel = resultGO; game.resultText = resultTx;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCENE);
        AssetDatabase.SaveAssets();
        Debug.Log("=== ORB PUZZLE BUILT " + SCENE + " sprites=" + sprites.Length + " ===");
    }
}
#endif
