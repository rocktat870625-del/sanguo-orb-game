using UnityEngine;

// 武将卡牌系统：全 52 位武将（我方 5 位 + 敌方 47 位）都有机会掉落/抽到。
// - Boss（每关第7局）胜利纯随机掉落，35% 概率，不设保底。
// - 商店用「将魂」抽卡；每局给将魂，Boss 额外给。
// - 合成：初始 Lv1 / 1 张；Lv N → Lv N+1 消耗 N 张同名卡（无上限）。
// - 每张卡按身份给攻击加成：我方 12%/级、敌方主帅 10%/级、副将 6%/级、小兵 3%/级。
public static class SanguoCards
{
    public const string CARD_KEY = "sg_orb_cards_v2";
    public const string SOUL_KEY = "sg_orb_souls_v2";

    public const int OUR_COUNT = 5;
    public static readonly int CARD_COUNT = OUR_COUNT + SanguoStages.NAMES.Length;

    public static readonly string[] OUR_NAMES = { "赵云", "关羽", "张飞", "黄忠", "马超" };
    public static readonly string[] OUR_ARTS = {
        "fb_zhaoyun", "fb_guanyu", "fb_zhangfei", "fb_huangzhong", "fb_machao"
    };
    static readonly int[] OUR_ELEMENT = { 3, 2, 0, 1, 4 };

    public static readonly string[] NAMES = BuildNames();
    public static readonly string[] ARTS = BuildArts();
    public static readonly int[] ELEMENT = BuildElements();
    public static readonly int[] BONUS = BuildBonus();   // 每级攻击加成百分点
    public static readonly string[] ROLE = BuildRoles();
    public static readonly string[] RARITY = BuildRarity();

