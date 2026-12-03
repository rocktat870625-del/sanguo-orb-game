using UnityEngine;
using System;

// ============================================================
// 五行副本 —— 金木水火土
// 结构：一个副本共 10 局，第 10 局为主帅 Boss（对应主线的「最后一局主帅」）。
// 元素按局轮换：第1金 第2木 第3水 第4火 第5土 第6金 第7木 第8水 第9火 第10土(Boss)。
// 相克链：金克木、木克土、土克水、水克火、火克金。
// 规则：只有「对应元素」或「相克元素」的我方武将才能对守将造成伤害；其余武将伤害 0。
//       不合属性的消除仍计入 combo、仍可加血，只是不能发动攻击。
// 收益：副本以掉落金钱（将魂）为主；仅第 10 局 Boss 有机会随机掉落武将卡。
// 限制：每天最多挑战 5 次，按本机日期自动重置。
// 阵容：赵云金 / 关羽木 / 张飞火 / 黄忠水 / 马超土。
// ============================================================
public static class SanguoElements
{
    public const string SAVE_KEY = "sg_orb_dungeon_v1";
    public const string DAILY_KEY = "sg_orb_dungeon_daily_v1";
    public const int DAILY_LIMIT = 5;
    public const int ELEMENT_COUNT = 5;
    public static readonly string[] ELEMENTS = { "金", "木", "水", "火", "土" };
    // 五行对应的珠色俗称，用于敌方旁述（例如「水」克「火」，火珠即红色）。
    public static readonly string[] COLOR_NAMES = { "黄", "绿", "蓝", "红", "紫" };
    // 与六色珠同一套色相：金亮黄、木翠绿、水宝蓝、火烈红、土深紫。
    // 敌将立绘/背景按此上色，例如水属性就明显偏蓝。
    public static readonly Color[] COLORS = {
        new Color(1.00f,0.78f,0.05f),  // 金
        new Color(0.05f,0.72f,0.32f),  // 木
        new Color(0.06f,0.36f,0.96f),  // 水
        new Color(0.94f,0.11f,0.08f),  // 火
        new Color(0.44f,0.18f,0.70f)   // 土
    };

    // 温和版五行色：高亮度、低饱和，专门畀敌将立绘染色用。
    // 原本嘅宝蓝/烈红太浓，染落去会压死立绘暗部、睇唔到武将轮廓；
    // 呢组色染 45% 之后只系淡淡一层属性色，人物甲胄同轮廓依然清楚。
    public static readonly Color[] SOFT_COLORS = {
        new Color(0.98f,0.86f,0.48f),  // 金 · 暖黄
        new Color(0.54f,0.84f,0.60f),  // 木 · 柔绿
        new Color(0.52f,0.74f,0.96f),  // 水 · 柔蓝（唔再荧光蓝）
        new Color(0.96f,0.60f,0.52f),  // 火 · 柔红
        new Color(0.74f,0.60f,0.90f)   // 土 · 柔紫
    };

    // BEATS[e] = e 所克制的元素：金0→木1、木1→土4、水2→火3、火3→金0、土4→水2
    static readonly int[] BEATS = { 1, 4, 3, 0, 2 };
    public static int Beats(int e) { return e >= 0 && e < 5 ? BEATS[e] : -1; }

    // COUNTER[e] = 边个属性克 e（即打 e 有加成嘅属性）：金←火、木←金、水←土、火←水、土←木
    static readonly int[] COUNTER = { 3, 0, 4, 2, 1 };
    public static int CounterOf(int e) { return e >= 0 && e < 5 ? COUNTER[e] : -1; }

    // 玩家喺副本入口自己拣嘅主属性（0金 1木 2水 3火 4土）；成个副本 10 局都系呢个属性。
    static int selectedElement = 0;
    public static int SelectedElement
    {
        get { return Mathf.Clamp(selectedElement, 0, 4); }
        set { selectedElement = Mathf.Clamp(value, 0, 4); }
    }

    // 我方五位武将的五行
    public static readonly int[] HERO_ELEMENT = { 0, 1, 3, 2, 4 };

    // 是否可攻击：对应元素（相同）或相克元素（我克敌）
    public static bool CanAttack(int heroElem, int enemyElem)
    {
        if (heroElem < 0 || heroElem >= 5 || enemyElem < 0 || enemyElem >= 5) return false;
        return heroElem == enemyElem || BEATS[heroElem] == enemyElem;
    }

