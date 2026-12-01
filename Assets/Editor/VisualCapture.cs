#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.Universal;
using System.IO;

// Renders the upgraded scene to PNG files for before/after comparison.
public static class VisualCapture
{
    static void Prep(Camera cam)
    {
        var data = cam.GetComponent<UniversalAdditionalCameraData>();
        if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        cam.allowHDR = true;
    }

    static void SaveView(Camera cam, string path, int w, int h)
    {
        Prep(cam);
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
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
        Debug.Log("=== URP SAVED " + path + " ===");
    }

    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainVisualUpgrade.unity");
        string outDir = "C:/Users/User/WorkBuddy/Claw/";

        Camera fp = Object.FindObjectOfType<Camera>();
        if (fp != null) SaveView(fp, outDir + "hn_scene_fpview_urp.png", 1280, 720);

        GameObject go = new GameObject("CaptureCameraURP");
        Camera overhead = go.AddComponent<Camera>();
        go.transform.position = new Vector3(0, 38f, -18f);
        go.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
        overhead.fieldOfView = 70f;
        overhead.clearFlags = CameraClearFlags.Skybox;
        SaveView(overhead, outDir + "hn_scene_overview_urp.png", 1280, 720);

        GameObject closeGo = new GameObject("CaptureCloseCameraURP");
        Camera close = closeGo.AddComponent<Camera>();
        GameObject target = GameObject.Find("BrickEnemy_1");
        Vector3 tp = target != null ? target.transform.position : new Vector3(0f, 0f, 10f);
        closeGo.transform.position = tp + new Vector3(0f, 1.35f, -3.9f);
        closeGo.transform.LookAt(tp + new Vector3(0f, 1.05f, 0f));
        close.fieldOfView = 38f;
        close.clearFlags = CameraClearFlags.Skybox;
        SaveView(close, outDir + "hn_scene_closeup_urp.png", 1280, 720);

        Debug.Log("=== VISUAL CAPTURE DONE ===");
    }
}
#endif
