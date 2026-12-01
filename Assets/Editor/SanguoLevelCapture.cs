#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// 升级系统抽帧：初始 HUD / 单局经验结算 / 升级弹窗 / 升级后血条
public static class SanguoLevelCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        PlayerPrefs.DeleteKey(SanguoStages.SAVE_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.LEVEL_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.XP_KEY);
        PlayerPrefs.Save();

        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("LEVEL CAPTURE: no game"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var old = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        Shot(cam, rt, tex, "sg_level_hud_lv1");

        // 连赢前 4 局，第 4 局结算时应升到 Lv.2
        for (int sub = 0; sub < 4; sub++)
        {
            game.DebugSetStage(0, sub);
            game.DebugWin();
            if (sub == 0) Shot(cam, rt, tex, "sg_level_win_xp");
            if (sub == 3) Shot(cam, rt, tex, "sg_level_up");
        }
        game.Continue();
        Shot(cam, rt, tex, "sg_level_hud_lv2");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = old;
        Object.DestroyImmediate(rt);
        Debug.Log("=== LEVEL CAPTURE DONE lv=" + game.PlayerLevel + " max=" + game.TeamMaxHP + " ===");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string name)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/" + name + ".png", tex.EncodeToPNG());
        Debug.Log("LEVEL SAVED " + name);
    }
}
#endif
