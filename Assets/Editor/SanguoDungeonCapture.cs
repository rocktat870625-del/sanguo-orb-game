#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// 五行副本实机截图：副本入口（五行守将）＋相克提示＋战斗结算＋主线难度对照。
public static class SanguoDungeonCapture
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("DUNGEON CAPTURE: no game"); return; }

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        SanguoElements.Reset(); SanguoElements.ResetDaily();
        // 五行副本第 1 局（金行守将）
        game.DebugSetDungeon(0, 0);
        Shot(cam, rt, tex, "sg_dungeon_gold");
        // 第 3 局（水行守将），展示水属性只有水/土可攻
        game.DebugSetDungeon(0, 2);
        Shot(cam, rt, tex, "sg_dungeon_water");
        // 第 6 局（跳升后的金行守将）
        game.DebugSetDungeon(0, 5);
        Shot(cam, rt, tex, "sg_dungeon_hard");
        // 第 10 局 Boss（五行大将 · 曹操）
        game.DebugSetDungeon(0, 9);
        Shot(cam, rt, tex, "sg_dungeon_boss10");
        Debug.Log("DUNGEON SAVED element=" + SanguoElements.ELEMENTS[game.EnemyElement] + " subs=" + SanguoElements.SUBS);

        // 主线后期（第 16 关）展示跳升后的攻防
        game.ExitDungeon();
        game.DebugSetStage(15, 6);
        Shot(cam, rt, tex, "sg_main_stage16");
        Debug.Log("DUNGEON SAVED main stage16");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        SanguoElements.Reset(); SanguoElements.ResetDaily();
        Debug.Log("=== SANGUO DUNGEON CAPTURE DONE ===");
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
