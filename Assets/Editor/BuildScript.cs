#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.IO;

public class BuildScript
{
    // 場景專用材質：全部存成 asset，避免存檔後引用斷掉變粉紅
    public static Material NewMat(string name, Color c, float smooth = 0.12f, float metallic = 0f)
    {
        string dir = "Assets/Materials";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = dir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Cube(string name, Vector3 pos, Vector3 size, Material mat,
        Vector3 euler = default(Vector3), bool keepCollider = false)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.position = pos;
        g.transform.localScale = size;
        g.transform.eulerAngles = euler;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            Collider c = g.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return g;
    }

    [MenuItem("Build/Build PC")]
    public static void BuildPC() { Build(BuildTarget.StandaloneWindows64, "C:/Users/User/Builds/PC/HighNoon.exe", "PC"); }

    [MenuItem("Build/Build Android")]
    public static void BuildAndroid() { Build(BuildTarget.Android, "C:/Users/User/Builds/Android/HighNoon.apk", "Android"); }

    [MenuItem("Build/Build WebGL")]
    public static void BuildWebGL() { Build(BuildTarget.WebGL, "C:/Users/User/Builds/WebGL", "WebGL"); }

    [MenuItem("Build/Build All")]
    public static void BuildAll()
    {
        Directory.CreateDirectory("C:/Users/User/Builds");
        File.WriteAllText("C:/Users/User/Builds/result.txt", "Build started: " + System.DateTime.Now.ToString() + "\n");
        BuildPC();
        // BuildAndroid(); // disabled until Android SDK/NDK/JDK installed
        BuildWebGL();
        File.AppendAllText("C:/Users/User/Builds/result.txt", "Build finished: " + System.DateTime.Now.ToString() + "\n");
    }

    public static void Build(BuildTarget target, string location, string tag)
    {
        SetupScene();

        string scenePath = "Assets/Scenes/Main.unity";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- Player Settings ----
        PlayerSettings.productName = "High Noon";
        PlayerSettings.companyName = "Abu";
        PlayerSettings.bundleVersion = "1.0";

        if (target == BuildTarget.Android)
        {
            PlayerSettings.applicationIdentifier = "com.abu.highnoon";
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel22;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        }
        if (target == BuildTarget.WebGL)
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        }

        BuildPlayerOptions bo = new BuildPlayerOptions();
        bo.scenes = new[] { scenePath };
        bo.locationPathName = location;
        bo.target = target;
        bo.options = BuildOptions.None;

