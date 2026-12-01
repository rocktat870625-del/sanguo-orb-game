using UnityEngine;

// 金币：充值获得的通用货币（将魂仍由通关产出，用于抽卡）。
// 金币可在充值面板按比例兑换将魂，形成「充值买金币 -> 换将魂 -> 抽卡」的闭环。
public static class SanguoWallet
{
    public const string GOLD_KEY = "sg_orb_gold_v1";

    public static int Gold
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(GOLD_KEY, 0)); }
        set { PlayerPrefs.SetInt(GOLD_KEY, Mathf.Max(0, value)); }
    }

    public static void AddGold(int n)
    {
        Gold = Mathf.Clamp(Gold + n, 0, int.MaxValue);
        PlayerPrefs.Save();
    }

    // 金币兑换将魂比例：1 金币 = 10 将魂
    public const int GOLD_TO_SOUL = 10;

    public static bool CanExchange(int gold) { return gold > 0 && Gold >= gold; }

    public static int Exchange(int gold)
    {
        if (!CanExchange(gold)) return 0;
        AddGold(-gold);
        int souls = gold * GOLD_TO_SOUL;
        SanguoCards.AddSouls(souls);
        return souls;
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(GOLD_KEY);
        PlayerPrefs.Save();
    }
}
