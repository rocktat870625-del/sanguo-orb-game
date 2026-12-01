using UnityEngine;

// 30 关战役表：官渡之战(1-10) / 赤壁之战(11-20) / 夷陵之战(21-30)
// 每关 7 小关：第 1-2 局打无名小兵，第 3-6 局打副将（知名度低），第 7 局为主帅（知名度较高）。
// 第 6 关额外插入濮阳城吕布主帅战；全部通关后最终 Boss 曹操。
public static class SanguoStages
{
    public const int STAGES = 30;
    public const int SUBS = 7;
    public const int BOSS_SUB = 6;
    public const int SOLDIER_SUBS = 2;

    // ---------------- 角色总表（顺序 = 索引，立绘同名 fb_*.png） ----------------
    // 官渡 0-15：小兵 0-3 / 副将 4-10 / 主帅 11-15
    // 赤壁 16-30：小兵 16-19 / 副将 20-26 / 主帅 27-30
    // 夷陵 31-45：小兵 31-34 / 副将 35-41 / 主帅 42-45
    public static readonly string[] NAMES = {
        // 官渡 · 袁军小兵
        "袁军都伯", "袁军戟士", "袁军弩手", "袁军什长",
        // 官渡 · 袁军副将
        "淳于琼", "蒋奇", "眭元进", "韩猛", "王摩", "尹楷", "吕威璜",
        // 官渡 · 主帅
        "颜良", "文丑", "张郃", "高览", "袁绍",

        // 赤壁 · 曹军小兵
        "曹军屯长", "曹军弓手", "曹军水卒", "曹军持盾",
        // 赤壁 · 曹军副将
        "蔡瑁", "张允", "焦触", "张南", "吕虔", "牛金", "王威",
        // 赤壁 · 主帅
        "夏侯惇", "张辽", "曹仁", "周瑜",

        // 夷陵 · 吴军小兵
        "吴军水卒", "吴军刀盾", "吴军弓手", "吴军藤牌",
        // 夷陵 · 吴军副将
        "韩当", "周泰", "潘璋", "徐盛", "丁奉", "步骘", "骆统",
        // 夷陵 · 主帅
        "朱然", "陆逊", "孙桓", "曹操",

        // 特别战役 · 濮阳城主帅（第 6 关第 7 局）
        "吕布"
    };

    // 立绘文件名（与 NAMES 一一对应）
    public static readonly string[] ARTS = {
        "fb_yuan_dubo", "fb_yuan_jishi", "fb_yuan_nushou", "fb_yuan_shizhang",
        "fb_chunyuqiong", "fb_jiangqi", "fb_suiyuanjin", "fb_hanmeng", "fb_wangmo", "fb_yinkai", "fb_lvweihuang",
        "fb_yanliang", "fb_wenchou", "fb_zhanghe", "fb_gaolan", "fb_yuanshao",

        "fb_cao_tunzhang", "fb_cao_gongshou", "fb_cao_shuizu", "fb_cao_chidun",
        "fb_caimao", "fb_zhangyun", "fb_jiaochu", "fb_zhangnan", "fb_lvqian", "fb_niujin", "fb_wangwei",
        "fb_xiahou", "fb_zhangliao", "fb_caoren", "fb_zhouyu",

        "fb_wu_shuizu", "fb_wu_daodun", "fb_wu_gongshou", "fb_wu_tengpai",
        "fb_handang", "fb_zhoutai", "fb_panzhang", "fb_xusheng", "fb_dingfeng", "fb_buzhi", "fb_luotong",
        "fb_zhuran", "fb_luxun", "fb_sunhuan", "fb_caocao",

        "fb_lvbu"
    };

    // 战役名
    public static readonly string[] BATTLES = { "官渡之战", "赤壁之战", "夷陵之战" };

    // 每篇小兵池（第 1、2 局按关数轮换）
    static readonly int[][] SOLDIERS = {
        new[] { 0, 1, 2, 3 },
        new[] { 16, 17, 18, 19 },
        new[] { 31, 32, 33, 34 }
    };

    // 每篇副将池（第 3-6 局轮换）
    static readonly int[][] POOLS = {
        new[] { 4, 5, 6, 7, 8, 9, 10 },
        new[] { 20, 21, 22, 23, 24, 25, 26 },
        new[] { 35, 36, 37, 38, 39, 40, 41 }
    };

    // 30 关：关卡名
    static readonly string[] STAGE_NAMES = {
        "白马坡", "延津渡", "乌巢劫粮", "阳武对垒", "官渡前哨",
        "濮阳城", "漳水夜袭", "邺城驰援", "袁营决战", "官渡大捷",
        "夏口集结", "樊口江防", "赤壁前哨", "乌林水寨", "连环战船",
        "东风祭坛", "华容古道", "江陵争夺", "南郡攻防", "赤壁烽火",
        "夷陵前哨", "巫县险道", "秭归江畔", "猇亭对阵", "连营七百",
        "白帝城下", "永安宫", "西陵峡", "川口决战", "邺城终局"
    };