    static string[] BuildNames()
    {
        var a = new string[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = OUR_NAMES[i];
        for (int i = 0; i < SanguoStages.NAMES.Length; i++) a[OUR_COUNT + i] = SanguoStages.NAMES[i];
        return a;
    }

    static string[] BuildArts()
    {
        var a = new string[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = OUR_ARTS[i];
        for (int i = 0; i < SanguoStages.ARTS.Length; i++) a[OUR_COUNT + i] = SanguoStages.ARTS[i];
        return a;
    }

    // 敌方按战役归属元素：官渡→火(0)，赤壁→水(1)，夷陵→木(2)；主帅/吕布给全队
    static int EnemyKind(int h)
    {
        if (h == 46) return 3;
        if (h >= 42 || h >= 27 && h <= 30 || h >= 13 && h <= 15) return 3;
        if (h <= 3 || h >= 4 && h <= 10) return 0;
        if (h >= 16 && h <= 26) return 1;
        return 2;
    }

    static int[] BuildElements()
    {
        var a = new int[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = OUR_ELEMENT[i];
        for (int i = 0; i < SanguoStages.NAMES.Length; i++)
        {
            int k = EnemyKind(i);
            a[OUR_COUNT + i] = k == 3 ? -1 : k;
        }
        return a;
    }

    static int[] BuildBonus()
    {
        var a = new int[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = 12;
        for (int i = 0; i < SanguoStages.NAMES.Length; i++)
        {
            int h = i;
            if (h == 46 || h >= 42 || h >= 27 && h <= 30 || h >= 13 && h <= 15) a[OUR_COUNT + h] = 10;
            else if (h >= 4 && h <= 10 || h >= 20 && h <= 26 || h >= 35 && h <= 41) a[OUR_COUNT + h] = 6;
            else a[OUR_COUNT + h] = 3;
        }
        return a;
    }

    static string[] BuildRoles()
    {
        var a = new string[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = "我方 · " + OUR_NAMES[i];
        string[] enemy = {
            "袁军·小兵", "袁军·副将", "袁军·主帅",
            "曹军·小兵", "曹军·副将", "曹军·主帅",
            "吴军·小兵", "吴军·副将", "吴军·主帅", "群雄·主帅"
        };
        for (int i = 0; i < SanguoStages.NAMES.Length; i++)
        {
            int idx;
            if (i >= 45) idx = 9;
            else if (i >= 42) idx = 8;
            else if (i >= 35) idx = 7;
            else if (i >= 31) idx = 6;
            else if (i >= 27) idx = 5;
            else if (i >= 20) idx = 4;
            else if (i >= 16) idx = 3;
            else if (i >= 11) idx = 2;
            else if (i >= 4) idx = 1;
            else idx = 0;
            a[OUR_COUNT + i] = enemy[idx];
        }
        return a;
    }

    // 0 普通(小兵) / 1 精良(副将) / 2 史诗(主帅) / 3 传说(我方)
    static string[] BuildRarity()
    {
        var a = new string[CARD_COUNT];
        for (int i = 0; i < OUR_COUNT; i++) a[i] = "传说";
        for (int i = 0; i < SanguoStages.NAMES.Length; i++)
        {
            int h = i;
            bool boss = h == 46 || h >= 42 || h >= 27 && h <= 30 || h >= 13 && h <= 15;
            bool deputy = h >= 4 && h <= 10 || h >= 20 && h <= 26 || h >= 35 && h <= 41;
            a[OUR_COUNT + h] = boss ? "史诗" : (deputy ? "精良" : "普通");
        }
        return a;
    }

    public const int DRAW_ONE = 100;
    public const int DRAW_TEN = 1000;
    public const int DRAW_GRANT_TEN = 12;   // 十连 10 送 2，实发 12 张
    public const float BOSS_DROP_RATE = 0.35f;

    // 掉落/抽卡权重：小兵 6、副将 3、主帅 1、我方 4
    static int Weight(int id)
    {
        if (id < OUR_COUNT) return 4;
        int h = id - OUR_COUNT;
        if (EnemyKind(h) == 3) return 1;
        if (h <= 3 || h >= 16 && h <= 19 || h >= 31 && h <= 34) return 6;
        return 3;
    }

    static int TotalWeight()
    {
        int t = 0;
        for (int i = 0; i < CARD_COUNT; i++) t += Weight(i);
        return t;
    }

    static int RandomCard()
    {
        int roll = Random.Range(0, TotalWeight());
        for (int i = 0; i < CARD_COUNT; i++)
        {
            roll -= Weight(i);
            if (roll < 0) return i;
        }
        return CARD_COUNT - 1;
    }

    static string Raw() { return PlayerPrefs.GetString(CARD_KEY, ""); }

    static int Field(int id, int index)
    {
        if (id < 0 || id >= CARD_COUNT) return 1;
        string raw = Raw();
        if (string.IsNullOrEmpty(raw)) return 1;
        string[] parts = raw.Split('|');
        if (id >= parts.Length) return 1;
        string[] kv = parts[id].Split(',');
        if (kv.Length < 2) return 1;
        int v;
        if (!int.TryParse(kv[index], out v)) return 1;
        return index == 0 ? Mathf.Max(1, v) : Mathf.Max(0, v);
    }

    static void SaveAll(int[] levels, int[] counts)
    {
        string[] parts = new string[CARD_COUNT];
        for (int i = 0; i < CARD_COUNT; i++) parts[i] = levels[i] + "," + counts[i];
        PlayerPrefs.SetString(CARD_KEY, string.Join("|", parts));
        PlayerPrefs.Save();
    }

    public static int Level(int id) { return Field(id, 0); }
    public static int Count(int id) { return Field(id, 1); }

    public static void SetCard(int id, int level, int count)
    {
        if (id < 0 || id >= CARD_COUNT) return;
        int[] lv = new int[CARD_COUNT], ct = new int[CARD_COUNT];
        for (int i = 0; i < CARD_COUNT; i++) { lv[i] = Level(i); ct[i] = Count(i); }
        lv[id] = Mathf.Max(1, level);
        ct[id] = Mathf.Max(0, count);
        SaveAll(lv, ct);
    }

    public static int Need(int id) { return Level(id); }
    public static bool CanFuse(int id) { return id >= 0 && id < CARD_COUNT && Count(id) >= Need(id); }

    // 卖卡：按知名度（稀有度）定价，再乘卡牌等级（实力）。等级与持有数分别存档。
    // 普通 25 / 精良 60 / 史诗 140 / 传说 300，等级越高卖价越高。
    public static int SellBase(int id)
    {
        if (id < 0 || id >= CARD_COUNT) return 0;
        string r = RARITY[id];
        if (r == "传说") return 300;
        if (r == "史诗") return 140;
        if (r == "精良") return 60;
        return 25;
    }

    public static int SellPrice(int id)
    {
        if (id < 0 || id >= CARD_COUNT) return 0;
        return SellBase(id) * Mathf.Max(1, Level(id));
    }

    public static bool CanSell(int id) { return id >= 0 && id < CARD_COUNT && Count(id) >= 1; }

    // 卖出 1 张，返回所得将魂；0 表示不可卖
    public static int Sell(int id)
    {
        if (!CanSell(id)) return 0;
        int price = SellPrice(id);
        SetCard(id, Level(id), Count(id) - 1);
        AddSouls(price);
        return price;
    }

    public static bool Fuse(int id)
    {
        if (!CanFuse(id)) return false;
        SetCard(id, Level(id) + 1, Count(id) - Need(id));
        return true;
    }

    public static int Souls
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(SOUL_KEY, 0)); }
        set { PlayerPrefs.SetInt(SOUL_KEY, Mathf.Max(0, value)); }
    }

    public static void AddSouls(int n)
    {
        Souls = Mathf.Clamp(Souls + n, 0, int.MaxValue);
        PlayerPrefs.Save();
    }

    public static int WinSouls(int stage, int sub)
    {
        int s = Mathf.Clamp(stage, 0, SanguoStages.STAGES - 1);
        int gain = 20 + s * 2;
        if (SanguoStages.IsBoss(sub)) gain += 80 + s * 4;
        AddSouls(gain);
        return gain;
    }

    // Boss 纯随机掉落：返回卡牌 id，-1 表示没掉（35% 概率，无保底）
    public static int BossDrop(int stage)
    {
        if (Random.value >= BOSS_DROP_RATE) return -1;
        int id = RandomCard();
        SetCard(id, Level(id), Count(id) + 1);
        return id;
    }

    public static bool CanDraw(int times) { return Souls >= (times >= 10 ? DRAW_TEN : DRAW_ONE * times); }

    public static int Draw(int times)
    {
        times = Mathf.Max(1, times);
        int cost = times >= 10 ? DRAW_TEN : DRAW_ONE * times;
        if (Souls < cost) return 0;
        AddSouls(-cost);
        // 十连 10 送 2，实发 12 张
        int grant = times >= 10 ? DRAW_GRANT_TEN : times;
        return GrantRandom(grant);
    }

    public static int GrantRandom(int times)
    {
        for (int k = 0; k < times; k++)
        {
            int id = RandomCard();
            SetCard(id, Level(id), Count(id) + 1);
        }
        return times;
    }

    public static float HeroMul(int element)
    {
        float m = 1f;
        for (int i = 0; i < CARD_COUNT; i++)
            if (ELEMENT[i] == -1 || ELEMENT[i] == element) m += BONUS[i] * 0.01f * (Level(i) - 1);
        return m;
    }

    public static string BonusText(int id)
    {
        if (id < 0 || id >= CARD_COUNT) return "";
        int lv = Level(id);
        return "Lv." + lv + "  攻 +" + ((lv - 1) * BONUS[id]) + "%";
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(CARD_KEY);
        PlayerPrefs.DeleteKey(SOUL_KEY);
        PlayerPrefs.Save();
    }
}