        Directory.CreateDirectory(Path.GetDirectoryName(location));
        Debug.Log("===== BUILD " + tag + " -> " + location + " =====");
        BuildReport report = BuildPipeline.BuildPlayer(bo);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("===== BUILD " + tag + " SUCCESS (" + report.summary.totalSize + " bytes) =====");
            File.AppendAllText("C:/Users/User/Builds/result.txt", tag + ": SUCCESS size=" + report.summary.totalSize + "\n");
        }
        else
        {
            Debug.LogError("===== BUILD " + tag + " FAILED (" + report.summary.result + ") =====");
            File.AppendAllText("C:/Users/User/Builds/result.txt", tag + ": FAILED (" + report.summary.result + ")\n");
        }
    }

    // batchmode 专用入口：只生成并保存场景，不打包
    public static void GenerateSceneOnly()
    {
        SetupScene();
        string scenePath = "Assets/Scenes/Main.unity";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("=== GenerateSceneOnly DONE: " + scenePath + " ===");
    }

    // 用代码生成整个游戏场景
    public static void SetupScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- 黃昏天空 / 夕陽迷霧（對應 original High Noon 畫面）----
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.38f, 0.30f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.83f, 0.52f, 0.28f);
        RenderSettings.fogStartDistance = 22f;
        RenderSettings.fogEndDistance = 95f;

        // 自訂黃昏漸層天幕：忠於原作 紫#3a1c4a → 紅#9c3b2e → 橙#e7702a → 金#f4a83c → 地平線#f6c66a
        Color skyTop = new Color(0.23f, 0.11f, 0.29f);
        Color skyC1  = new Color(0.61f, 0.23f, 0.18f);
        Color skyC2  = new Color(0.91f, 0.44f, 0.16f);
        Color skyC3  = new Color(0.96f, 0.66f, 0.24f);
        Color skyLow = new Color(0.96f, 0.78f, 0.42f);
        Color[] gradPx = new Color[8 * 256];
        for (int y = 0; y < 256; y++)
        {
            float p = ((float)y / 255f) * 4f;
            Color col;
            if (p < 1f) col = Color.Lerp(skyLow, skyC3, p);
            else if (p < 2f) col = Color.Lerp(skyC3, skyC2, p - 1f);
            else if (p < 3f) col = Color.Lerp(skyC2, skyC1, p - 2f);
            else col = Color.Lerp(skyC1, skyTop, p - 3f);
            for (int x = 0; x < 8; x++) gradPx[y * 8 + x] = col;
        }
        Texture2D gradTex = new Texture2D(8, 256, TextureFormat.RGB24, false);
        gradTex.SetPixels(gradPx); gradTex.Apply();
        Texture2D upTex = new Texture2D(8, 8, TextureFormat.RGB24, false);
        Texture2D dnxTex = new Texture2D(8, 8, TextureFormat.RGB24, false);
        Color[] upPx = new Color[64], dnxPx = new Color[64];
        for (int i = 0; i < 64; i++) { upPx[i] = skyTop; dnxPx[i] = skyLow; }
        upTex.SetPixels(upPx); upTex.Apply();
        dnxTex.SetPixels(dnxPx); dnxTex.Apply();
        string[] texNames = { "DuskGradTex", "DuskUpTex", "DuskDownTex" };
        Texture2D[] texs = { gradTex, upTex, dnxTex };
        for (int i = 0; i < 3; i++)
        {
            string tp = "Assets/Materials/" + texNames[i] + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(tp) != null) AssetDatabase.DeleteAsset(tp);
            AssetDatabase.CreateAsset(texs[i], tp);
        }
        string sky6Path = "Assets/Materials/DuskSky6.mat";
        Material sky6 = AssetDatabase.LoadAssetAtPath<Material>(sky6Path);
        if (sky6 == null) { sky6 = new Material(Shader.Find("Skybox/6 Sided")); AssetDatabase.CreateAsset(sky6, sky6Path); }
        sky6.SetTexture("_FrontTex", gradTex);
        sky6.SetTexture("_BackTex", gradTex);
        sky6.SetTexture("_LeftTex", gradTex);
        sky6.SetTexture("_RightTex", gradTex);
        sky6.SetTexture("_UpTex", upTex);
        sky6.SetTexture("_DownTex", dnxTex);
        sky6.SetFloat("_Exposure", 1f);
        EditorUtility.SetDirty(sky6);
        RenderSettings.skybox = sky6;

        GameObject light = new GameObject("DirLight");
        Light dl = light.AddComponent<Light>();
        dl.type = LightType.Directional;
        dl.color = new Color(1f, 0.70f, 0.42f);
        dl.intensity = 1.45f;
        dl.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(22f, 155f, 0f);

        // 遠處落日
        GameObject sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sun.name = "SettingSun";
        sun.transform.position = new Vector3(0f, 9f, 75f);
        sun.transform.localScale = new Vector3(8f, 8f, 8f);
        string sunPath = "Assets/Materials/SunDisc.mat";
        Material sunMat = AssetDatabase.LoadAssetAtPath<Material>(sunPath);
        if (sunMat == null) { sunMat = new Material(Shader.Find("Unlit/Color")); AssetDatabase.CreateAsset(sunMat, sunPath); }
        sunMat.color = new Color(1f, 0.88f, 0.60f);
        EditorUtility.SetDirty(sunMat);
        sun.GetComponent<Renderer>().sharedMaterial = sunMat;
        Object.DestroyImmediate(sun.GetComponent<Collider>());

        // ---- 泥土街道 ----
        Material dirt = NewMat("DirtStreet", new Color(0.35f, 0.23f, 0.12f));
        Material dirtL = NewMat("DirtLight", new Color(0.42f, 0.29f, 0.16f));
        Material dirtD = NewMat("DirtDark", new Color(0.27f, 0.17f, 0.09f));
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "DirtStreet";
        ground.transform.localScale = new Vector3(16f, 1f, 90f);
        ground.GetComponent<Renderer>().sharedMaterial = dirt;
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject rut = GameObject.CreatePrimitive(PrimitiveType.Plane);
            rut.name = "WheelRut";
            rut.transform.position = new Vector3(1.3f * s, 0.012f, 0f);
            rut.transform.localScale = new Vector3(0.20f, 1f, 90f);
            rut.GetComponent<Renderer>().sharedMaterial = dirtD;
            Object.DestroyImmediate(rut.GetComponent<Collider>());
        }
        Random.InitState(1911);
        for (int i = 0; i < 90; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = "DirtPatch";
            p.transform.position = new Vector3(Random.Range(-7f, 7f), 0.006f, Random.Range(-42f, 42f));
            p.transform.localScale = new Vector3(Random.Range(0.35f, 1.5f), 0.012f, Random.Range(0.35f, 1.8f));
            p.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
            p.GetComponent<Renderer>().sharedMaterial = i % 3 == 0 ? dirtL : dirtD;
            Object.DestroyImmediate(p.GetComponent<Collider>());
        }

        // ---- 兩側西部木屋：門廊、暖光窗、招牌 ----
        Material woodA = NewMat("WoodWall", new Color(0.34f, 0.21f, 0.13f));
        Material woodB = NewMat("WoodWall2", new Color(0.43f, 0.28f, 0.17f));
        Material roofMat = NewMat("RoofWood", new Color(0.19f, 0.13f, 0.10f));
        Material doorMat = NewMat("DoorDark", new Color(0.12f, 0.08f, 0.06f));
        Material glowMat = NewMat("WindowGlow", new Color(0.95f, 0.66f, 0.30f), 0.5f);
        Material trimMat = NewMat("WoodTrim", new Color(0.52f, 0.37f, 0.22f));
        Material signMat = NewMat("SaloonSign", new Color(0.24f, 0.15f, 0.10f));
        Font signFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        string[] signNames = { "SALOON", "SHERIFF", "HOTEL", "BANK", "GENERAL STORE", "JAIL", "STABLE" };
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = -22f + i * 8f;
                float x = side * 7.2f;
                float fx = x - side * 2.05f;
                Material wall = (i % 2 == 0) ? woodA : woodB;
                Cube("Building", new Vector3(x, 1.6f, z), new Vector3(4f, 3.2f, 6f), wall, default(Vector3), true);
                Cube("Door", new Vector3(fx, 0.95f, z), new Vector3(0.09f, 1.9f, 1.0f), doorMat);
                Cube("Window", new Vector3(fx, 1.95f, z + 2f), new Vector3(0.09f, 0.9f, 1.1f), glowMat);
                Cube("PorchRoof", new Vector3(x - side * 1.4f, 2.55f, z), new Vector3(2.8f, 0.14f, 6.3f), roofMat);
                for (int p = -1; p <= 1; p += 2)
                    Cube("PorchPost", new Vector3(x - side * 2.7f, 1.30f, z + p * 2.6f), new Vector3(0.15f, 2.6f, 0.15f), trimMat);
                Cube("RoofL", new Vector3(x - 1.05f, 3.55f, z), new Vector3(2.5f, 0.16f, 6.5f), roofMat, new Vector3(0f, 0f, 20f));
                Cube("RoofR", new Vector3(x + 1.05f, 3.55f, z), new Vector3(2.5f, 0.16f, 6.5f), roofMat, new Vector3(0f, 0f, -20f));
                Cube("SignBoard", new Vector3(fx - side * 0.35f, 2.82f, z - 1.8f), new Vector3(2.6f, 0.55f, 0.12f), signMat);

                GameObject sg = new GameObject("SignText");
                TextMesh tm = sg.AddComponent<TextMesh>();
                tm.text = signNames[(i + (side > 0 ? 3 : 0)) % signNames.Length];
                tm.font = signFont;
                tm.fontSize = 48;
                tm.characterSize = 0.14f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.96f, 0.82f, 0.55f);
                sg.transform.position = new Vector3(fx - side * 0.35f, 2.82f, z - 1.87f);
                sg.transform.rotation = Quaternion.identity;
                sg.transform.localScale = new Vector3(1f, 1f, -1f);
            }
        }

        // ---- 鐘樓：正午對決嘅標誌 ----
        Material towerMat = NewMat("ClockTower", new Color(0.24f, 0.15f, 0.12f));
        Material clockFace = NewMat("ClockFace", new Color(0.94f, 0.88f, 0.70f), 0.6f);
        Cube("ClockTower", new Vector3(0f, 4.5f, 40f), new Vector3(2.6f, 9f, 2.6f), towerMat, default(Vector3), true);
        GameObject face = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        face.name = "ClockFace";
        face.transform.position = new Vector3(0f, 7.1f, 38.62f);
        face.transform.localScale = new Vector3(1.5f, 0.06f, 1.5f);
        face.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        face.GetComponent<Renderer>().sharedMaterial = clockFace;
        Object.DestroyImmediate(face.GetComponent<Collider>());
        Cube("HourHand", new Vector3(0f, 7.1f, 38.50f), new Vector3(0.08f, 0.45f, 0.05f), doorMat, new Vector3(0f, 0f, 20f));
        Cube("MinHand", new Vector3(0f, 7.1f, 38.50f), new Vector3(0.05f, 0.70f, 0.05f), doorMat, new Vector3(0f, 0f, -55f));
        Cube("TowerRoof", new Vector3(0f, 9.5f, 40f), new Vector3(3.2f, 0.8f, 3.2f), roofMat, new Vector3(0f, 45f, 0f));

        // ---- 遠景木屋剪影 ----
        Material silMat = NewMat("DistantSilhouette", new Color(0.16f, 0.08f, 0.13f));
        Random.InitState(77);
        for (int i = -8; i <= 8; i++)
        {
            float h = Random.Range(2.5f, 5.5f);
            Cube("DistantBuilding", new Vector3(i * 5f, h * 0.5f, 62f + Random.Range(-6f, 6f)),
                 new Vector3(Random.Range(3f, 5f), h, 3f), silMat);
        }

        // ---- 水塔＋仙人掌：西部小鎮點綴 ----
        Material tankMat = NewMat("WaterTank", new Color(0.28f, 0.18f, 0.12f));
        GameObject tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tank.name = "WaterTank";
        tank.transform.position = new Vector3(-11f, 4.2f, 18f);
        tank.transform.localScale = new Vector3(2.4f, 1.6f, 2.4f);
        tank.GetComponent<Renderer>().sharedMaterial = tankMat;
        Object.DestroyImmediate(tank.GetComponent<Collider>());
        for (int s = -1; s <= 1; s += 2)
            Cube("TowerLeg", new Vector3(-11f + s * 0.9f, 1.6f, 18f), new Vector3(0.16f, 3.2f, 0.16f), trimMat);
        Material cactusMat = NewMat("Cactus", new Color(0.22f, 0.32f, 0.18f));
        for (int c = 0; c < 3; c++)
        {
            float cx = (c % 2 == 0 ? -9f : 9f), cz = 8f + c * 14f;
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            trunk.name = "Cactus";
            trunk.transform.position = new Vector3(cx, 0.9f, cz);
            trunk.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = cactusMat;
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            Cube("CactusArm", new Vector3(cx + 0.45f, 1.1f, cz), new Vector3(0.7f, 0.18f, 0.18f), cactusMat);
            Cube("CactusArmUp", new Vector3(cx + 0.75f, 1.35f, cz), new Vector3(0.18f, 0.55f, 0.18f), cactusMat);
        }

        // ---- Player（第一人称）----
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0, 0, 0);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.radius = 0.3f;
        FirstPersonController fpc = player.AddComponent<FirstPersonController>();

        // 相机（挂在 Player 下，眼睛高度）
        GameObject camGO = new GameObject("PlayerCamera");
        camGO.transform.SetParent(player.transform);
        camGO.transform.localPosition = new Vector3(0, 1.55f, 0);
        Camera cam = camGO.AddComponent<Camera>();
        camGO.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 75f;
        camGO.AddComponent<AudioListener>();
        fpc.playerCamera = cam;

        // 武器（银色手枪 + 黑手套，挂在相机下）
        Weapon weapon = camGO.AddComponent<Weapon>();
        weapon.playerCamera = cam;

        // ---- 敌人 Prefab (LEGO brick figure) ----
        GameObject enemyProto = BrickHumanBuilder.Build("EnemyProto",
            new Color(0.72f, 0.14f, 0.12f),   // deep red coat
            new Color(0.86f, 0.66f, 0.48f));  // skin tone head
        enemyProto.AddComponent<Enemy>();
        Directory.CreateDirectory("Assets/Prefabs");
        GameObject enemyPrefab = PrefabUtility.SaveAsPrefabAsset(enemyProto, "Assets/Prefabs/Enemy.prefab");
        Object.DestroyImmediate(enemyProto);

        // 正午對決構圖：一個主對手正面企遠，兩個遠處幫手
        float[] ez = { 12f, 21f, 25f };
        float[] ex = { 0f, -4.5f, 4.5f };
        for (int i = 0; i < ez.Length; i++)
        {
            GameObject e = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            e.name = "BrickEnemy_" + (i + 1);
            e.transform.position = new Vector3(ex[i], 0f, ez[i]);
            e.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the player
        }

        // ---- GameManager ----
        GameObject gmGO = new GameObject("GameManager");
        GameManager gm = gmGO.AddComponent<GameManager>();
        gm.enemyPrefab = enemyPrefab;

        // ---- 軍械鋪（金幣／買槍／裝扮／存檔），Awake 時自動建 UI ----
        GameObject shopGO = new GameObject("ShopManager");
        shopGO.AddComponent<ShopManager>();

        // ---- UI ----
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        Font arial = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 准星
        GameObject cross = new GameObject("Crosshair");
        cross.transform.SetParent(canvasGO.transform);
        Image ci = cross.AddComponent<Image>();
        ci.color = Color.white;
        RectTransform crt = ci.rectTransform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(6, 6);
        crt.anchoredPosition = Vector2.zero;

        // 分数
        GameObject st = new GameObject("ScoreText");
        st.transform.SetParent(canvasGO.transform);
        Text stt = st.AddComponent<Text>();
        stt.text = "得分: 0"; stt.font = arial; stt.fontSize = 40; stt.color = Color.white;
        RectTransform srt = stt.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0, 1);
        srt.anchoredPosition = new Vector2(30, -30);
        srt.sizeDelta = new Vector2(400, 60);
        gm.scoreText = stt;

        // 生命
        GameObject lt = new GameObject("LivesText");
        lt.transform.SetParent(canvasGO.transform);
        Text ltt = lt.AddComponent<Text>();
        ltt.text = "生命: 5"; ltt.font = arial; ltt.fontSize = 40; ltt.color = Color.white;
        RectTransform lrt = ltt.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(1, 1);
        lrt.anchoredPosition = new Vector2(-30, -30);
        lrt.sizeDelta = new Vector2(400, 60);
        gm.livesText = ltt;

        // 游戏结束
        GameObject go = new GameObject("GameOverText");
        go.transform.SetParent(canvasGO.transform);
        Text got = go.AddComponent<Text>();
        got.text = ""; got.font = arial; got.fontSize = 70; got.color = Color.red; got.alignment = TextAnchor.MiddleCenter;
        RectTransform gort = got.rectTransform;
        gort.anchorMin = gort.anchorMax = new Vector2(0.5f, 0.5f);
        gort.anchoredPosition = Vector2.zero;
        gort.sizeDelta = new Vector2(800, 200);
        go.SetActive(false);
        gm.gameOverText = got;

        // 摇杆（左下）
        GameObject joy = new GameObject("JoystickBG");
        joy.transform.SetParent(canvasGO.transform);
        Image jbi = joy.AddComponent<Image>();
        jbi.color = new Color(1, 1, 1, 0.18f);
        RectTransform jrt = jbi.rectTransform;
        jrt.anchorMin = jrt.anchorMax = new Vector2(0, 0);
        jrt.sizeDelta = new Vector2(220, 220);
        jrt.anchoredPosition = new Vector2(160, 160);
        GameObject jh = new GameObject("JoystickHandle");
        jh.transform.SetParent(joy.transform);
        Image jhi = jh.AddComponent<Image>();
        jhi.color = new Color(1, 1, 1, 0.6f);
        RectTransform jhrt = jhi.rectTransform;
        jhrt.sizeDelta = new Vector2(100, 100);
        jhrt.anchoredPosition = Vector2.zero;
        Joystick joystick = joy.AddComponent<Joystick>();
        joystick.bg = jbi; joystick.handle = jhi;
        fpc.moveJoystick = joystick;

        // 开火按钮（右下）
        GameObject fb = new GameObject("FireButton");
        fb.transform.SetParent(canvasGO.transform);
        Image fbi = fb.AddComponent<Image>();
        fbi.color = new Color(1, 0, 0, 0.45f);
        RectTransform fbrt = fbi.rectTransform;
        fbrt.anchorMin = fbrt.anchorMax = new Vector2(1, 0);
        fbrt.sizeDelta = new Vector2(200, 200);
        fbrt.anchoredPosition = new Vector2(-160, 160);
        Button fbb = fb.AddComponent<Button>();
        fbb.onClick.AddListener(() => weapon.FirePressed());

        // 初始放兩隻遠處敵人（一律面向玩家）
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(16f, 26f));
            GameObject.Instantiate(enemyPrefab, p, Quaternion.Euler(0f, 180f, 0f));
        }
    }
}
#endif