    // 一个副本，共 10 局；第 10 局（索引 9）为 Boss
    public const int STAGES = 1;
    public const int SUBS = 10;
    public const int BOSS_SUB = SUBS - 1;
    public static bool IsBoss(int sub) { return sub >= BOSS_SUB; }

    // 元素由玩家喺副本入口自己拣（SelectedElement），成个副本 10 局统一属性；
    // 未拣过（默认 0）就系金行。第 10 局 Boss 同为呢个属性。
    public static int EnemyElement(int sub) { return SelectedElement; }

    // 守将立绘借用现有敌将：金→吕布 木→周瑜 水→张辽 火→颜良 土→袁绍；Boss 第10局固定土行曹操
    static readonly int[] PORTRAIT = { 46, 30, 7, 3, 15 };
    public static int Portrait(int sub) { return IsBoss(sub) ? 45 : PORTRAIT[EnemyElement(sub)]; }
    public static string EnemyName(int sub)
    {
        int e = EnemyElement(sub);
        return IsBoss(sub) ? "五行大将 · 曹操" : ELEMENTS[e] + "行守将";
    }
    public static string StageName(int sub)
    {
        string[] places = { "金銮殿", "木鹿寨", "水镜湖", "火焰阵", "土城墙" };
        return IsBoss(sub) ? "五行阵 · 终局" : places[EnemyElement(sub)];
    }

    // 副本难度：随局数递增，第 5 局起明显提高，第 10 局 Boss 再跳一档
    public static void Stats(int sub, out int hp, out int atk, out int def, out int cd)
    {
        int r = Mathf.Clamp(sub, 0, SUBS - 1);
        hp = 1500 + r * 460;
        atk = 140 + r * 28;
        def = 25 + r * 14;
        if (r >= 5)
        {
            int k = r - 4;
            hp += k * 260;
            atk += k * 30;
            def += k * 24;
        }
        if (IsBoss(r))
        {
            hp = Mathf.RoundToInt(hp * 1.6f);
            atk += 120;
            def += 60;
        }
        cd = IsBoss(r) ? 2 : 3;
    }
    // 兼容旧签名（stage 忽略）
    public static void Stats(int stage, int sub, out int hp, out int atk, out int def, out int cd)
    {
        Stats(sub, out hp, out atk, out def, out cd);
    }

    // 副本主打金钱（将魂）：每局按局数给，Boss 额外多发
    public static int Money(int sub)
    {
        int r = Mathf.Clamp(sub, 0, SUBS - 1);
        return 60 + r * 18 + (IsBoss(r) ? 300 : 0);
    }
    public static int ClearReward(int sub) { return Money(sub); }

    // 已通关局数 0..10
    public static int Progress
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(SAVE_KEY, 0), 0, SUBS); }
        set { PlayerPrefs.SetInt(SAVE_KEY, Mathf.Clamp(value, 0, SUBS)); PlayerPrefs.Save(); }
    }

    // ---- 每日挑战次数（按本机日期重置）----
    static string Today() { return DateTime.Now.ToString("yyyy-MM-dd"); }

    public static int TodayUsed
    {
        get
        {
            string raw = PlayerPrefs.GetString(DAILY_KEY, "");
            string[] p = raw.Split('|');
            if (p.Length < 2 || p[0] != Today()) return 0;
            int v;
            return int.TryParse(p[1], out v) ? Mathf.Clamp(v, 0, DAILY_LIMIT) : 0;
        }
    }
    public static int LeftToday { get { return Mathf.Max(0, DAILY_LIMIT - TodayUsed); } }
    public static bool CanChallenge { get { return LeftToday > 0; } }

    // 消耗一次挑战次数，返回是否成功
    public static bool UseChallenge()
    {
        if (!CanChallenge) return false;
        PlayerPrefs.SetString(DAILY_KEY, Today() + "|" + (TodayUsed + 1));
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetDaily() { PlayerPrefs.DeleteKey(DAILY_KEY); PlayerPrefs.Save(); }
    public static void Reset() { PlayerPrefs.DeleteKey(SAVE_KEY); PlayerPrefs.Save(); }
}
