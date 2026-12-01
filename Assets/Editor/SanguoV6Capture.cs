#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// v6 视觉验证：放大敌将 + 明亮背景 + Boss 攻击姿势 + 立体珠。
public static class SanguoV6Capture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>(true);
        var menu = Object.FindObjectOfType<SanguoMainMenu>(true);
        var shop = Object.FindObjectOfType<SanguoCardShop>(true);
        var rc = Object.FindObjectOfType<SanguoRecharge>(true);
        if (game == null || cam == null) { Debug.LogError("V6 CAPTURE: missing game/cam"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        if (menu != null) menu.mainMenuPanel.SetActive(false);
        if (menu != null) menu.stageSelectPanel.SetActive(false);
        if (shop != null) shop.panel.SetActive(false);
        if (rc != null) rc.panel.SetActive(false);
        if (game.dropFxPanel != null) game.dropFxPanel.SetActive(false);
        if (game.resultPanel != null) game.resultPanel.SetActive(false);
        game.InputBlocked = false;

        // 普通敌将（第1关第1局）
        game.DebugSetStage(0, 0);
        Shot(cam, rt, tex, "sg_v6_normal");

        // 五行副本水行守将（偏蓝）
        game.DebugSetDungeon(0, 2);
        Shot(cam, rt, tex, "sg_v6_water");

        // 主线 Boss（第1关第7局颜良主帅，攻击起手姿势）
        game.ExitDungeon();
        game.DebugSetStage(0, 6);
        Shot(cam, rt, tex, "sg_v6_boss");

        // 吕布 Boss（第6关第7局）
        game.DebugSetStage(5, 6);
        Shot(cam, rt, tex, "sg_v6_lvbu");

        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("V6 CAPTURE DONE");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string name)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
    }
}
#endif
