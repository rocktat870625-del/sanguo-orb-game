#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.IO;

public static class HistoryOrbCapture
{
    const string SCENE = "Assets/Scenes/HistoryOrbPuzzle.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<HistoryOrbGame>();
        // batchmode 下 Start() 未必执行，主动设一个混合盘面
        int[] idleBoard = {
            0,2,4,1,3,5, 3,5,1,4,0,2, 2,4,0,5,1,3,
            5,1,3,2,4,0, 1,3,5,0,2,4, 4,0,2,3,5,1
        };
        game.DebugSetBoard(idleBoard);
        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldTarget = cam.targetTexture;
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;

        // idle
        ScreenCapture.CaptureScreenshot("__dummy.png");
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/hist_orb_idle.png", tex.EncodeToPNG());
        Debug.Log("HIST SAVED idle");

        // selected path
        game.DebugPath(7, 8, 14, 20);
        cam.Render();
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/hist_orb_selected.png", tex.EncodeToPNG());
        Debug.Log("HIST SAVED selected");

        // combo
        game.DebugPath();
        int[] arr = { 0,1,2,3,4,5, 1,2,3,4,5,0, 2,3,4,5,0,1, 3,4,5,0,1,2, 4,5,0,1,2,3 };
        game.DebugSetBoard(arr);
        game.DebugCombo(4, 78, new[] { 0,1,2,6,7,8,12,13,14,20 }, "FIRE SUPPORT  WATER SUPPORT");
        cam.Render();
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/hist_orb_combo.png", tex.EncodeToPNG());
        Debug.Log("HIST SAVED combo");

        // result
        game.DebugPath();
        var banner = GameObject.Find("ComboBanner");
        if (banner != null) banner.SetActive(false);
        var result = game.resultPanel;
        if (result != null) result.SetActive(true);
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(OUT + "/hist_orb_result.png", tex.EncodeToPNG());
        if (result != null) result.SetActive(false);
        if (banner != null) banner.SetActive(false);
        Debug.Log("HIST SAVED result");

        Object.DestroyImmediate(tex);
        cam.targetTexture = oldTarget;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Debug.Log("=== HISTORY ORB CAPTURE DONE ===");
    }
}
#endif
