#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// 自动玩家 + 逐帧录屏：用游戏真实逻辑从满血打到敌人 HP 归零。
public static class SanguoOrbReplayRecorder
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string FRAMES = "C:/Users/User/WorkBuddy/Claw/sg_replay_frames";
    const int W=720, H=1280;

    static RenderTexture rt;
    static Texture2D tex;
    static Camera cam;
    static int frameNo = 0;

    static void Capture()
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0,0,W,H),0,0); tex.Apply();
        File.WriteAllBytes(FRAMES + "/f" + frameNo.ToString("00000") + ".png", tex.EncodeToPNG());
        frameNo++;
    }

    static bool StepCoroutine(IEnumerator it, int framesPerYield, ref int guard)
    {
        while (it.MoveNext())
        {
            var child = it.Current as IEnumerator;
            if (child != null) { if (!StepCoroutine(child, framesPerYield, ref guard)) return false; }
            else { for (int f=0; f<framesPerYield; f++) Capture(); }
            if (++guard > 3000) return false;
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
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("SANGUO REPLAY: no game"); return; }

        rt = new RenderTexture(W,H,24,RenderTextureFormat.ARGB32);
        tex = new Texture2D(W,H,TextureFormat.RGB24,false);
        cam.targetTexture = rt;

        game.Retry();
        for (int i=0;i<10;i++) Capture();

        int steps=0, guard=0;
        while (!game.IsComplete && guard++ < 80)
        {
            var move = game.FindReplayMove();
            if (move == null)
            {
                Debug.Log("SANGUO REPLAY: reshuffle");
                int[] all = new int[30];
                for (int i=0;i<30;i++) all[i] = Random.Range(0,6);
                game.DebugSetBoard(all);
                continue;
            }
            game.DebugPath(move.ToArray());
            for (int i=0;i<7;i++) Capture();

            var it = game.ReplayMove(move);
            int g2=0; StepCoroutine(it, 3, ref g2);

            for (int i=0;i<6;i++) Capture();

            foreach (var im in Object.FindObjectsOfType<UnityEngine.UI.Image>(true))
                if (im.gameObject.name == "Spark") Object.DestroyImmediate(im.gameObject);

            steps++;
            Debug.Log("SANGUO REPLAY step " + steps + " enemyHP " + game.EnemyHP + " teamHP " + game.TeamHP);
        }

        for (int i=0;i<22;i++) Capture();

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Debug.Log("=== SANGUO REPLAY DONE frames=" + frameNo + " steps=" + steps +
                  " enemyHP=" + game.EnemyHP + " teamHP=" + game.TeamHP + " complete=" + game.IsComplete + " ===");
    }
}
#endif
