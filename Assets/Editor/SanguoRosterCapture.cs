#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// 角色表改版后的抽帧：小兵 / 副将 / 主帅各类敌人各截一张，用于人工核对。
public static class SanguoRosterCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("ROSTER CAPTURE: no game"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        int[] board = {
            0,2,4,1,3,5, 3,5,1,4,0,2, 2,4,0,5,1,3,
            5,1,3,2,4,0, 1,3,5,0,2,4, 4,0,2,3,5,1
        };

        ShotAt(game, cam, rt, tex, board, 0, 0, "s1_sub1_soldier");
        ShotAt(game, cam, rt, tex, board, 0, 2, "s1_sub3_deputy");
        ShotAt(game, cam, rt, tex, board, 0, 6, "s1_boss_yanliang");
        ShotAt(game, cam, rt, tex, board, 4, 6, "s5_boss_zhanghe");
        ShotAt(game, cam, rt, tex, board, 5, 6, "s6_boss_lvbu");
        ShotAt(game, cam, rt, tex, board, 11, 4, "s12_deputy_cao");
        ShotAt(game, cam, rt, tex, board, 19, 6, "s20_boss_zhouyu");
        ShotAt(game, cam, rt, tex, board, 25, 6, "s26_boss_sunhuan");
        ShotAt(game, cam, rt, tex, board, 29, 6, "s30_boss_caocao");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Debug.Log("=== SANGUO ROSTER CAPTURE DONE ===");
    }

    static void ShotAt(SanguoOrbGame game, Camera cam, RenderTexture rt, Texture2D tex,
                       int[] board, int stage, int sub, string label)
    {
        game.DebugSetStage(stage, sub);
        game.DebugSetBoard(board);
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/sg_roster_" + label + ".png", tex.EncodeToPNG());
        Debug.Log("ROSTER SAVED " + label + " hero=" + SanguoStages.NAMES[SanguoStages.HeroOfSub(stage, sub)]);
    }
}
#endif