    // 主帅索引：每关第 7 局，名气逐级抬升
    static readonly int[] BOSSES = {
        11, 12, 11, 12, 13, 46, 14, 14, 15, 15,
        27, 28, 27, 28, 29, 29, 28, 28, 27, 30,
        42, 43, 43, 44, 43, 44, 43, 43, 43, 45
    };

    public static int BattleOf(int stage) { return Mathf.Clamp(stage / 10, 0, 2); }
    public static string StageName(int stage) { return STAGE_NAMES[Mathf.Clamp(stage, 0, STAGES - 1)]; }
    public static int BossOf(int stage) { return BOSSES[Mathf.Clamp(stage, 0, STAGES - 1)]; }
    public static string BattleName(int stage) { return BATTLES[BattleOf(stage)]; }
    public static string NameOf(int hero) { return NAMES[Mathf.Clamp(hero, 0, NAMES.Length - 1)]; }

    // 主线敌将五行属性（0金 1木 2水 3火 4土），按角色索引轮换，令每位敌将都有代表色。
    // 立绘衣着与背景会偏向该色（例如水属性偏蓝），与五行副本用同一套颜色。
    public static int ElementOf(int hero) { return ((hero % 5) + 5) % 5; }
    public static UnityEngine.Color ElementColor(int hero)
    {
        return SanguoElements.COLORS[Mathf.Clamp(ElementOf(hero), 0, 4)];
    }

    // 身份：0 小兵 / 1 副将 / 2 主帅
    public static int RankOf(int sub)
    {
        if (sub >= BOSS_SUB) return 2;
        return sub < SOLDIER_SUBS ? 0 : 1;
    }
    public static string RankName(int sub)
    {
        int r = RankOf(sub);
        return r == 2 ? "主帅" : (r == 0 ? "小兵" : "副将");
    }

    // 第 1-2 局：本篇小兵池轮换；第 3-6 局：本篇副将池轮换；第 7 局：主帅
    public static int HeroOfSub(int stage, int sub)
    {
        int s = Mathf.Clamp(stage, 0, STAGES - 1);
        int b = BattleOf(s);
        if (sub >= BOSS_SUB) return BossOf(s);

        if (sub < SOLDIER_SUBS)
        {
            int[] soldiers = SOLDIERS[b];
            return soldiers[((s * SOLDIER_SUBS + sub) % soldiers.Length + soldiers.Length) % soldiers.Length];
        }

        int[] pool = POOLS[b];
        int k = (s * 3 + (sub - SOLDIER_SUBS)) % pool.Length;
        return pool[(k + pool.Length) % pool.Length];
    }

    public static bool IsBoss(int sub) { return sub >= BOSS_SUB; }
    public static bool IsSoldier(int sub) { return sub < SOLDIER_SUBS; }

    // 难度递增（重要设计）：每通关一关，下一关敌方攻击力与防御力都提高；
    // 第 15 关（index 14）起攻防再「明显跳升」，逼玩家提升卡牌合成级数与队伍血条等级先有机会通关。
    // 小兵偏弱、副将常规、主帅第 7 局血量 ×1.7、攻击 +55、CD 2。
    public static void Stats(int stage, int sub, out int hp, out int atk, out int def, out int cd)
    {
        int s = Mathf.Clamp(stage, 0, STAGES - 1);
        int baseHP = 900 + s * 190;
        int rank = RankOf(sub);
        if (rank == 2) hp = Mathf.RoundToInt(baseHP * 1.7f);
        else if (rank == 0) hp = Mathf.RoundToInt(baseHP * (0.30f + 0.06f * sub));
        else hp = Mathf.RoundToInt(baseHP * (0.42f + 0.07f * (sub - SOLDIER_SUBS)));

        atk = 70 + s * 11 + sub * 2;
        if (rank == 2) atk += 55;
        else if (rank == 0) atk -= 12;

        // 防御力：随关数递增；第 15 关起额外跳升（每关再多 +14，攻击每关再多 +22）
        def = 18 + s * 6;
        if (s >= 14)
        {
            int k = s - 13;
            atk += k * 22;
            def += k * 14;
            hp = Mathf.RoundToInt(hp * (1f + k * 0.06f));
        }
        cd = rank == 2 ? 2 : 3;

        // 吕布是额外插入的猛将主帅，数值再抬一档，突出这一场
        if (rank == 2 && HeroOfSub(s, sub) == 46)
        {
            hp = Mathf.RoundToInt(hp * 1.18f);
            atk += 25;
        }
    }

    // 兼容旧调用（不取防御力）
    public static void Stats(int stage, int sub, out int hp, out int atk, out int cd)
    {
        int def;
        Stats(stage, sub, out hp, out atk, out def, out cd);
    }

    // 存档 key：已清掉的小关总数（0..210）
    public const string SAVE_KEY = "sg_orb_progress_v1";
}
