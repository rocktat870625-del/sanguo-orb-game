using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// 軍械鋪：金幣經濟、4 類槍、西部裝扮（帽／衫／褲／鞋／頭盔）、
// 每件商品有小圖展现外形、3D 積木公仔即時預覽、PlayerPrefs 存檔、UGUI 面板。
// 全部程序化生成，掛喺任何 GameObject 都得。
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    [System.Serializable] public class GunDef
    {
        public string key, name, desc; public int price;
        public int damage; public float cooldown; public Color color; public float length;
        public GunDef(string k, string n, string d, int p, int dmg, float cd, Color c, float len)
        { key=k; name=n; desc=d; price=p; damage=dmg; cooldown=cd; color=c; length=len; }
    }
    [System.Serializable] public class OutfitDef
    {
        public string key, name, desc; public int price; public Color color;
        public OutfitDef(string k, string n, string d, int p, Color c)
        { key=k; name=n; desc=d; price=p; color=c; }
    }

    const string KEY = "highnoon_unity_shop_v2";

    public static readonly GunDef[] GUNS = {
        new GunDef("pistol",    "左輪手槍", "傷害 25 · 射速快",       0,   25, 0.18f, new Color(0.86f,0.87f,0.89f), 1.0f),
        new GunDef("shotgun",   "獵槍",     "傷害 45 · 射速慢",       120, 45, 0.52f, new Color(0.62f,0.45f,0.28f), 0.75f),
        new GunDef("rifle",     "步槍",     "傷害 35 · 射速中",       200, 35, 0.26f, new Color(0.42f,0.44f,0.48f), 1.35f),
        new GunDef("longrifle", "長程步槍", "傷害 60 · 射速最慢",     360, 60, 0.72f, new Color(0.30f,0.32f,0.36f), 1.7f),
    };
    public static readonly OutfitDef[] HATS = {
        new OutfitDef("none",  "無帽",       "純粹快手",           0,   new Color(0.30f,0.30f,0.30f)),
        new OutfitDef("brown", "棕色牛仔帽", "經典西部闊檐帽",     80,  new Color(0.42f,0.26f,0.14f)),
        new OutfitDef("black", "黑色警長帽", "黑帽＋銀星",         160, new Color(0.10f,0.10f,0.12f)),
        new OutfitDef("white", "白銀遊俠帽", "白金高帽，決鬥者之證", 280, new Color(0.88f,0.85f,0.76f)),
    };
    public static readonly OutfitDef[] SHIRTS = {
        new OutfitDef("red",    "深紅馬甲", "經典決鬥紅，配黑手套", 0,   new Color(0.72f,0.14f,0.12f)),
        new OutfitDef("blue",   "藍色襯衫", "冷靜牛仔藍",           90,  new Color(0.22f,0.38f,0.58f)),
        new OutfitDef("black",  "黑色外套", "亡命之徒黑",           150, new Color(0.16f,0.16f,0.18f)),
        new OutfitDef("cream",  "米白亞麻", "沙漠绅士(color)",       220, new Color(0.88f,0.82f,0.66f)),
    };
    public static readonly OutfitDef[] PANTS = {
        new OutfitDef("denim",  "藍色牛仔褲", "耐磨丹寧",           0,   new Color(0.30f,0.34f,0.42f)),
        new OutfitDef("brown",  "棕色皮褲",   "西部皮革風",         100, new Color(0.36f,0.23f,0.13f)),
        new OutfitDef("black",  "黑色長褲",   "警長標配",           170, new Color(0.14f,0.14f,0.16f)),
        new OutfitDef("white",  "亞麻白褲",   "夏日決鬥裝",         240, new Color(0.82f,0.78f,0.68f)),
    };
    public static readonly OutfitDef[] BOOTS = {
        new OutfitDef("brown",  "棕色皮靴",   "標準西部靴",         0,   new Color(0.30f,0.18f,0.10f)),
        new OutfitDef("black",  "黑色馬靴",   "高筒警長靴",         110, new Color(0.10f,0.09f,0.09f)),
        new OutfitDef("tan",    "黃褐牛仔靴", "沙漠長途靴",         180, new Color(0.52f,0.36f,0.18f)),
        new OutfitDef("silver", "白銀裝飾靴", "決鬥冠軍靴",         300, new Color(0.70f,0.70f,0.74f)),
    };

    public static readonly OutfitDef[] HELMETS = {
        new OutfitDef("none",    "無頭盔",     "輕裝快手",       0,   new Color(0.42f,0.38f,0.34f)),
        new OutfitDef("leather", "皮革頭盔",   "圓頂＋護耳皮帶", 130, new Color(0.54f,0.35f,0.18f)),
        new OutfitDef("iron",    "鐵盔",       "護鼻條＋鐵面罩", 240, new Color(0.55f,0.57f,0.61f)),
        new OutfitDef("knight",  "騎士重盔",   "全罩面甲＋紅纓", 380, new Color(0.73f,0.75f,0.78f)),
    };

    public int coins = 0;
    public string curGun = "pistol", curHat = "none", curShirt = "red", curPants = "denim", curBoots = "brown", curHelmet = "none";
    public List<string> ownedGuns = new List<string>();
    public List<string> ownedHats = new List<string>(), ownedShirts = new List<string>(),
                        ownedPants = new List<string>(), ownedBoots = new List<string>(), ownedHelmets = new List<string>();

    Canvas canvas;
    GameObject panel;
    Text coinText;
    Transform itemList;
    RawImage previewImage;
    OutfitPreview preview;
    Font font;
    int tab = 1; // 0 gun, 1 hat, 2 shirt, 3 pants, 4 boots, 5 helmet
    Button[] tabBtns = new Button[6];

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Initialize();
    }
    public void Initialize()
    {
        if (Instance == null) Instance = this;
        Load();
        BuildUI();
    }

    public static GunDef GetGun(string k) { foreach (var g in GUNS) if (g.key == k) return g; return GUNS[0]; }
    static OutfitDef Find(OutfitDef[] arr, string k) { foreach (var d in arr) if (d.key == k) return d; return arr[0]; }
    public static OutfitDef GetHat(string k) { return Find(HATS, k); }
    public static OutfitDef GetShirt(string k) { return Find(SHIRTS, k); }
    public static OutfitDef GetPants(string k) { return Find(PANTS, k); }
    public static OutfitDef GetBoots(string k) { return Find(BOOTS, k); }
    public static OutfitDef GetHelmet(string k) { return Find(HELMETS, k); }
    public GunDef EquippedGun() { return GetGun(curGun); }

    public void AddCoins(int v) { coins += v; Save(); RefreshUI(); }

    // ------ 買／裝備：通用 ------
    public bool BuyGun(string key)
    {
        GunDef g = GetGun(key);
        if (ownedGuns.Contains(key)) { EquipGun(key); return true; }
        if (coins < g.price) return false;
        coins -= g.price; ownedGuns.Add(key); curGun = key;
        Save(); RefreshUI(); NotifyWeapon(); return true;
    }
    public void EquipGun(string key)
    {
        if (!ownedGuns.Contains(key)) return;
        curGun = key; Save(); RefreshUI(); NotifyWeapon();
    }
    void NotifyWeapon() { foreach (Weapon w in FindObjectsOfType<Weapon>()) w.RebuildForShop(); }

    public bool BuyOutfit(int cat, string key)
    {
        OutfitDef[] arr = Arr(cat);
        OutfitDef d = Find(arr, key);
        List<string> owned = Owned(cat);
        if (owned.Contains(key)) { EquipOutfit(cat, key); return true; }
        if (coins < d.price) return false;
        coins -= d.price; owned.Add(key);
        SetCur(cat, key);
        Save(); RefreshUI(); ApplyOutfit(); return true;
    }
    public void EquipOutfit(int cat, string key)
    {
        List<string> owned = Owned(cat);
        if (!owned.Contains(key)) return;
        SetCur(cat, key); Save(); RefreshUI(); ApplyOutfit();
    }
    OutfitDef[] Arr(int c) { return c==1?HATS : c==2?SHIRTS : c==3?PANTS : c==4?BOOTS : HELMETS; }
    List<string> Owned(int c) { return c==1?ownedHats : c==2?ownedShirts : c==3?ownedPants : c==4?ownedBoots : ownedHelmets; }
    string Cur(int c) { return c==1?curHat : c==2?curShirt : c==3?curPants : c==4?curBoots : curHelmet; }
    void SetCur(int c, string k)
    {
        if (c==1) curHat=k; else if (c==2) curShirt=k; else if (c==3) curPants=k; else if (c==4) curBoots=k; else curHelmet=k;
    }
    public static OutfitDef GetCurOutfit(int c, ShopManager s)
    {
        return Find(c==1?HATS : c==2?SHIRTS : c==3?PANTS : c==4?BOOTS : HELMETS,
                    c==1?s.curHat : c==2?s.curShirt : c==3?s.curPants : c==4?s.curBoots : s.curHelmet);
    }

    // 即時套用到第一人稱帽檐 + 3D 公仔預覽
    void ApplyOutfit()
    {
        ApplyHat();
        if (preview != null)
        {
            OutfitDef h = GetHat(curHat), sh = GetShirt(curShirt), p = GetPants(curPants), b = GetBoots(curBoots);
            OutfitDef hm = GetHelmet(curHelmet);
            preview.SetOutfit(h.color, curHat != "none", sh.color, p.color, b.color, hm.color, curHelmet);
        }
    }
    void ApplyHat()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Transform old = cam.transform.Find("HatBrimView");
        if (old != null) Destroy(old.gameObject);
        Transform oldH = cam.transform.Find("HelmetView");
        if (oldH != null) Destroy(oldH.gameObject);
        OutfitDef helm = GetHelmet(curHelmet);
        if (helm.key != "none")
        {
            GameObject hv = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hv.name = "HelmetView";
            hv.transform.SetParent(cam.transform, false);
            hv.transform.localPosition = new Vector3(0f, 0.52f, 0.56f);
            hv.transform.localScale = new Vector3(0.78f, 0.13f, 0.22f);
            Material hm = new Material(Shader.Find("Unlit/Color")); hm.color = helm.color;
            hv.GetComponent<Renderer>().material = hm;
            Destroy(hv.GetComponent<Collider>());
            return;
        }
        OutfitDef h = GetHat(curHat);
        if (h.key == "none") return;
        GameObject brim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        brim.name = "HatBrimView";
        brim.transform.SetParent(cam.transform, false);
        brim.transform.localPosition = new Vector3(0f, 0.48f, 0.62f);
        brim.transform.localScale = new Vector3(0.85f, 0.05f, 0.30f);
        Material m = new Material(Shader.Find("Unlit/Color")); m.color = h.color;
        brim.GetComponent<Renderer>().material = m;
        Destroy(brim.GetComponent<Collider>());
    }

    void Save()
    {
        PlayerPrefs.SetInt(KEY+"_coins", coins);
        PlayerPrefs.SetString(KEY+"_gun", curGun);
        PlayerPrefs.SetString(KEY+"_hat", curHat);
        PlayerPrefs.SetString(KEY+"_shirt", curShirt);
        PlayerPrefs.SetString(KEY+"_pants", curPants);
        PlayerPrefs.SetString(KEY+"_boots", curBoots);
        PlayerPrefs.SetString(KEY+"_helmet", curHelmet);
        PlayerPrefs.SetString(KEY+"_ohelmet", string.Join(",", ownedHelmets.ToArray()));
        PlayerPrefs.SetString(KEY+"_og", string.Join(",", ownedGuns.ToArray()));
        PlayerPrefs.SetString(KEY+"_oh", string.Join(",", ownedHats.ToArray()));
        PlayerPrefs.SetString(KEY+"_os", string.Join(",", ownedShirts.ToArray()));
        PlayerPrefs.SetString(KEY+"_op", string.Join(",", ownedPants.ToArray()));
        PlayerPrefs.SetString(KEY+"_ob", string.Join(",", ownedBoots.ToArray()));
        PlayerPrefs.Save();
    }
    void Load()
    {
        // migration from v1
        if (!PlayerPrefs.HasKey(KEY+"_coins") && PlayerPrefs.HasKey("highnoon_unity_shop_v1_coins"))
        {
            coins = PlayerPrefs.GetInt("highnoon_unity_shop_v1_coins", 150);
            curGun = PlayerPrefs.GetString("highnoon_unity_shop_v1_gun", "pistol");
            curHat = PlayerPrefs.GetString("highnoon_unity_shop_v1_hat", "none");
            ownedGuns = new List<string>(PlayerPrefs.GetString("highnoon_unity_shop_v1_og", "pistol").Split(','));
            ownedHats = new List<string>(PlayerPrefs.GetString("highnoon_unity_shop_v1_oh", "none").Split(','));
        }
        else if (!PlayerPrefs.HasKey(KEY+"_coins"))
        {
            PlayerPrefs.SetInt(KEY+"_coins", 150); PlayerPrefs.Save(); coins = 150;
            curGun = "pistol"; curHat = "none";
            ownedGuns = new List<string> { "pistol" }; ownedHats = new List<string> { "none" };
        }
        else
        {
            coins = PlayerPrefs.GetInt(KEY+"_coins", 0);
            curGun = PlayerPrefs.GetString(KEY+"_gun", "pistol");
            curHat = PlayerPrefs.GetString(KEY+"_hat", "none");
            ownedGuns = new List<string>(PlayerPrefs.GetString(KEY+"_og", "pistol").Split(','));
            ownedHats = new List<string>(PlayerPrefs.GetString(KEY+"_oh", "none").Split(','));
        }
        curShirt = PlayerPrefs.GetString(KEY+"_shirt", "red");
        curPants = PlayerPrefs.GetString(KEY+"_pants", "denim");
        curBoots = PlayerPrefs.GetString(KEY+"_boots", "brown");
        ownedShirts = new List<string>(PlayerPrefs.GetString(KEY+"_os", "red").Split(','));
        ownedPants  = new List<string>(PlayerPrefs.GetString(KEY+"_op", "denim").Split(','));
        ownedBoots  = new List<string>(PlayerPrefs.GetString(KEY+"_ob", "brown").Split(','));
        curHelmet   = PlayerPrefs.GetString(KEY+"_helmet", "none");
        ownedHelmets = new List<string>(PlayerPrefs.GetString(KEY+"_ohelmet", "none").Split(','));
        if (!ownedGuns.Contains("pistol")) ownedGuns.Add("pistol");
        if (!ownedHats.Contains("none")) ownedHats.Add("none");
        if (!ownedShirts.Contains("red")) ownedShirts.Add("red");
        if (!ownedPants.Contains("denim")) ownedPants.Add("denim");
        if (!ownedBoots.Contains("brown")) ownedBoots.Add("brown");
        if (!ownedHelmets.Contains("none")) ownedHelmets.Add("none");
    }

    // ---------- UI ----------
    void BuildUI()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject cv = new GameObject("ShopCanvas");
        canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = cv.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 540f);
        scaler.matchWidthOrHeight = 0.5f;
        cv.AddComponent<GraphicRaycaster>();

        GameObject top = NewPanel(cv.transform, "CoinBar", new Color(0.12f,0.07f,0.04f,0.88f),
            new Vector2(0f,1f), new Vector2(0f,1f), new Vector2(170f,42f), new Vector2(88f,-26f));
        coinText = NewText(top.transform, "CoinText", "💰 0", 20, new Color(1f,0.86f,0.42f));
        Button openBtn = NewButton(cv.transform, "OpenShop", "軍械鋪",
            new Vector2(1f,1f), new Vector2(1f,1f), new Vector2(120f,42f), new Vector2(-70f,-26f));
        openBtn.onClick.AddListener(TogglePanel);

        panel = NewPanel(cv.transform, "ShopPanel", new Color(0.16f,0.09f,0.05f,0.97f),
            new Vector2(0.5f,0.5f), new Vector2(0.5f,0.5f), new Vector2(820f,500f), Vector2.zero);
        NewText(panel.transform, "Title", "軍 械 鋪  ·  所見即所得", 24, new Color(1f,0.88f,0.58f),
            new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(360f,32f), new Vector2(0f,-20f));

        // 左：3D 公仔預覽
        GameObject pvBox = NewPanel(panel.transform, "PreviewBox", new Color(0.10f,0.06f,0.04f,1f),
            new Vector2(0f,0f), new Vector2(0f,0f), new Vector2(240f,400f), new Vector2(126f,52f));
        GameObject rawGO = new GameObject("DollPreview", typeof(RectTransform), typeof(RawImage));
        rawGO.transform.SetParent(pvBox.transform, false);
        RectTransform rr = (RectTransform)rawGO.transform;
        rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = Vector2.zero; rr.offsetMax = Vector2.zero;
        previewImage = rawGO.GetComponent<RawImage>();
        NewText(pvBox.transform, "PreviewLabel", "👀 你嘅牛仔", 15, new Color(1f,0.84f,0.5f),
            new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(200f,22f), new Vector2(0f,-12f));
        preview = OutfitPreview.Create(transform);
        previewImage.texture = preview.rt;

        // 右：tab + 物品列表
        string[] tabs = { "槍械", "帽子", "衫", "褲", "鞋", "頭盔" };
        for (int i = 0; i < tabs.Length; i++)
        {
            int idx = i;
            Button b = NewButton(panel.transform, "Tab"+i, tabs[i],
                new Vector2(0f,1f), new Vector2(0f,1f), new Vector2(84f,32f), new Vector2(266f + i*86f, -52f));
            b.onClick.AddListener(() => { tab = idx; RefreshUI(); });
            tabBtns[i] = b;
        }
        itemList = NewList(panel.transform, "ItemList", new Vector2(78f, -92f));

        Button close = NewButton(panel.transform, "CloseShop", "返回決鬥",
            new Vector2(1f,0f), new Vector2(1f,0f), new Vector2(140f,38f), new Vector2(-78f,22f));
        close.onClick.AddListener(TogglePanel);
        panel.SetActive(false);
        RefreshUI();
        ApplyOutfit();
    }

    public void TogglePanel()
    {
        if (panel == null) return;
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf) { RefreshUI(); if (preview != null) preview.Render(); }
        Time.timeScale = panel.activeSelf ? 0f : 1f;
    }

    void RefreshUI()
    {
        if (coinText != null) coinText.text = "💰 " + coins;
        for (int i = 0; i < tabBtns.Length; i++)
            if (tabBtns[i] != null)
                tabBtns[i].GetComponent<Image>().color = i == tab ? new Color(0.62f,0.38f,0.16f,1f) : new Color(0.38f,0.22f,0.11f,1f);
        if (itemList == null) return;
        ClearChildren(itemList);

        if (tab == 0)
        {
            for (int i = 0; i < GUNS.Length; i++)
            {
                GunDef g = GUNS[i];
                bool owned = ownedGuns.Contains(g.key), eq = curGun == g.key;
                string act = eq ? "裝備中" : owned ? "裝備" : "買 💰"+g.price;
                AddRow(itemList, g.name+"  ·  "+g.desc, act,
                    eq ? new Color(0.45f,0.9f,0.35f) : new Color(1f,0.82f,0.4f),
                    ItemIcon(0, g.key, g.color),
                    () => { if (eq) return; if (owned) EquipGun(g.key); else BuyGun(g.key); });
            }
        }
        else
        {
            OutfitDef[] arr = Arr(tab);
            List<string> owned = Owned(tab);
            for (int i = 0; i < arr.Length; i++)
            {
                OutfitDef d = arr[i];
                bool has = owned.Contains(d.key), eq = Cur(tab) == d.key;
                string act = eq ? "裝備中" : has ? "裝備" : "買 💰"+d.price;
                int cat = tab;
                AddRow(itemList, d.name+"  ·  "+d.desc, act,
                    eq ? new Color(0.45f,0.9f,0.35f) : new Color(1f,0.82f,0.4f),
                    ItemIcon(cat, d.key, d.color),
                    () => { if (eq) return; if (has) EquipOutfit(cat,d.key); else BuyOutfit(cat,d.key); });
            }
        }
    }

    void AddRow(Transform parent, string label, string act, Color c, Texture2D icon, UnityEngine.Events.UnityAction cb)
    {
        GameObject row = NewPanel(parent, "Row", new Color(0.30f,0.18f,0.10f,0.92f),
            new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(530f,48f), Vector2.zero);
        RectTransform rt = (RectTransform)row.transform; rt.sizeDelta = new Vector2(530f,48f);
        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
        iconGO.transform.SetParent(row.transform, false);
        RectTransform ir = (RectTransform)iconGO.transform;
        ir.anchorMin = new Vector2(0f,0.5f); ir.anchorMax = new Vector2(0f,0.5f);
        ir.pivot = new Vector2(0f,0.5f); ir.sizeDelta = new Vector2(44f,44f);
        ir.anchoredPosition = new Vector2(8f,0f);
        iconGO.GetComponent<RawImage>().texture = icon;
        NewText(row.transform, "Label", label, 15, new Color(0.96f,0.86f,0.68f),
            new Vector2(0f,0.5f), new Vector2(0f,0.5f), new Vector2(300f,40f), new Vector2(60f,0f));
        Button b = NewButton(row.transform, "Action", act,
            new Vector2(1f,0.5f), new Vector2(1f,0.5f), new Vector2(130f,32f), new Vector2(-70f,0f));
        b.onClick.AddListener(cb);
        Text t = b.GetComponentInChildren<Text>(); if (t != null) t.color = c;
    }

    static Dictionary<string, Texture2D> iconCache = new Dictionary<string, Texture2D>();

    // 程序化商品小圖：按品類同款式畫出唔同輪廓，唔淨係換色
    static Texture2D ItemIcon(int cat, string key, Color col)
    {
        string ck = cat + "_" + key;
        Texture2D cached;
        if (iconCache.TryGetValue(ck, out cached) && cached != null) return cached;
        Color32[] px = new Color32[48*48];
        Color dark = new Color(0.13f,0.07f,0.04f,1f);
        Color trim = new Color(0.94f,0.82f,0.55f,1f);
        Color steel = new Color(0.92f,0.92f,0.95f,1f);
        System.Action<int,int,int,int,Color> f = (x,y,w,h,c) =>
        {
            Color32 cc = c;
            for (int yy=y; yy<y+h; yy++) { if (yy<0||yy>=48) continue;
                for (int xx=x; xx<x+w; xx++) { if (xx<0||xx>=48) continue; px[yy*48+xx] = cc; } }
        };
        System.Action<int,int,int,int> box = (x,y,w,h) => { f(x-1,y-1,w+2,h+2,dark); f(x,y,w,h,col); };
        System.Action ring = () => { f(14,20,20,3,col); f(14,27,20,3,col); f(14,20,3,10,col); f(31,20,3,10,col); };

        if (cat == 0)
        {
            if (key == "pistol") { box(6,24,28,6); box(28,10,8,17); f(15,23,8,9,steel); }
            else if (key == "shotgun") { box(3,27,36,5); box(9,13,12,16); box(32,22,5,7); }
            else if (key == "rifle") { box(2,28,40,4); box(11,14,13,16); box(17,35,11,5); }
            else { box(1,29,44,4); box(13,14,13,16); box(17,36,11,5); box(35,21,5,9); }
        }
        else if (cat == 1)
        {
            if (key == "none") ring();
            else
            {
                int bw = key=="brown"?42:36, ch = key=="white"?24:16;
                box((48-bw)/2,11,bw,5); box(24-11,16,22,ch);
                if (key=="black") { f(22,26,4,4,trim); f(20,28,8,1,trim); }
                if (key=="white") f(15,16,18,2,trim);
            }
        }
        else if (cat == 2)
        {
            box(13,8,22,28); box(4,18,9,16); box(35,18,9,16);
            if (key=="red") f(23,8,2,28,trim);
            if (key=="black") f(22,28,4,9,steel);
            if (key=="cream") { f(15,15,18,2,dark); f(15,20,18,2,dark); }
        }
        else if (cat == 3)
        {
            int lw = key=="black"?9:11;
            box(10,32,28,6); box(11,8,lw,25); box(26,8,lw,25);
            if (key=="denim") f(23,10,2,20,trim);
            if (key=="brown") f(10,30,28,2,trim);
            if (key=="white") f(23,10,2,20,dark);
        }
        else if (cat == 4)
        {
            int sh = key=="black"?25:19;
            box(11,14,11,sh); box(26,14,11,sh); box(7,7,17,9); box(23,7,17,9);
            if (key=="silver") { f(11,25,11,3,steel); f(26,25,11,3,steel); }
            if (key=="tan") { f(11,19,11,3,trim); f(26,19,11,3,trim); }
        }
        else if (cat == 5)
        {
            if (key == "none") ring();
            else
            {
                for (int y=16; y<34; y++)
                {
                    float t = (y-16f)/18f;
                    int hw = Mathf.RoundToInt(16f * Mathf.Sqrt(Mathf.Max(0f, 1f-t*t)));
                    f(24-hw,y,hw*2,1,col);
                }
                box(4,13,40,4);
                if (key=="iron") f(22,15,4,15,steel);
                if (key=="leather") { f(7,10,5,10,dark); f(36,10,5,10,dark); }
                if (key=="knight") { box(9,6,30,18); f(11,18,26,4,dark); f(22,34,4,8,new Color(0.80f,0.16f,0.10f,1f)); }
            }
        }
        Texture2D tex = new Texture2D(48,48,TextureFormat.RGBA32,false);
        tex.SetPixels32(px); tex.Apply(); tex.filterMode = FilterMode.Point;
        iconCache[ck] = tex;
        return tex;
    }

    static void ClearChildren(Transform t)
    {
        for (int i = t.childCount-1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(t.GetChild(i).gameObject);
            else DestroyImmediate(t.GetChild(i).gameObject);
        }
    }

    GameObject NewPanel(Transform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = aMin; r.anchorMax = aMax;
        r.pivot = new Vector2(aMax.x==1f?1f:aMax.x==0f?0f:0.5f, aMax.y==1f?1f:aMax.y==0f?0f:0.5f);
        r.sizeDelta = size; r.anchoredPosition = pos;
        g.GetComponent<Image>().color = color;
        return g;
    }
    Text NewText(Transform parent, string name, string content, int size, Color color,
                 Vector2? min=null, Vector2? max=null, Vector2? sz=null, Vector2? pos=null)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Text));
        g.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = min ?? new Vector2(0.5f,0.5f);
        r.anchorMax = max ?? r.anchorMin;
        r.pivot = new Vector2(r.anchorMax.x==1f?1f:r.anchorMax.x==0f?0f:0.5f, r.anchorMax.y==1f?1f:r.anchorMax.y==0f?0f:0.5f);
        r.sizeDelta = sz ?? new Vector2(200f,32f);
        r.anchoredPosition = pos ?? Vector2.zero;
        Text t = g.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.color = color; t.text = content;
        t.alignment = TextAnchor.MiddleCenter;
        return t;
    }
    Button NewButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos)
    {
        GameObject g = NewPanel(parent, name, new Color(0.38f,0.22f,0.11f,0.98f), aMin, aMax, size, pos);
        Button b = g.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(1.2f,1.1f,0.9f);
        cb.pressedColor = new Color(0.8f,0.7f,0.6f); b.colors = cb;
        NewText(g.transform, "Label", label, 15, new Color(1f,0.9f,0.66f));
        return b;
    }
    Transform NewList(Transform parent, string name, Vector2 pos)
    {
        GameObject g = NewPanel(parent, name, new Color(0f,0f,0f,0f),
            new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(560f,300f), pos);
        VerticalLayoutGroup vlg = g.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 5f; vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlHeight = false; vlg.childControlWidth = false;
        vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = false;
        vlg.padding = new RectOffset(0,0,0,0);
        return g.transform;
    }
}
