#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// 录屏：真实打通第1关7局（每局敌将不同、第7局主帅），最后展示第30关曹操。
public static class SanguoStageReplay
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string FRAMES = "C:/Users/User/WorkBuddy/Claw/sg_stage_frames";
    const int W = 720, H = 1280;
    static RenderTexture rt;
    static Texture2D tex;
    static Camera cam;
    static int frameNo = 0;

    static void Capture()
    {
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(FRAMES + "/f" + frameNo.ToString("00000") + ".png", tex.EncodeToPNG());
        frameNo++;
    }

    static bool StepCoroutine(IEnumerator it, ref int guard)
    {
        while (it.MoveNext())
        {
            var child = it.Current as IEnumerator;
            if (child != null) { if (!StepCoroutine(child, ref guard)) return false; }
            else Capture();
            if (++guard > 30000) return false;
        }
        return true;
    }

    public static void Record()
    {
        PlayerPrefs.DeleteKey(SanguoStages.SAVE_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.LEVEL_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.XP_KEY);
        PlayerPrefs.Save();
        if (Directory.Exists(FRAMES)) Directory.Delete(FRAMES, true);
        Directory.CreateDirectory(FRAMES);
        frameNo = 0;
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("STAGE REPLAY: no game"); return; }
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt;

        int totalSteps = 0;
        // 第 1 关 7 局
        for (int sub = 0; sub < 7; sub++)
        {
            game.DebugSetStage(0, sub);
            for (int i = 0; i < 8; i++) Capture();
            int steps = 0, guard = 0;
            while (!game.IsComplete && steps < 100 && guard++ < 400)
            {
                var move = game.FindReplayMove();
                if (move == null)
                {
                    int[] all = new int[30];
                    for (int i = 0; i < 30; i++) all[i] = Random.Range(0, 6);
                    game.DebugSetBoard(all);
                    continue;
                }
                game.DebugPath(move.ToArray());
                for (int i = 0; i < 3; i++) Capture();
                var it = game.ReplayMove(move);
                int g2 = 0; StepCoroutine(it, ref g2);
                steps++; totalSteps++;
                foreach (var im in Object.FindObjectsOfType<UnityEngine.UI.Image>(true))
                    if (im.gameObject.name == "Spark") Object.DestroyImmediate(im.gameObject);
            }
            for (int i = 0; i < 12; i++) Capture();
            if (game.dropFxPanel != null) game.dropFxPanel.SetActive(false);
            Debug.Log("STAGE REPLAY sub=" + (sub + 1) + " steps=" + steps + " win=" + game.IsComplete);
        }

        // 第 6 关濮阳城吕布主帅（展示 20 帧）
        game.DebugSetStage(5, 6);
        for (int i = 0; i < 20; i++) Capture();

        // 第 30 关最终 Boss 曹操（展示 20 帧）
        game.DebugSetStage(29, 6);
        for (int i = 0; i < 20; i++) Capture();

        // 武将卡牌：掉落特效 → 商店分页 → 抽卡 → 关羽合成 Lv.4
        var shops = Resources.FindObjectsOfTypeAll<SanguoCardShop>();
        if (shops != null && shops.Length > 0)
        {
            var shop = shops[0];
            SanguoCards.ResetAll();
            SanguoCards.AddSouls(3000);

            game.ShowDropCard(0);
            for (int i = 0; i < 16; i++) Capture();
            game.ShowDropCard(SanguoCards.CARD_COUNT - 1);
            for (int i = 0; i < 16; i++) Capture();
            if (game.dropFxPanel != null) game.dropFxPanel.SetActive(false);

            shop.Open();
            for (int i = 0; i < 14; i++) Capture();
            shop.Draw(10);
            for (int i = 0; i < 14; i++) Capture();
            // 卖卡演示：卖掉赵云换成将魂
            SanguoCards.SetCard(0, 1, 2);
            shop.Refresh();
            for (int i = 0; i < 8; i++) Capture();
            shop.Sell(0);
            for (int i = 0; i < 12; i++) Capture();
            shop.Next(); shop.Next();
            for (int i = 0; i < 12; i++) Capture();
            shop.Prev(); shop.Prev();
            for (int lv = 2; lv <= 4; lv++)
            {
                int need = SanguoCards.Need(1);
                SanguoCards.SetCard(1, SanguoCards.Level(1), SanguoCards.Count(1) + need);
                shop.Fuse(1);
                for (int i = 0; i < 10; i++) Capture();
            }
            shop.tipText.text = "关羽 Lv.4 · 木系攻击 +36%";
            shop.Refresh();
            for (int i = 0; i < 20; i++) Capture();
            int demoLv = SanguoCards.Level(1);
            shop.Close();
            SanguoCards.ResetAll();
            Debug.Log("STAGE REPLAY shop demo guanyuLv=" + demoLv + " pool=" + SanguoCards.CARD_COUNT);
        }

        // 五行副本演示：第1局金 → 第3局水 → 第6局跳升 → 第10局Boss，展示相克与攻防递增
        SanguoElements.Reset(); SanguoElements.ResetDaily();
        game.DebugSetDungeon(0, 0);
        for (int i = 0; i < 18; i++) Capture();
        game.DebugSetDungeon(0, 2);
        for (int i = 0; i < 18; i++) Capture();
        game.DebugSetDungeon(0, 5);
        for (int i = 0; i < 18; i++) Capture();
        game.DebugSetDungeon(0, 9);
        for (int i = 0; i < 24; i++) Capture();
        game.ExitDungeon();
        game.DebugSetStage(15, 6);
        for (int i = 0; i < 18; i++) Capture();
        Debug.Log("STAGE REPLAY dungeon demo done subs=" + SanguoElements.SUBS);
        SanguoElements.Reset(); SanguoElements.ResetDaily();

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Debug.Log("=== STAGE REPLAY DONE frames=" + frameNo + " steps=" + totalSteps + " ===");
    }
}
#endif
