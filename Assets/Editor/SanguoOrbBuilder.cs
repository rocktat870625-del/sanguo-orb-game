#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 三国转珠战斗：竖屏 720x1280，顶部敌人、中央 6x5 宝石盘、底部武将队伍。
public static class SanguoOrbBuilder
{
    const string ART = "Assets/OrbPuzzle/SanguoArt";
    const string GEMS = "Assets/OrbPuzzle/HistoryArt";
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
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

    static Sprite Sp(string folder, string name)
    {
        string path = folder + "/" + name + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogWarning("SANGUO: missing " + path); return null; }
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            if (name == "sg_panel") imp.spriteBorder = new Vector4(28, 28, 28, 28);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Text Txt(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 wh, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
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
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = wh;
        var im = go.AddComponent<Image>();
        im.sprite = sp; im.type = type; im.color = color; im.raycastTarget = false;
        return im;
    }

    static Button Btn(Transform parent, string name, string label, int size, Color labelColor, Vector2 pos, Vector2 wh, Sprite panel)
    {
        var im = Img(parent, name, panel, pos, wh, new Color(0.32f,0.22f,0.26f,1f), Image.Type.Sliced);
        im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>();
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f,1.10f,1.05f,1f);
        cb.pressedColor = new Color(0.72f,0.68f,0.68f,1f);
        cb.disabledColor = new Color(0.42f,0.40f,0.42f,0.65f);
        b.colors = cb;
        Txt(im.transform, "Label", label, size, labelColor, Vector2.zero, wh - new Vector2(6,2), TextAnchor.MiddleCenter, true);
        return b;
    }

    static Image Pic(Transform parent, string name, string sprite, Vector2 pos, float width, Color color)
    {
        var s = Sp(ART, sprite);
        float h = s != null ? width * s.rect.height / s.rect.width : width * 0.2f;
        return Img(parent, name, s, pos, new Vector2(width, h), color);
    }

    // 连击特效：闪光 + 光环 + 放射线 + 中文大字
    static GameObject BuildComboFx(Transform root, string name, Sprite glow, Sprite ring, Sprite white,
        string txtSprite, Color main, string sub, int rayCount, bool big)
    {
        var fx = new GameObject(name);
        fx.transform.SetParent(root, false);
        var rt = fx.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(720,1280);
        Img(fx.transform, "Flash", null, Vector2.zero, new Vector2(720,1280), new Color(1,1,1,0));
        Img(fx.transform, "Glow", glow, Vector2.zero, new Vector2(big?640:460, big?640:460),
            new Color(main.r,main.g,main.b,0.30f));
        Img(fx.transform, "Ring0", ring, Vector2.zero, new Vector2(big?300:230, big?300:230), main);
        if (big) Img(fx.transform, "Ring1", ring, Vector2.zero, new Vector2(370,370),
            new Color(1f,0.94f,0.62f,0.95f));
        var rays = new GameObject("Rays"); rays.transform.SetParent(fx.transform, false);
        var rrt = rays.AddComponent<RectTransform>();
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f,0.5f); rrt.sizeDelta = Vector2.zero;
        for (int i=0; i<rayCount; i++)
        {
            var ray = Img(rays.transform, "Ray"+i, white, Vector2.zero,
                new Vector2(big?8:6, big?330:240), new Color(main.r,main.g,main.b,0.42f));
            ray.rectTransform.pivot = new Vector2(0.5f, 0f);
            ray.rectTransform.localEulerAngles = new Vector3(0,0, i*360f/rayCount);
        }
        Pic(fx.transform, "Word", txtSprite, new Vector2(0, 38), big?420:340, Color.white);
        Txt(fx.transform, "Sub", sub, big?22:18, main, new Vector2(0,-30), new Vector2(480,36),
            TextAnchor.MiddleCenter, true);
        fx.SetActive(false);
        return fx;
    }

    public static void Build()
    {
        Folder("Assets/OrbPuzzle"); Folder("Assets/Scenes");
        AssetDatabase.Refresh();
        font = AssetDatabase.LoadAssetAtPath<Font>(ART + "/sg_cnfont.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // gem6：立体球面 + 白色高光（无灰点），六色按色相环拉开，符号高对比浮雕，泛光下依然分明。
        // 火=烈红(火焰) 水=宝蓝(水滴) 木=翠绿(叶片) 金=亮黄(太阳) 土=蓝紫(山峰) 心=玫红(心形)
        var gemNames = new[] { "gem6_fire", "gem6_water", "gem6_wood", "gem6_light", "gem6_dark", "gem6_heart" };
        var gemSprites = new Sprite[6];
        for (int i = 0; i < 6; i++) gemSprites[i] = Sp(GEMS, gemNames[i]);
        var colors = new[]
        {
            new Color(1.00f,0.12f,0.07f), new Color(0.04f,0.42f,1.00f), new Color(0.03f,0.82f,0.28f),
            new Color(1.00f,0.76f,0.02f), new Color(0.52f,0.16f,0.92f), new Color(1.00f,0.64f,0.78f)
        };
        var bg = Sp(ART, "sg_bg");
        var panel = Sp(ART, "sg_panel");
        var glow = Sp(GEMS, "glow");
        var ring = Sp(GEMS, "ring");
        var boardBg = Sp(GEMS, "board_bg");
        var white = Sp(ART, "sg_white");
        var enemySprite = Sp(ART, "fb_lvbu");
        var genNames = new[] { "fb_zhaoyun", "fb_guanyu", "fb_zhangfei", "fb_huangzhong", "fb_machao" };
        var genSprites = new Sprite[5];
        for (int i = 0; i < 5; i++) genSprites[i] = Sp(ART, genNames[i]);
        // 敌将立绘：直接按 SanguoStages.ARTS 顺序加载（小兵 / 副将 / 主帅共 40 位）
        var bossSprites = new Sprite[SanguoStages.ARTS.Length];
        for (int i = 0; i < SanguoStages.ARTS.Length; i++) bossSprites[i] = Sp(ART, SanguoStages.ARTS[i]);
        AssetDatabase.SaveAssets();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("SanguoCamera");
        camGO.transform.position = new Vector3(0,0,-10); camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f,0.08f,0.10f);
        cam.fieldOfView = 60f; cam.allowHDR = true;
        var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        string ppPath = ART + "/SanguoPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ppPath);
        if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, ppPath); }
        profile.components.Clear();
        // 泛光收细收弱，避免把珠子/立绘的颜色洗灰发蒙
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.16f); bloom.threshold.Override(1.25f); bloom.scatter.Override(0.40f);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.12f); ca.contrast.Override(16f); ca.saturation.Override(18f);
        ca.colorFilter.Override(new Color(1f, 0.99f, 0.96f));
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.20f); vig.smoothness.Override(0.70f);
        vig.color.Override(new Color(0.12f,0.08f,0.08f));
        EditorUtility.SetDirty(profile);
        var volGO = new GameObject("SanguoPostVolume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = profile;

        var canvasGO = new GameObject("SanguoCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam; canvas.planeDistance = 1f;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform root = canvasGO.transform;

        // 背景
        Img(root, "Background", bg, Vector2.zero, new Vector2(720, 1280), Color.white);
        Img(root, "DarkOverlay", null, Vector2.zero, new Vector2(720, 1280), new Color(0.06f,0.04f,0.08f,0.18f));

        // 顶部标题：战斗 HUD 上移后功能区已占顶部，标题收起避免同 HUD 重叠（关卡名在 HUD 内有显示）
        var titlePlate = Img(root, "TitlePlate", panel, new Vector2(0, 596), new Vector2(420, 62), new Color(0.26f,0.18f,0.20f,0.92f), Image.Type.Sliced);
        var titleImg = Pic(root, "Title", "sg_txt_title", new Vector2(0, 600), 250, Color.white);
        titlePlate.gameObject.SetActive(false);
        titleImg.gameObject.SetActive(false);
        // 战斗内功能按钮：放敌人区两侧空白，创建后统一提到最上层（见文件末尾 SetSiblingIndex），
        // 否则会被后来创建的 HUD/敌人面板盖住，揿落冇反应。
        var shopBtn = Btn(root, "ShopButton", "商店", 17, new Color(1f,0.92f,0.72f), new Vector2(258, 470), new Vector2(96,36), panel);
        var dungeonBtn = Btn(root, "DungeonButton", "五行副本", 15, new Color(1f,0.94f,0.66f), new Vector2(258, 436), new Vector2(120,34), panel);
        var exitDungeonBtn = Btn(root, "ExitDungeonButton", "返回主线", 15, new Color(1f,0.86f,0.70f), new Vector2(258, 436), new Vector2(120,34), panel);
        exitDungeonBtn.gameObject.SetActive(false);
        var dungeonCount = Txt(root, "DungeonCountText", "副本 今余 5/5", 14, new Color(1f,0.94f,0.72f),
            new Vector2(300, 556), new Vector2(140,24), TextAnchor.MiddleCenter, true);

        // HUD：三行，上行关卡进度，中行回合/限时/主将，下行等级/经验条（再整体上移 20，畀敌将区更多空间）
        Img(root, "HudPlate", panel, new Vector2(0, 590), new Vector2(700, 96), new Color(0.20f,0.16f,0.20f,0.90f), Image.Type.Sliced);
        var stageInfo = Txt(root, "StageInfoText", "官渡之战 · 第 1/30 关 · 第 1/7 局", 16, new Color(1f,0.92f,0.70f), new Vector2(0, 618), new Vector2(660,26), TextAnchor.MiddleCenter, true);
        var round = Txt(root, "RoundText", "回合 1", 18, new Color(1f,0.88f,0.62f), new Vector2(-250, 590), new Vector2(160,30), TextAnchor.MiddleLeft, true);
        var timer = Txt(root, "TimerText", "限时 5.0秒", 18, new Color(1f,0.72f,0.58f), new Vector2(-60, 590), new Vector2(180,30), TextAnchor.MiddleCenter, true);
        var skill = Txt(root, "SkillText", "主将 0%", 16, new Color(0.82f,0.92f,1f), new Vector2(160, 590), new Vector2(210,30), TextAnchor.MiddleCenter, true);
        Img(root, "XpBarBg", panel, new Vector2(0, 552), new Vector2(660, 16), new Color(0.10f,0.08f,0.10f,1f), Image.Type.Sliced);
        var xpBar = Img(root, "XpBarFill", white, new Vector2(0, 552), new Vector2(652, 9), new Color(0.98f,0.78f,0.34f));
        xpBar.type = Image.Type.Filled; xpBar.fillMethod = Image.FillMethod.Horizontal; xpBar.fillAmount = 0f;
        var levelTx = Txt(root, "LevelText", "Lv.1   经验 0 / 140   气血上限 2400", 14,
            new Color(1f,0.94f,0.72f), new Vector2(0, 570), new Vector2(640,20), TextAnchor.MiddleCenter, true);

        // 敌人区：再向上扩展，立绘可以更大
        var enemyPlate = Img(root, "EnemyPlate", panel, new Vector2(0, 375), new Vector2(690, 340), new Color(0.44f,0.40f,0.48f,0.94f), Image.Type.Sliced);
        // 明亮内层：panel 贴图本身太深色，叠一层浅色纯色底先唔会阴沉
        var enemyBright = Img(root, "EnemyBright", null, new Vector2(0, 375), new Vector2(660, 310), new Color(0.86f,0.84f,0.88f,0.92f));
        // Boss 攻击起手气场：斜后方红色光晕，只在 BOSS 局显示
        var enemyAura = Img(root, "EnemyAura", glow, new Vector2(34f, 374f), new Vector2(300f, 300f), new Color(1f,0.28f,0.18f,0.75f));
        enemyAura.gameObject.SetActive(false);
        var stageName = Txt(root, "StageNameText", "虎牢关", 21, new Color(1f,0.90f,0.66f), new Vector2(-190, 524), new Vector2(230,32), TextAnchor.MiddleLeft, true);
        var bossBadge = Img(root, "BossBadge", panel, new Vector2(232, 524), new Vector2(180,30), new Color(0.78f,0.18f,0.20f,0.96f), Image.Type.Sliced);
        var bossBadgeTx = Txt(bossBadge.transform, "BossBadgeText", "主帅", 14, Color.white, Vector2.zero, new Vector2(176,26), TextAnchor.MiddleCenter, true);
        bossBadge.gameObject.SetActive(false);
        // 厚度阴影：同一张立绘染深灰、略放大并向斜后偏移，衬出人物「向前凸出」的立体感
        var enemyShadow = Img(root, "EnemyShadow", enemySprite, new Vector2(7f, -6f), new Vector2(178, 262), new Color(0.16f,0.13f,0.16f,0.55f));
        var enemyPortrait = Img(root, "EnemyPortrait", enemySprite, new Vector2(0, 380), new Vector2(168, 250), Color.white);
        var enemyFlash = Img(root, "EnemyFlash", enemySprite, new Vector2(0, 382), new Vector2(168, 254), new Color(1,1,1,0));
        // 左右两侧空白区旁述：克制关系一眼睇晒（主线/副本都显示，内容由脚本按当前敌将属性填入）
        var enemyCounterTx = Txt(root, "EnemyCounterText", "克制：用金将", 18, new Color(1f,0.86f,0.40f), new Vector2(-252, 350), new Vector2(210,30), TextAnchor.MiddleCenter, true);
        var enemyBeatTx = Txt(root, "EnemyBeatText", "佢克：木色珠", 18, new Color(0.62f,0.92f,0.66f), new Vector2(252, 350), new Vector2(210,30), TextAnchor.MiddleCenter, true);
        var enemyAtkTx = Txt(root, "EnemyAtk", "攻击 260", 16, new Color(0.92f,0.82f,0.72f), new Vector2(-255, 402), new Vector2(170,26), TextAnchor.MiddleCenter, true);
        var ecnt = Txt(root, "EnemyCountText", "3 回合后攻击", 18, new Color(1f,0.74f,0.58f), new Vector2(255, 402), new Vector2(180,30), TextAnchor.MiddleCenter, true);
        var enemyName = Txt(root, "EnemyNameText", "颜良", 22, new Color(1f,0.88f,0.72f), new Vector2(0, 265), new Vector2(300,32), TextAnchor.MiddleCenter, true);
        Img(root, "EnemyHpBg", panel, new Vector2(0, 242), new Vector2(520, 26), new Color(0.10f,0.08f,0.10f,1f), Image.Type.Sliced);
        var ehp = Img(root, "EnemyHpFill", white, new Vector2(0, 242), new Vector2(512, 20), new Color(0.86f,0.20f,0.20f));
        ehp.type = Image.Type.Filled; ehp.fillMethod = Image.FillMethod.Horizontal; ehp.fillAmount = 1f;
        var ehpTx = Txt(root, "EnemyHpText", "3200 / 3200", 17, Color.white, new Vector2(0, 212), new Vector2(300,26), TextAnchor.MiddleCenter, true);
        var enemyElemTx = Txt(root, "EnemyElemText", "", 16, new Color(0.98f,0.86f,0.50f), new Vector2(0, 184), new Vector2(620,26), TextAnchor.MiddleCenter, true);
        enemyElemTx.gameObject.SetActive(false);

        // 武将队伍（画面最下方）：全身公仔并排、无框；上方一条大血条 + 属性色小宝石
        Pic(root, "TeamLabel", "sg_txt_team", new Vector2(0, -348), 130, Color.white);
        Img(root, "TeamBigHpBg", panel, new Vector2(0, -374), new Vector2(630, 34), new Color(0.10f,0.08f,0.10f,1f), Image.Type.Sliced);
        var teamBigHp = Img(root, "TeamBigHpFill", white, new Vector2(0, -374), new Vector2(622, 26), new Color(0.36f,0.82f,0.42f));
        teamBigHp.type = Image.Type.Filled; teamBigHp.fillMethod = Image.FillMethod.Horizontal; teamBigHp.fillAmount = 1f;
        Img(root, "TeamHpNumBg", panel, new Vector2(0, -374), new Vector2(190, 26), new Color(0.08f,0.10f,0.09f,0.82f), Image.Type.Sliced);
        var teamPortraits = new Image[5];
        var teamPortraitRects = new RectTransform[5];
        var teamDmgTexts = new Text[5];
        var teamBasePos = new Vector2[5];
        int[] teamElem = { 3, 2, 0, 1, 4 }; // 赵云光 关羽木 张飞火 诸葛亮水 马超暗
        Img(root, "TeamPlate", panel, new Vector2(0, -470), new Vector2(700, 152), new Color(0.20f,0.16f,0.19f,0.80f), Image.Type.Sliced);
        for (int i=0; i<5; i++)
        {
            float x = (i-2f)*132f;
            Color ec = colors[teamElem[i]];
            teamPortraits[i] = Img(root, "GenPortrait"+i, genSprites[i], new Vector2(x, -452), new Vector2(124, 176), Color.white);
            teamPortraitRects[i] = teamPortraits[i].rectTransform;
            teamBasePos[i] = new Vector2(x, -452);
            // 威武金边：立绘背后一层暖金光晕，令公仔从深色队伍板中突出来
            var genAura = Img(root, "GenAura"+i, glow, new Vector2(x, -452), new Vector2(150, 190), new Color(1f,0.82f,0.42f,0.45f));
            genAura.transform.SetSiblingIndex(teamPortraits[i].transform.GetSiblingIndex());
            Img(root, "GenElemIcon"+i, gemSprites[teamElem[i]], new Vector2(x-46, -396), new Vector2(30, 30), Color.white);
            var heroNames = new[] { "赵云", "关羽", "张飞", "黄忠", "马超" };
            Txt(root, "GenName"+i, heroNames[i], 18, new Color(1f,0.94f,0.80f), new Vector2(x, -537), new Vector2(84,26), TextAnchor.MiddleCenter, true);
            teamDmgTexts[i] = Txt(root, "TeamDmg"+i, "", 28, ec, new Vector2(x, -400), new Vector2(110,40), TextAnchor.MiddleCenter, true);
            teamDmgTexts[i].gameObject.SetActive(false);
        }
        var teamHp = Txt(root, "TeamHpText", "2400 / 2400", 18, new Color(1f,0.94f,0.72f), new Vector2(0, -374), new Vector2(190,28), TextAnchor.MiddleCenter, true);

        // 棋盘（画面中央）
        var boardGO = new GameObject("Board");
        boardGO.transform.SetParent(root, false);
        var br = boardGO.AddComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f,0.5f);
        br.anchoredPosition = new Vector2(0, -70);
        br.sizeDelta = new Vector2(620, 516);
        Img(boardGO.transform, "BoardFrame", panel, Vector2.zero, new Vector2(620, 516), new Color(0.38f,0.30f,0.26f,1f), Image.Type.Sliced);
        Img(boardGO.transform, "BoardInner", boardBg, Vector2.zero, new Vector2(588, 484), Color.white);
        // 全盘透明拖拽接管层：必须 raycastTarget=true，否则 EventSystem 无法命中棋盘，
        // SanguoOrbGame 的 OnBeginDrag/OnDrag/OnEndDrag 不会触发（按钮走另一套 onClick 所以正常）。
        // 放在珠子之后创建会盖住珠子，故放到最前（先创建）保证在珠子下层但仍可被射线命中。
        var dragCatcher = Img(boardGO.transform, "DragCatcher", null, Vector2.zero, new Vector2(588, 484), new Color(1f,1f,1f,0f));
        dragCatcher.raycastTarget = true;

        var orbs = new Image[30]; var rects = new RectTransform[30]; var halos = new Image[30];
        for (int r=0; r<5; r++) for (int c=0; c<6; c++)
        {
            int i = r*6+c;
            var cell = new GameObject("Orb_"+r+"_"+c);
            cell.transform.SetParent(boardGO.transform, false);
            var crt = cell.AddComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f,0.5f);
            crt.anchoredPosition = new Vector2((c-2.5f)*96f, (2-r)*96f);
            crt.sizeDelta = new Vector2(100,100);
            var halo = Img(cell.transform, "Halo", ring, Vector2.zero, new Vector2(118,118), new Color(1f,0.90f,0.46f,1f));
            halo.gameObject.SetActive(false);
            var orb = Img(cell.transform, "Orb", gemSprites[(r*2+c)%6], Vector2.zero, new Vector2(100,100), Color.white);
            rects[i]=crt; orbs[i]=orb; halos[i]=halo;
        }

        // Combo 横幅
        var banner = new GameObject("ComboBanner");
        banner.transform.SetParent(root, false);
        var bRT = banner.AddComponent<RectTransform>();
        bRT.anchorMin = bRT.anchorMax = new Vector2(0.5f,0.5f);
        bRT.anchoredPosition = new Vector2(0, -42);
        bRT.sizeDelta = new Vector2(520, 160);
        Img(banner.transform, "BannerBg", panel, Vector2.zero, new Vector2(520,140), new Color(0.16f,0.10f,0.14f,0.94f), Image.Type.Sliced);
        var combo = Txt(banner.transform, "ComboText", "", 48, new Color(1f,0.90f,0.56f), new Vector2(0,30), new Vector2(490,66), TextAnchor.MiddleCenter, true);
        var eff = Txt(banner.transform, "EffectText", "", 22, new Color(0.90f,0.96f,0.84f), new Vector2(0,-30), new Vector2(490,40), TextAnchor.MiddleCenter, true);
        banner.SetActive(false);

        // 连击特效（连锁第 3 层 / 第 5 层触发）
        var combo3Fx = BuildComboFx(root, "Combo3Fx", glow, ring, white, "sg_txt_combo3",
            new Color(1f,0.84f,0.36f), "三重连锁", 12, false);
        var combo5Fx = BuildComboFx(root, "Combo5Fx", glow, ring, white, "sg_txt_combo5",
            new Color(1f,0.44f,0.28f), "五重连锁", 16, true);

        var dmg = Txt(root, "DamageText", "", 34, new Color(1f,0.86f,0.64f), new Vector2(0, 169), new Vector2(560,52), TextAnchor.MiddleCenter, true);
        dmg.gameObject.SetActive(false);

        Pic(root, "ElementHint", "sg_txt_elemhint", new Vector2(0, -566), 430, new Color(1f,0.88f,0.62f,1f));
        Pic(root, "HintText", "sg_txt_hint", new Vector2(0, -598), 380, new Color(0.92f,0.84f,0.68f,1f));

        // 结果弹窗
        var result = new GameObject("ResultPanel");
        result.transform.SetParent(root, false);
        var rRT = result.AddComponent<RectTransform>();
        rRT.anchorMin = rRT.anchorMax = new Vector2(0.5f,0.5f);
        rRT.sizeDelta = new Vector2(600, 394);
        Img(result.transform, "ResBg", panel, Vector2.zero, new Vector2(600,394), new Color(0.20f,0.14f,0.16f,1f), Image.Type.Sliced);
        Img(result.transform, "ResDark", null, Vector2.zero, new Vector2(580,374), new Color(0.10f,0.07f,0.09f,0.86f));
        var winPic = Pic(result.transform, "WinImage", "sg_txt_win", new Vector2(0, 112), 230, Color.white);
        var losePic = Pic(result.transform, "LoseImage", "sg_txt_lose", new Vector2(0, 112), 230, Color.white);
        losePic.gameObject.SetActive(false);
        var rTitle = Txt(result.transform, "ResultTitle", "战斗胜利", 20, new Color(0.98f,0.80f,0.54f), new Vector2(0, 62), new Vector2(420,32), TextAnchor.MiddleCenter, true);
        var rDesc = Txt(result.transform, "ResultDesc", "", 18, new Color(0.95f,0.90f,0.80f), new Vector2(0, -14), new Vector2(540,152), TextAnchor.MiddleCenter, true);
        Txt(result.transform, "NextHint", "[ 点击继续 ]", 22, new Color(0.98f,0.74f,0.46f), new Vector2(0,-162), new Vector2(260,44), TextAnchor.MiddleCenter, true);
        result.SetActive(false);

        // ===== 主画面：出征 / 副本 / 商店 三个入口 =====
        var menuRoot = new GameObject("MainMenuPanel");
        menuRoot.transform.SetParent(root, false);
        var menuRT = menuRoot.AddComponent<RectTransform>();
        menuRT.anchorMin = menuRT.anchorMax = new Vector2(0.5f,0.5f);
        menuRT.sizeDelta = new Vector2(720,1280);
        Img(menuRoot.transform, "MenuShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.05f,0.03f,0.06f,0.97f)).raycastTarget = true;
        Img(menuRoot.transform, "MenuFrame", panel, Vector2.zero, new Vector2(700,1260), new Color(0.18f,0.12f,0.16f,0.55f), Image.Type.Sliced);
        Pic(menuRoot.transform, "MenuTitle", "sg_txt_title", new Vector2(0, 452), 340, Color.white);
        Txt(menuRoot.transform, "MenuSubtitle", "群 英 出 征", 24, new Color(1f,0.86f,0.60f), new Vector2(0, 360), new Vector2(420,44), TextAnchor.MiddleCenter, true);
        // 主画面三位武将剪影做装饰
        for (int i=0; i<3; i++)
        {
            float x = (i-1f)*190f;
            Pic(menuRoot.transform, "MenuHero"+i, genNames[i], new Vector2(x, 150), 150, new Color(1f,1f,1f,0.92f));
        }
        var menuInfo = Txt(menuRoot.transform, "MenuInfoText", "", 16, new Color(0.92f,0.86f,0.74f),
            new Vector2(0, 6), new Vector2(680,40), TextAnchor.MiddleCenter, true);
        var btnExpedition = Btn(menuRoot.transform, "BtnExpedition", "出 征", 32, new Color(1f,0.94f,0.72f), new Vector2(0, -110), new Vector2(360,96), panel);
        var btnDungeonMenu = Btn(menuRoot.transform, "BtnDungeonMenu", "五行副本", 28, new Color(1f,0.92f,0.66f), new Vector2(0, -230), new Vector2(360,96), panel);
        var btnShopMenu = Btn(menuRoot.transform, "BtnShopMenu", "商 店", 28, new Color(1f,0.92f,0.66f), new Vector2(0, -350), new Vector2(360,96), panel);
        Txt(menuRoot.transform, "MenuHint", "通关积累将魂 · 打 Boss 掉落武将卡 · 充值换金币抽卡", 14,
            new Color(0.80f,0.74f,0.66f), new Vector2(0, -470), new Vector2(680,32), TextAnchor.MiddleCenter, true);

        // ===== 副本五行选择：自己拣金木水火土 =====
        var elemRoot = new GameObject("ElementSelectPanel");
        elemRoot.transform.SetParent(root, false);
        var elemRT = elemRoot.AddComponent<RectTransform>();
        elemRT.anchorMin = elemRT.anchorMax = new Vector2(0.5f,0.5f);
        elemRT.sizeDelta = new Vector2(720,1280);
        Img(elemRoot.transform, "ElemShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.05f,0.03f,0.06f,0.97f)).raycastTarget = true;
        Img(elemRoot.transform, "ElemFrame", panel, Vector2.zero, new Vector2(700,1260), new Color(0.18f,0.12f,0.16f,0.55f), Image.Type.Sliced);
        Txt(elemRoot.transform, "ElemTitle", "五 行 副 本", 32, new Color(1f,0.90f,0.62f), new Vector2(0, 470), new Vector2(560,56), TextAnchor.MiddleCenter, true);
        Txt(elemRoot.transform, "ElemSub", "拣一种属性挑战 · 克制属性武将先可以伤到守将", 15,
            new Color(0.90f,0.82f,0.70f), new Vector2(0, 416), new Vector2(680,36), TextAnchor.MiddleCenter, true);
        // 金木水火土 五个按钮竖排，按钮颜色对应属性色
        var elemButtons = new Button[5];
        string[] elemHint = { "金 · 火将可破", "木 · 金将可破", "水 · 土将可破", "火 · 水将可破", "土 · 木将可破" };
        for (int i = 0; i < 5; i++)
        {
            var eb = Btn(elemRoot.transform, "ElemBtn"+i, SanguoElements.ELEMENTS[i] + " 行    " + elemHint[i], 20,
                new Color(1f,1f,1f,1f), new Vector2(0, 300 - i*118), new Vector2(520,96), panel);
            var eim = eb.GetComponent<Image>();
            if (eim != null) eim.color = Color.Lerp(new Color(0.30f,0.22f,0.26f,1f), SanguoElements.COLORS[i], 0.55f);
            elemButtons[i] = eb;
        }
        var btnBackElems = Btn(elemRoot.transform, "BtnBackFromElements", "返 回", 22, new Color(1f,0.92f,0.72f),
            new Vector2(0, -480), new Vector2(300,80), panel);
        elemRoot.SetActive(false);

        // ===== 关卡选择：30 关网格（6 列 x 5 行），完成打勾 =====
        var stageRoot = new GameObject("StageSelectPanel");
        stageRoot.transform.SetParent(root, false);
        var stageRT = stageRoot.AddComponent<RectTransform>();
        stageRT.anchorMin = stageRT.anchorMax = new Vector2(0.5f,0.5f);
        stageRT.sizeDelta = new Vector2(720,1280);
        Img(stageRoot.transform, "SelectShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.05f,0.03f,0.06f,0.97f)).raycastTarget = true;
        Img(stageRoot.transform, "SelectFrame", panel, Vector2.zero, new Vector2(700,1260), new Color(0.18f,0.12f,0.16f,0.55f), Image.Type.Sliced);
        Txt(stageRoot.transform, "SelectTitle", "出 征 · 选 择 关 卡", 30, new Color(1f,0.88f,0.60f), new Vector2(0, 540), new Vector2(560,52), TextAnchor.MiddleCenter, true);
        Txt(stageRoot.transform, "SelectSub", "官渡之战 1-10  ·  赤壁之战 11-20  ·  夷陵之战 21-30", 15,
            new Color(0.86f,0.78f,0.68f), new Vector2(0, 496), new Vector2(680,32), TextAnchor.MiddleCenter, true);
        var stageButtons = new Button[SanguoStages.STAGES];
        var stageLabels = new Text[SanguoStages.STAGES];
        for (int i = 0; i < SanguoStages.STAGES; i++)
        {
            int col = i % 6, row = i / 6;
            float x = (col - 2.5f) * 112f;
            float y = 386f - row * 176f;
            stageButtons[i] = Btn(stageRoot.transform, "StageBtn"+i, "", 16, new Color(1f,0.92f,0.72f), new Vector2(x,y), new Vector2(104,150), panel);
            stageLabels[i] = stageButtons[i].GetComponentInChildren<Text>();
            if (stageLabels[i] != null) stageLabels[i].text = "";
        }
        var btnBackMenu = Btn(stageRoot.transform, "BtnBackMenu", "返回主画面", 20, new Color(1f,0.90f,0.70f), new Vector2(0, -560), new Vector2(260,64), panel);
        stageRoot.SetActive(false);

        // 战斗中返回主画面按钮：放敌人区左侧空白，同右侧「商店」对称，随时可退出
        var btnHome = Btn(root, "BtnHome", "主界面", 15, new Color(1f,0.90f,0.70f), new Vector2(-258, 470), new Vector2(108,36), panel);
        btnHome.gameObject.SetActive(false);

        // ===== 武将卡牌商店（将魂抽卡 + 同名卡合成） =====
        var shopRoot = new GameObject("CardShopPanel");
        shopRoot.transform.SetParent(root, false);
        var shopRT = shopRoot.AddComponent<RectTransform>();
        shopRT.anchorMin = shopRT.anchorMax = new Vector2(0.5f,0.5f);
        shopRT.sizeDelta = new Vector2(720,1280);
        Img(shopRoot.transform, "ShopShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.04f,0.03f,0.05f,0.95f));
        Img(shopRoot.transform, "ShopPlate", panel, Vector2.zero, new Vector2(694,1214), new Color(0.20f,0.15f,0.18f,1f), Image.Type.Sliced);
        Txt(shopRoot.transform, "ShopTitle", "武将卡牌 · 商店", 30, new Color(1f,0.88f,0.60f), new Vector2(0,556), new Vector2(520,48), TextAnchor.MiddleCenter, true);
        var soulTx = Txt(shopRoot.transform, "SoulText", "将魂  0", 19, new Color(0.72f,0.92f,1f), new Vector2(-232,508), new Vector2(190,36), TextAnchor.MiddleLeft, true);
        var coinTx = Txt(shopRoot.transform, "CoinText", "金币  0", 19, new Color(1f,0.86f,0.52f), new Vector2(-30,508), new Vector2(160,36), TextAnchor.MiddleLeft, true);
        var btnRecharge = Btn(shopRoot.transform, "BtnRecharge", "充值", 16, new Color(1f,0.90f,0.62f), new Vector2(128,508), new Vector2(110,40), panel);
        var btnExchange = Btn(shopRoot.transform, "BtnExchange", "100金币兑将魂", 14, new Color(0.92f,0.96f,0.78f), new Vector2(268,508), new Vector2(150,40), panel);
        var tipTx = Txt(shopRoot.transform, "ShopTip", "", 16, new Color(1f,0.84f,0.62f), new Vector2(0,466), new Vector2(640,32), TextAnchor.MiddleCenter, true);
        var draw1 = Btn(shopRoot.transform, "Draw1", "单抽 100", 19, new Color(1f,0.94f,0.76f), new Vector2(-170,414), new Vector2(252,62), panel);
        var draw10 = Btn(shopRoot.transform, "Draw10", "十连 1000 · 送2", 18, new Color(1f,0.94f,0.76f), new Vector2(170,414), new Vector2(252,62), panel);
        var btnPrev = Btn(shopRoot.transform, "PagePrev", "上一页", 16, new Color(1f,0.92f,0.72f),
            new Vector2(-278,370), new Vector2(106,40), panel);
        var pageTx = Txt(shopRoot.transform, "PageText", "第 1 / 7 页", 17, new Color(1f,0.88f,0.62f),
            new Vector2(0,370), new Vector2(150,34), TextAnchor.MiddleCenter, true);
        var btnNext = Btn(shopRoot.transform, "PageNext", "下一页", 16, new Color(1f,0.92f,0.72f),
            new Vector2(278,370), new Vector2(106,40), panel);

        var allSprites = new Sprite[SanguoCards.CARD_COUNT];
        for (int i = 0; i < SanguoCards.CARD_COUNT; i++) allSprites[i] = Sp(ART, SanguoCards.ARTS[i]);
        int slots = SanguoCardShop.PAGE_SIZE;
        var cardCell = new GameObject[slots];
        var cardName = new Text[slots];
        var cardInfo = new Text[slots];
        var cardCount = new Text[slots];
        var cardArt = new Image[slots];
        var fuseBtn = new Button[slots];
        var sellBtn = new Button[slots];
        float[] rowY = { 250, 28, -194, -416 };
        for (int i = 0; i < slots; i++)
        {
            float cx = (i % 2 == 0) ? -166f : 166f;
            float cy = rowY[i / 2];
            cardCell[i] = Img(shopRoot.transform, "CardCell"+i, panel, new Vector2(cx,cy), new Vector2(320,206),
                new Color(0.29f,0.23f,0.27f,1f), Image.Type.Sliced).gameObject;
            var cs = allSprites[i];
            float aw = cs != null ? 166f * cs.rect.width / cs.rect.height : 84f;
            if (aw > 104f) aw = 104f;
            cardArt[i] = Img(shopRoot.transform, "CardArt"+i, cs, new Vector2(cx-100, cy+10), new Vector2(aw,166), Color.white);
            cardName[i] = Txt(shopRoot.transform, "CardName"+i, "", 16, new Color(1f,0.92f,0.72f),
                new Vector2(cx+60, cy+70), new Vector2(184,30), TextAnchor.MiddleLeft, true);
            cardInfo[i] = Txt(shopRoot.transform, "CardInfo"+i, "", 17, new Color(0.98f,0.78f,0.52f),
                new Vector2(cx+60, cy+34), new Vector2(184,28), TextAnchor.MiddleLeft, true);
            cardCount[i] = Txt(shopRoot.transform, "CardCount"+i, "", 14, new Color(0.86f,0.84f,0.82f),
                new Vector2(cx+60, cy+4), new Vector2(184,26), TextAnchor.MiddleLeft, true);
            fuseBtn[i] = Btn(shopRoot.transform, "Fuse"+i, "合成", 15, new Color(1f,0.90f,0.68f),
                new Vector2(cx+16, cy-58), new Vector2(100,42), panel);
            sellBtn[i] = Btn(shopRoot.transform, "Sell"+i, "卖", 15, new Color(0.82f,0.96f,0.80f),
                new Vector2(cx+114, cy-58), new Vector2(84,42), panel);
        }
        Txt(shopRoot.transform, "FuseRule", "合成：升2级需1张 · 升3级需2张 · 升4级需3张（无上限）｜卖卡：按知名度×等级定价", 13,
            new Color(0.86f,0.80f,0.72f), new Vector2(0,-534), new Vector2(672,26), TextAnchor.MiddleCenter, true);
        var shopClose = Btn(shopRoot.transform, "ShopClose", "关闭商店", 20, new Color(1f,0.92f,0.74f),
            new Vector2(0,-578), new Vector2(220,58), panel);
        shopRoot.SetActive(false);

        // ===== Boss 掉落特效卡面：任意武将立绘＋稀有度光效，点击收下 =====
        var fx = new GameObject("DropCardFx");
        fx.transform.SetParent(root, false);
        var fxRT = fx.AddComponent<RectTransform>();
        fxRT.anchorMin = fxRT.anchorMax = new Vector2(0.5f,0.5f);
        fxRT.sizeDelta = new Vector2(720,1280);
        Img(fx.transform, "FxShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.03f,0.02f,0.04f,0.93f));
        var fxGlow = Img(fx.transform, "FxGlow", glow, new Vector2(0,40), new Vector2(860,860), new Color(1f,0.82f,0.32f,0.80f));
        for (int i = 0; i < 12; i++)
        {
            var ray = Img(fx.transform, "FxRay"+i, white, new Vector2(0,40), new Vector2(14,560), new Color(1f,0.86f,0.52f,0.52f));
            ray.rectTransform.pivot = new Vector2(0.5f,0f);
            ray.rectTransform.localEulerAngles = new Vector3(0,0,i*30f);
        }
        Img(fx.transform, "FxHeadBg", panel, new Vector2(0,536), new Vector2(440,64), new Color(0.18f,0.12f,0.14f,0.96f), Image.Type.Sliced);
        Txt(fx.transform, "FxHead", "武将卡牌入手", 32, new Color(1f,0.88f,0.56f), new Vector2(0,536), new Vector2(520,52), TextAnchor.MiddleCenter, true);
        Img(fx.transform, "FxCardBg", panel, new Vector2(0,60), new Vector2(420,660), new Color(0.32f,0.24f,0.18f,1f), Image.Type.Sliced);
        Img(fx.transform, "FxCardInner", panel, new Vector2(0,60), new Vector2(398,638), new Color(0.11f,0.09f,0.13f,1f), Image.Type.Sliced);
        var fxArt = Img(fx.transform, "FxCardArt", allSprites[0], new Vector2(0,130), new Vector2(200,420), Color.white);
        var fxName = Txt(fx.transform, "FxName", "", 38, new Color(1f,0.82f,0.32f), new Vector2(0,-128), new Vector2(380,56), TextAnchor.MiddleCenter, true);
        var fxRarity = Txt(fx.transform, "FxRarity", "", 18, new Color(1f,0.92f,0.72f), new Vector2(0,-178), new Vector2(380,34), TextAnchor.MiddleCenter, true);
        var fxRole = Txt(fx.transform, "FxRole", "", 17, new Color(0.86f,0.84f,0.82f), new Vector2(0,-216), new Vector2(380,32), TextAnchor.MiddleCenter, true);
        var fxBonus = Txt(fx.transform, "FxBonus", "", 17, new Color(0.98f,0.78f,0.52f), new Vector2(0,-238), new Vector2(380,32), TextAnchor.MiddleCenter, true);
        Txt(fx.transform, "FxHint", "[ 点击收下 ]", 21, new Color(1f,0.76f,0.48f), new Vector2(0,-440), new Vector2(300,44), TextAnchor.MiddleCenter, true);
        fx.SetActive(false);

        // ===== 充值面板：微信 / 支付宝 买金币（演示版模拟到账） =====
        var rechargeRoot = new GameObject("RechargePanel");
        rechargeRoot.transform.SetParent(root, false);
        var rcRT = rechargeRoot.AddComponent<RectTransform>();
        rcRT.anchorMin = rcRT.anchorMax = new Vector2(0.5f,0.5f);
        rcRT.sizeDelta = new Vector2(720,1280);
        Img(rechargeRoot.transform, "RechargeShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.03f,0.02f,0.04f,0.96f)).raycastTarget = true;
        Img(rechargeRoot.transform, "RechargeFrame", panel, Vector2.zero, new Vector2(694,1214), new Color(0.18f,0.14f,0.17f,1f), Image.Type.Sliced);
        Txt(rechargeRoot.transform, "RechargeTitle", "充 值 中 心", 30, new Color(1f,0.88f,0.60f), new Vector2(0,556), new Vector2(520,48), TextAnchor.MiddleCenter, true);
        var rcGold = Txt(rechargeRoot.transform, "RechargeGold", "金币  0", 22, new Color(1f,0.86f,0.52f), new Vector2(0,506), new Vector2(320,40), TextAnchor.MiddleCenter, true);
        var rcTip = Txt(rechargeRoot.transform, "RechargeTip", "", 16, new Color(1f,0.84f,0.62f), new Vector2(0,466), new Vector2(640,32), TextAnchor.MiddleCenter, true);
        // 6 档位：3 列 x 2 行
        var tierBtns = new Button[6];
        for (int i=0; i<6; i++)
        {
            int col = i % 3, row = i / 3;
            float x = (col-1f)*214f;
            float y = 372f - row*130f;
            string label = SanguoRecharge.PRICE[i] + " 元\n" + SanguoRecharge.COINS[i] + " 金币";
            tierBtns[i] = Btn(rechargeRoot.transform, "Tier"+i, label, 20, new Color(1f,0.94f,0.76f), new Vector2(x,y), new Vector2(200,114), panel);
        }
        var payWechat = Btn(rechargeRoot.transform, "PayWechat", "微信支付", 24, new Color(0.72f,1f,0.78f), new Vector2(-160,-58), new Vector2(280,86), panel);
        var payAlipay = Btn(rechargeRoot.transform, "PayAlipay", "支付宝", 24, new Color(0.68f,0.88f,1f), new Vector2(160,-58), new Vector2(280,86), panel);
        Txt(rechargeRoot.transform, "RechargeNote", "演示版：支付流程为模拟，金币即时到账；正式上线需接入支付渠道服务端回调", 13,
            new Color(0.82f,0.76f,0.68f), new Vector2(0,-126), new Vector2(672,30), TextAnchor.MiddleCenter, true);
        var rcClose = Btn(rechargeRoot.transform, "RechargeClose", "返回商店", 20, new Color(1f,0.92f,0.74f), new Vector2(0,-184), new Vector2(220,58), panel);

        // 支付确认弹窗
        var confirmRoot = new GameObject("PayConfirm");
        confirmRoot.transform.SetParent(rechargeRoot.transform, false);
        var cfRT = confirmRoot.AddComponent<RectTransform>();
        cfRT.anchorMin = cfRT.anchorMax = new Vector2(0.5f,0.5f);
        cfRT.sizeDelta = new Vector2(600,1280);
        Img(confirmRoot.transform, "ConfirmShade", null, Vector2.zero, new Vector2(720,1280), new Color(0.02f,0.01f,0.03f,0.90f)).raycastTarget = true;
        Img(confirmRoot.transform, "ConfirmPlate", panel, Vector2.zero, new Vector2(560,300), new Color(0.20f,0.14f,0.17f,1f), Image.Type.Sliced);
        var cfText = Txt(confirmRoot.transform, "ConfirmText", "", 21, new Color(1f,0.92f,0.74f), new Vector2(0,52), new Vector2(520,120), TextAnchor.MiddleCenter, true);
        var cfYes = Btn(confirmRoot.transform, "ConfirmYes", "确认支付", 20, new Color(1f,0.90f,0.62f), new Vector2(-132,-92), new Vector2(220,64), panel);
        var cfNo = Btn(confirmRoot.transform, "ConfirmNo", "取消", 20, new Color(0.92f,0.86f,0.80f), new Vector2(132,-92), new Vector2(220,64), panel);
        confirmRoot.SetActive(false);
        rechargeRoot.SetActive(false);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();

        // 挂在带 Image 且 raycastTarget=true 的 DragCatcher 上，EventSystem 才能命中并派发拖拽事件。
        var game = dragCatcher.gameObject.AddComponent<SanguoOrbGame>();
        game.boardRect = br;
        game.orbImages = orbs; game.orbRects = rects; game.orbHalos = halos;
        game.orbSprites = gemSprites; game.orbColors = colors; game.glowSprite = glow;
        game.roundText = round; game.timerText = timer; game.comboText = combo; game.effectText = eff;
        game.comboBanner = banner; game.damageText = dmg; game.skillText = skill;
        game.combo3Fx = combo3Fx; game.combo5Fx = combo5Fx;
        game.levelText = levelTx; game.xpBarFill = xpBar;
        game.enemyHpFill = ehp; game.enemyHpText = ehpTx; game.enemyCountText = ecnt;
        game.enemyPortrait = enemyPortrait; game.enemyFlash = enemyFlash; game.enemyPlate = enemyPlate;
        game.enemyBright = enemyBright; game.enemyAura = enemyAura; game.enemyShadow = enemyShadow;
        game.enemySprites = bossSprites;
        game.enemyAtkText = enemyAtkTx;
        game.enemyElemText = enemyElemTx;
        game.enemyCounterText = enemyCounterTx; game.enemyBeatText = enemyBeatTx;
        game.stageInfoText = stageInfo; game.stageNameText = stageName; game.enemyNameText = enemyName;
        game.bossBadge = bossBadge.gameObject; game.bossBadgeText = bossBadgeTx;
        game.teamBigHpFill = teamBigHp; game.teamHpText = teamHp;
        game.teamPortraits = teamPortraits; game.teamPortraitRects = teamPortraitRects;
        game.teamDmgTexts = teamDmgTexts; game.teamBasePos = teamBasePos; game.teamElement = teamElem;
        game.resultPanel = result; game.resultTitle = rTitle; game.resultDesc = rDesc;
        game.winImage = winPic; game.loseImage = losePic;
        dungeonBtn.onClick.AddListener(game.EnterDungeon);
        exitDungeonBtn.onClick.AddListener(game.ExitDungeon);
        game.dungeonBtn = dungeonBtn.gameObject; game.exitDungeonBtn = exitDungeonBtn.gameObject;
        game.dungeonCountText = dungeonCount;

        var shop = shopRoot.AddComponent<SanguoCardShop>();
        shop.game = game; shop.panel = shopRoot;
        shop.soulText = soulTx; shop.tipText = tipTx;
        shop.cardCell = cardCell; shop.cardName = cardName; shop.cardInfo = cardInfo; shop.cardCount = cardCount;
        shop.cardArt = cardArt; shop.fuseBtn = fuseBtn; shop.sellBtn = sellBtn; shop.allSprites = allSprites;
        shop.btnDraw1 = draw1; shop.btnDraw10 = draw10; shop.btnClose = shopClose; shop.btnOpen = shopBtn;
        shop.btnPrev = btnPrev; shop.btnNext = btnNext; shop.pageText = pageTx;
        shop.coinText = coinTx; shop.btnRecharge = btnRecharge; shop.btnExchange = btnExchange;
        // 商店面板初始 inactive，Unity 唔会对未激活对象跑 Awake，导致 SanguoCardShop.Awake 入面
        // 俾 btnOpen 绑嘅 onClick 从未执行 -> 战斗中「商店」按钮揿落冇反应。
        // 呢度直接写一条持久化监听落场景，唔依赖 Awake，确保随时可打开商店。
        UnityEditor.Events.UnityEventTools.AddPersistentListener(shopBtn.onClick, new UnityEngine.Events.UnityAction(shop.Open));
        game.shop = shop;
        game.allCardSprites = allSprites;
        game.dropFxPanel = fx; game.dropFxArt = fxArt; game.dropFxGlow = fxGlow;
        game.dropFxName = fxName; game.dropFxRarity = fxRarity; game.dropFxRole = fxRole; game.dropFxBonus = fxBonus;

        // 充值面板组件
        var recharge = rechargeRoot.AddComponent<SanguoRecharge>();
        recharge.panel = rechargeRoot; recharge.confirmPanel = confirmRoot;
        recharge.goldText = rcGold; recharge.tipText = rcTip; recharge.confirmText = cfText;
        recharge.tierBtns = tierBtns; recharge.payWechat = payWechat; recharge.payAlipay = payAlipay;
        recharge.btnClose = rcClose; recharge.confirmYes = cfYes; recharge.confirmNo = cfNo;

        // 主画面组件
        var menu = menuRoot.AddComponent<SanguoMainMenu>();
        menu.mainMenuPanel = menuRoot; menu.stageSelectPanel = stageRoot;
        menu.game = game; menu.shop = shop; menu.recharge = recharge;
        menu.btnExpedition = btnExpedition; menu.btnDungeon = btnDungeonMenu; menu.btnShop = btnShopMenu;
        menu.btnBackFromStages = btnBackMenu; menu.btnHome = btnHome;
        menu.elementSelectPanel = elemRoot; menu.elementButtons = elemButtons; menu.btnBackFromElements = btnBackElems;
        menu.stageButtons = stageButtons; menu.stageLabels = stageLabels; menu.menuInfoText = menuInfo;
        shop.menu = menu;

        // 战斗功能按钮提到「战斗内容之上、全屏菜单面板之下」：
        // 之前按钮创建得好早，畀后来嘅 HUD/敌人面板盖住，揿落冇反应。
        // 放到 menuRoot 之前 -> 战斗时可见可点，打开菜单/商店/充值面板时又会被该面板盖住。
        int mi = menuRoot.transform.GetSiblingIndex();
        shopBtn.transform.SetSiblingIndex(mi);
        dungeonBtn.transform.SetSiblingIndex(mi + 1);
        exitDungeonBtn.transform.SetSiblingIndex(mi + 2);
        btnHome.transform.SetSiblingIndex(mi + 3);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCENE);
        AssetDatabase.SaveAssets();
        Debug.Log("=== SANGUO ORB BUILT " + SCENE + " ===");
    }
}
#endif
