using UnityEngine;

// 升级机制：每赢一局给经验，打完一关（第7局）再给过关奖励；
// 经验满就升级，等级无上限，每升一级队伍血量上限 +HP_PER_LEVEL。
// 等级和经验独立存档，不重置关卡进度。
public static class SanguoProgress
{
    public const string LEVEL_KEY = "sg_orb_level_v1";
    public const string XP_KEY = "sg_orb_xp_v1";

    public const int BASE_HP = 2400;
    // 每级血上限加幅提高：配合敌方攻防递增，必须升级血条先扛得住后期关卡
    public const int HP_PER_LEVEL = 480;

    public static int Level
    {
        get { return Mathf.Max(1, PlayerPrefs.GetInt(LEVEL_KEY, 1)); }
        set { PlayerPrefs.SetInt(LEVEL_KEY, Mathf.Max(1, value)); }
    }

    public static int Xp
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(XP_KEY, 0), 0, int.MaxValue); }
        set { PlayerPrefs.SetInt(XP_KEY, Mathf.Clamp(value, 0, int.MaxValue)); }
    }

    // 升级所需经验：Lv1=140 / Lv2=238 / Lv3=354 / Lv4=488 ... 不设上限
    public static int XpNeed(int level)
    {
        int n = Mathf.Max(1, level) - 1;
        return 140 + n * 90 + n * n * 8;
    }

    public static int MaxHP(int level)
    {
        int n = Mathf.Max(1, level) - 1;
        return BASE_HP + n * HP_PER_LEVEL;
    }

    // 每局经验：小兵 < 副将 < 主帅
    public static int XpForSub(int stage, int sub)
    {
        int s = Mathf.Clamp(stage, 0, SanguoStages.STAGES - 1);
        if (SanguoStages.IsBoss(sub)) return 90 + s * 10;
        if (SanguoStages.IsSoldier(sub)) return 28 + s * 5;
        return 42 + s * 6;
    }

    // 整关通关额外奖励（第7局胜利时一并发）
    public static int XpClearStage(int stage)
    {
        return 120 + Mathf.Clamp(stage, 0, SanguoStages.STAGES - 1) * 20;
    }

    // 结算经验返回升级次数；等级与经验直接写回 PlayerPrefs
    public static int Grant(int xpGain)
    {
        int level = Level;
        int xp = Xp + Mathf.Max(0, xpGain);
        int ups = 0;
        while (xp >= XpNeed(level))
        {
            xp -= XpNeed(level);
            level++;
            ups++;
            if (ups > 100000) break; // 极端异常保护，正常游玩不可能触及
        }
        Level = level;
        Xp = xp;
        PlayerPrefs.Save();
        return ups;
    }
}
