#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.Universal;
using System.IO;

public static class OrbCapture
{
    const string OUT = "C:/Users/User/WorkBuddy/Claw/";

    static void ClearSparks()
    {
        foreach (var go in Object.FindObjectsOfType<GameObject>(true))
            if (go.name == "Spark") Object.DestroyImmediate(go);
    }

    static void Save(Camera cam, string file)
    {
        var data = cam.GetComponent<UniversalAdditionalCameraData>();
        if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        cam.allowHDR = true;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(OUT + file, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prev;
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("=== ORB SAVED " + file + " ===");
    }

    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/OrbPuzzle.unity");
        var games = Object.FindObjectsOfType<OrbGame>(true);
        var game = games[games.Length - 1];
        var cam = GameObject.Find("OrbCamera").GetComponent<Camera>();

        // fixed attractive board for consistent captures
        int[] layout = {
            2,0,4,1,3,5,
            1,3,2,5,0,4,
            4,1,5,2,3,0,
            0,5,3,4,1,2,
            3,2,1,0,5,4
        };

        ClearSparks();
        game.DebugReset();
        game.DebugSetBoard(layout);
        Save(cam, "orb_idle.png");

        ClearSparks();
        game.DebugSetBoard(layout);
        game.DebugSelect(14);
        Save(cam, "orb_selected.png");

        ClearSparks();
        game.DebugSetBoard(layout);
        game.DebugShowCombo(5, 4260, new[] { 7, 8, 9, 14, 20, 26, 21 });
        Save(cam, "orb_combo.png");

        Debug.Log("=== ORB CAPTURE DONE ===");
    }
}
#endif
