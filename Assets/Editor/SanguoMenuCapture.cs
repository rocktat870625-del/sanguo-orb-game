#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// 主画面 / 关卡选择 / 商店 / 充值 / 支付确认 实机截图。
public static class SanguoMenuCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var menu = Object.FindObjectOfType<SanguoMainMenu>(true);
        var shop = Object.FindObjectOfType<SanguoCardShop>(true);
        var rc = Object.FindObjectOfType<SanguoRecharge>(true);
        var game = Object.FindObjectOfType<SanguoOrbGame>(true);
        if (menu == null || shop == null || rc == null || game == null) { Debug.LogError("MENU CAPTURE: missing component"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        // 先隐藏所有面板，抓战斗画面确认渲染机制正常
        menu.mainMenuPanel.SetActive(false);
        menu.stageSelectPanel.SetActive(false);
        shop.panel.SetActive(false);
        rc.panel.SetActive(false);
        if (game.dropFxPanel != null) game.dropFxPanel.SetActive(false);
        if (game.resultPanel != null) game.resultPanel.SetActive(false);
        game.DebugSetStage(0, 0);
        game.InputBlocked = false;
        Shot(cam, rt, tex, "sg_menu_battle_probe");

        // 造数据：金币充足，进度 2 关
        SanguoWallet.ResetAll(); SanguoCards.ResetAll();
        SanguoWallet.AddGold(1280);
        SanguoCards.AddSouls(3000);
        PlayerPrefs.SetInt(SanguoStages.SAVE_KEY, 14);

        menu.ShowMainMenu();
        Shot(cam, rt, tex, "sg_menu_main");

        menu.OpenStageSelect();
        Shot(cam, rt, tex, "sg_menu_stages");

        shop.Open();
        Shot(cam, rt, tex, "sg_menu_shop");

        menu.OpenRecharge();
        Shot(cam, rt, tex, "sg_menu_recharge");

        rc.SelectTier(2);
        rc.ShowPayConfirm(1); // 模拟点击支付宝 -> 确认弹窗
        Shot(cam, rt, tex, "sg_menu_pay_confirm");

        Debug.Log("MENU CAPTURE DONE");
        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        SanguoWallet.ResetAll(); SanguoCards.ResetAll();
        PlayerPrefs.SetInt(SanguoStages.SAVE_KEY, 0);
        Debug.Log("=== SANGUO MENU CAPTURE DONE ===");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string label)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        // URP 首帧可能未渲染 Canvas，warm-up 渲染两次
        cam.Render();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/" + label + ".png", tex.EncodeToPNG());
    }
}
#endif
