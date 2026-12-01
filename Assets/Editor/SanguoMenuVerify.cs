#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// 验证主画面 / 关卡选择打勾 / 金币充值与兑换闭环。
public static class SanguoMenuVerify
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    static int fails = 0;

    static void Check(bool ok, string msg)
    {
        if (ok) Debug.Log("MENU OK: " + msg);
        else { Debug.LogError("MENU FAIL: " + msg); fails++; }
    }

    public static void Verify()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var menu = Object.FindObjectOfType<SanguoMainMenu>(true);
        var shop = Object.FindObjectOfType<SanguoCardShop>(true);
        var rc = Object.FindObjectOfType<SanguoRecharge>(true);
        var game = Object.FindObjectOfType<SanguoOrbGame>(true);
        Check(menu != null, "主画面组件存在");
        Check(shop != null, "商店组件存在");
        Check(rc != null, "充值组件存在");
        Check(game != null, "游戏组件存在");
        if (menu == null || rc == null || shop == null) { Debug.LogError("=== MENU VERIFY ABORT ==="); return; }
        Check(menu.stageButtons.Length == SanguoStages.STAGES, "关卡按钮数=30");
        Check(rc.tierBtns.Length == SanguoRecharge.PRICE.Length, "充值档位数匹配");

        // 关卡打勾逻辑：进度 = 2 关全清 = 14 小关
        PlayerPrefs.SetInt(SanguoStages.SAVE_KEY, 14);
        menu.OpenStageSelect();
        string l0 = menu.stageLabels[0] != null ? menu.stageLabels[0].text : "";
        string l1 = menu.stageLabels[1] != null ? menu.stageLabels[1].text : "";
        string l2 = menu.stageLabels[2] != null ? menu.stageLabels[2].text : "";
        Check(l0.Contains("✓"), "第1关已完成打勾: " + l0.Replace("\n","/"));
        Check(l1.Contains("✓"), "第2关已完成打勾: " + l1.Replace("\n","/"));
        Check(!l2.Contains("✓") && !l2.Contains("锁"), "第3关已解锁未完成: " + l2.Replace("\n","/"));
        Check(menu.stageButtons[0].interactable && menu.stageButtons[2].interactable, "前3关可点");
        PlayerPrefs.SetInt(SanguoStages.SAVE_KEY, 0);

        // 金币充值闭环
        SanguoWallet.ResetAll();
        SanguoCards.ResetAll();
        int g0 = SanguoWallet.Gold;
        SanguoWallet.AddGold(SanguoRecharge.COINS[3]); // 128 元档 = 1280 金币
        Check(g0 == 0 && SanguoWallet.Gold == SanguoRecharge.COINS[3], "充值128元到账1280金币");
        int souls0 = SanguoCards.Souls;
        int got = SanguoWallet.Exchange(100);
        Check(got == 100 * SanguoWallet.GOLD_TO_SOUL, "100金币兑换将魂=" + got);
        Check(SanguoCards.Souls == souls0 + got, "将魂已入账");
        Check(SanguoWallet.Gold == SanguoRecharge.COINS[3] - 100, "金币已扣除");
        Check(!SanguoWallet.CanExchange(99999), "金币不足拒绝兑换");

        // 档位递增合理性
        bool inc = true;
        for (int i = 1; i < SanguoRecharge.PRICE.Length; i++)
            if (SanguoRecharge.PRICE[i] <= SanguoRecharge.PRICE[i-1] || SanguoRecharge.COINS[i] <= SanguoRecharge.COINS[i-1]) inc = false;
        Check(inc, "充值档位价格与金币递增");

        SanguoWallet.ResetAll();
        SanguoCards.ResetAll();
        menu.ShowMainMenu();
        Debug.Log(fails == 0 ? "=== MENU VERIFY PASS ===" : ("=== MENU VERIFY FAIL=" + fails + " ==="));
    }
}
#endif
