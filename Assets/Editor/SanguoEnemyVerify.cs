#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.IO;

// 临时验证：隐藏主菜单，截普通敌将 / Boss / 水属性副本三种情况的敌将立绘。
public static class SanguoEnemyVerify
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/WorkBuddy/Claw";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var cam = Camera.main;
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        var menu = Object.FindObjectOfType<SanguoMainMenu>();
        if (game == null) { Debug.LogError("no game"); return; }
        if (menu != null && menu.mainMenuPanel != null) menu.mainMenuPanel.SetActive(false);
        // 隐藏关卡选择面板等其他 UI
        foreach (var go in Object.FindObjectsOfType<GameObject>())
            if (go.name == "StageSelectPanel" || go.name == "LevelPanel" || go.name == "ElementSelectPanel")
                go.SetActive(false);

        int W = 720, H = 1280;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var oldActive = RenderTexture.active;
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        // 模拟真实进入战斗：主界面返回键会被 MainMenu 激活
        if (menu != null && menu.btnHome != null) menu.btnHome.gameObject.SetActive(true);

        // 普通小兵（第1关第1局）
        game.DebugSetStage(0, 0);
        Shot(cam, rt, tex, OUT + "/v13_enemy_normal.png");
        // Boss（第1关第7局 颜良）
        game.DebugSetStage(0, 6);
        Shot(cam, rt, tex, OUT + "/v13_enemy_boss.png");
        // 五行副本·水属性（用户投诉蓝色染到花）
        game.EnterDungeon(2);
        Shot(cam, rt, tex, OUT + "/v13_enemy_water.png");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Debug.Log("=== ENEMY VERIFY DONE ===");
    }

    static void Shot(Camera cam, RenderTexture rt, Texture2D tex, string path)
    {
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }
}
#endif
