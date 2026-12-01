#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.IO;

public static class SanguoOrbCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("SANGUO CAPTURE: no game"); return; }

        int W=720, H=1280;
        var rt = new RenderTexture(W,H,24,RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W,H,TextureFormat.RGB24,false);

        int[] idleBoard = {
            0,2,4,1,3,5, 3,5,1,4,0,2, 2,4,0,5,1,3,
            5,1,3,2,4,0, 1,3,5,0,2,4, 4,0,2,3,5,1
        };
        game.DebugSetStage(0, 0);
        game.DebugSetBoard(idleBoard);
        Shot(cam, rt, tex, OUT + "/sg_orb_idle.png", "idle");

        // 第 1 关主帅关（第 7 局，颜良 Boss）
        game.DebugSetStage(0, 6);
        game.DebugSetBoard(idleBoard);
        Shot(cam, rt, tex, OUT + "/sg_orb_boss.png", "boss");

        // 第 30 关最终 Boss 曹操
        game.DebugSetStage(29, 6);
        game.DebugSetBoard(idleBoard);
        Shot(cam, rt, tex, OUT + "/sg_orb_caocao.png", "caocao");
        game.DebugSetStage(0, 0);

        game.DebugPath(7,8,14,20);
        Shot(cam, rt, tex, OUT + "/sg_orb_selected.png", "selected");

        game.DebugPath();
        int[] arr = { 0,1,2,3,4,5, 1,2,3,4,5,0, 2,3,4,5,0,1, 3,4,5,0,1,2, 4,5,0,1,2,3 };
        game.DebugSetBoard(arr);
        game.DebugCombo(5, 386, 124, new[] { 0,1,2,6,7,8,12,13,14,18,19,20 }, "火！ 水！ 光！ ");
        game.DebugTeamAttack(2, 142);
        game.DebugTeamAttack(3, 96);
        game.DebugTeamAttack(0, 148);
        Shot(cam, rt, tex, OUT + "/sg_orb_combo.png", "combo");

        game.DebugPath();
        game.Retry();
        game.DebugComboFx(3);
        Shot(cam, rt, tex, OUT + "/sg_orb_combo3.png", "combo3");
        game.DebugComboFx(5);
        Shot(cam, rt, tex, OUT + "/sg_orb_combo5.png", "combo5");

        game.DebugPath();
        game.Retry();
        game.DebugWin();
        Shot(cam, rt, tex, OUT + "/sg_orb_result.png", "result");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Debug.Log("=== SANGUO ORB CAPTURE DONE ===");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string path, string label)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("SANGUO SAVED " + label);
    }
}
#endif
