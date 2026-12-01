#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Renders two views of the saved game scene to PNG in batchmode (no GUI needed).
public static class SceneCapture
{
    static void SaveView(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture prevTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("=== SAVED " + path + " ===");
    }

    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        string outDir = "C:/Users/User/WorkBuddy/Claw/";

        // View 1: first-person player camera
        Camera fp = Object.FindObjectOfType<Camera>();
        if (fp != null)
        {
            SaveView(fp, outDir + "hn_scene_fpview.png", 1280, 720);
        }
        else
        {
            Debug.LogWarning("No camera found in scene");
        }

        // View 2: overhead tactical view of the whole street
        GameObject go = new GameObject("CaptureCamera");
        Camera overhead = go.AddComponent<Camera>();
        go.transform.position = new Vector3(0, 38f, -18f);
        go.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
        overhead.fieldOfView = 70f;
        overhead.clearFlags = CameraClearFlags.Skybox;
        SaveView(overhead, outDir + "hn_scene_overview.png", 1280, 720);

        // View 3: close-up of one brick gunslinger (check face / outfit detail)
        GameObject closeGo = new GameObject("CaptureCloseCamera");
        Camera close = closeGo.AddComponent<Camera>();
        GameObject target = GameObject.Find("BrickEnemy_1");
        Vector3 tp = target != null ? target.transform.position : new Vector3(0f, 0f, 10f);
        closeGo.transform.position = tp + new Vector3(0f, 1.35f, -3.9f);
        closeGo.transform.LookAt(tp + new Vector3(0f, 1.05f, 0f));
        close.fieldOfView = 38f;
        close.clearFlags = CameraClearFlags.Skybox;
        SaveView(close, outDir + "hn_scene_closeup.png", 1280, 720);

        Debug.Log("=== SCENE CAPTURE DONE ===");
    }
}
#endif
