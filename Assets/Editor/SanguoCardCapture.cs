#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// 卡牌系统实机截图：商店分页 / 合成后 / 三类掉落特效卡面（我方、敌方小兵、敌方主帅）。
public static class SanguoCardCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        var shops = Resources.FindObjectsOfTypeAll<SanguoCardShop>();
        var shop = shops != null && shops.Length > 0 ? shops[0] : null;
        if (game == null || shop == null) { Debug.LogError("CARD CAPTURE: missing game/shop"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        SanguoCards.ResetAll();
        SanguoCards.AddSouls(3000);
        shop.Open();
        Shot(cam, rt, tex, "sg_card_shop_page1");

        // 第 1 页造几张卡，展示卖价标签（卖 +N 按知名度×等级）
        SanguoCards.SetCard(0, 1, 2);   // 赵云 传说 Lv1 → 卖 +300
        SanguoCards.SetCard(1, 3, 1);   // 关羽 传说 Lv3 → 卖 +900
        shop.tipText.text = "卖卡按知名度×等级定价 · 赵云卖+300 / 关羽Lv3卖+900 · 十连1000送2";
        shop.Refresh();
        Shot(cam, rt, tex, "sg_card_shop_sell");
        int before = SanguoCards.Souls;
        shop.Sell(0);
        int after = SanguoCards.Souls;
        Debug.Log("CARD SAVED shop_sell zhaoyun +" + (after - before) + " tip=" + shop.tipText.text);

        // 关羽合成到 Lv4 + 吕布 Lv2
        SanguoCards.SetCard(1, 4, 1);
        SanguoCards.SetCard(5, 2, 1);
        shop.tipText.text = "关羽 Lv.4 · 木系攻击 +36% · 吕布 Lv.2 · 全队 +4%";
        shop.Refresh();
        Shot(cam, rt, tex, "sg_card_shop_fused");
        Debug.Log("CARD SAVED shop_fused guanyu=" + SanguoCards.Level(1) + " mul=" + SanguoCards.HeroMul(2).ToString("F2"));

        // 翻到第 7 页展示主帅卡（卖价 140 一档）
        shop.Next(); shop.Next(); shop.Next(); shop.Next(); shop.Next(); shop.Next();
        shop.tipText.text = "卖卡按知名度×等级定价 · 主帅（史诗）卖 +140";
        shop.Refresh();
        Shot(cam, rt, tex, "sg_card_shop_page7");
        Debug.Log("CARD SAVED shop pages=" + shop.PageCount);

        // 三类掉落特效卡面：赵云（我方传说）/ 袁军都伯（敌方小兵普通）/ 吕布（敌方主帅史诗）
        shop.Close();
        game.ShowDropCard(0);
        Shot(cam, rt, tex, "sg_card_fx_our");
        game.ShowDropCard(5);
        Shot(cam, rt, tex, "sg_card_fx_soldier");
        game.ShowDropCard(SanguoCards.CARD_COUNT - 1);
        Shot(cam, rt, tex, "sg_card_fx_boss");
        Debug.Log("CARD SAVED fx cards pool=" + SanguoCards.CARD_COUNT);

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        SanguoCards.ResetAll();
        Debug.Log("=== SANGUO CARD CAPTURE DONE ===");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string label)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/" + label + ".png", tex.EncodeToPNG());
    }
}
#endif
