#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// 自动玩家 + 逐帧录屏：用游戏真实逻辑从 0 玩到通关。
public static class HistoryOrbReplayRecorder
{
    const string SCENE = "Assets/Scenes/HistoryOrbPuzzle.unity";
    const string FRAMES = "C:/Users/User/WorkBuddy/Claw/hist_replay_frames";
    const int W = 720, H = 1280;

    static RenderTexture rt;
    static Texture2D tex;
    static Camera cam;
    static int frameNo = 0;

    static void Capture()
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        File.WriteAllBytes(FRAMES + "/f" + frameNo.ToString("00000") + ".png", tex.EncodeToPNG());
        frameNo++;
    }

    // 手动推进 coroutine；嵌套的 IEnumerator（yield return 另一个协程）要递归展开
    static bool StepCoroutine(IEnumerator it, int framesPerYield, ref int guard)
    {
        while (it.MoveNext())
        {
            var child = it.Current as IEnumerator;
            if (child != null)
            {
                if (!StepCoroutine(child, framesPerYield, ref guard)) return false;
            }
            else
            {
                for (int f = 0; f < framesPerYield; f++) Capture();
            }
            if (++guard > 2000) return false;
        }
        return true;
    }

    public static void Record()
    {
        if (Directory.Exists(FRAMES)) Directory.Delete(FRAMES, true);
        Directory.CreateDirectory(FRAMES);
        frameNo = 0;

        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        cam = Camera.main;
        var game = Object.FindObjectOfType<HistoryOrbGame>();
        if (game == null) { Debug.LogError("REPLAY: no game"); return; }

        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt;

        game.ResetForReplay();
        // 开场停留 1 秒
        for (int i = 0; i < 12; i++) Capture();

        int steps = 0, guard = 0;
        while (!game.IsComplete && guard++ < 60)
        {
            var move = game.FindReplayMove();
            if (move == null)
            {
                Debug.Log("REPLAY: no move found, reshuffling");
                game.SetupBoard();
                var all = new int[30];
                for (int i = 0; i < 30; i++) all[i] = Random.Range(0, 6);
                // 直接换一个新盘面（避免死局）
                game.DebugSetBoard(all);
                continue;
            }

            // 阶段 1：显示选中路径（金色圆环）~0.6 秒
            game.DebugPath(move.ToArray());
            for (int i = 0; i < 8; i++) Capture();

            // 阶段 2：真实走一步（拉珠->消除->下落->连锁）
            var it = game.ReplayMove(move);
            int guard2 = 0;
            StepCoroutine(it, 4, ref guard2);

            // 阶段 3：结果停留 ~0.5 秒
            for (int i = 0; i < 7; i++) Capture();

            // 清掉未淡出的火花（batchmode 下 StartCoroutine 唔跑）
            var sparks = Object.FindObjectsOfType<UnityEngine.UI.Image>(true);
            foreach (var im in sparks) if (im.gameObject.name == "Spark") Object.DestroyImmediate(im.gameObject);

            steps++;
            Debug.Log("REPLAY step " + steps + " progress " + game.CurrentProgress + "/" + game.ProgressGoal);
        }

        // 通关画面停留 2 秒
        for (int i = 0; i < 24; i++) Capture();

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);

        Debug.Log("=== REPLAY DONE frames=" + frameNo + " steps=" + steps +
                  " progress=" + game.CurrentProgress + "/" + game.ProgressGoal +
                  " complete=" + game.IsComplete + " ===");
    }
}
#endif
