#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;

// Offline playthrough recorder: drives real game objects frame by frame.
// Three brick gunmen strafe left/right; the player tracks them with the gun
// and crosshair, switches targets and shoots each one down.
public static class MatchRecorder
{
    const int W = 960, H = 540, FPS = 24;
    const string FRAME_DIR = "C:/Users/User/WorkBuddy/Claw/match_frames";

    static Camera cam;
    static GameObject[] foes = new GameObject[3];
    static Vector3[] foeBase = new Vector3[3];
    static Renderer[][] foeRenderers = new Renderer[3][];
    static Transform gunRoot;
    static Quaternion baseGunRot;
    static GameObject flashGO;
    static TextMesh hud, cross;
    static Transform crossGO;
    static RenderTexture rt;
    static Texture2D tex;
    static Quaternion baseRot;
    static Vector3 gunRest;
    static MaterialPropertyBlock mpb;

    static readonly float[] BASE_X = { -3.1f, 0f, 3.1f };
    static readonly float[] BASE_Z = { 8.2f, 9.0f, 8.6f };
    static readonly float[] STRAFE_SPEED = { 2.0f, 2.5f, 1.65f };
    static readonly float[] STRAFE_AMP = { 2.0f, 1.75f, 2.25f };
    static readonly float[] PHASE = { 0f, 2.3f, 4.1f };

    // 3 shots per target, then that target drops; next target is acquired.
    static readonly float[] SHOT_TIMES = { 3.8f, 4.1f, 4.4f, 6.6f, 6.9f, 7.2f, 9.4f, 9.7f, 10.0f };
    static readonly float[] DROP_TIME = { 4.5f, 7.3f, 10.1f };

    public static void Record()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");

        cam = GameObject.Find("PlayerCamera").GetComponent<Camera>();
        cam.fieldOfView = 68f;
        cam.clearFlags = CameraClearFlags.Skybox;

        // collect the three pre-placed brick gunmen
        for (int i = 0; i < 3; i++)
        {
            foes[i] = GameObject.Find("BrickEnemy_" + (i + 1));
            foeBase[i] = new Vector3(BASE_X[i], 0f, BASE_Z[i]);
            foes[i].transform.position = foeBase[i];
            foes[i].transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            foeRenderers[i] = foes[i].GetComponentsInChildren<Renderer>();
        }
        mpb = new MaterialPropertyBlock();

        // anything else stays hidden so the duel frame is clean
        foreach (Enemy e in Object.FindObjectsOfType<Enemy>())
        {
            bool kept = false;
            for (int i = 0; i < 3; i++) if (e.gameObject == foes[i]) kept = true;
            if (!kept) e.gameObject.SetActive(false);
        }

        // build the real gun model (Weapon.BuildGunModel is private, called in Start)
        Weapon wp = cam.GetComponent<Weapon>();
        if (wp != null)
        {
            MethodInfo mi = typeof(Weapon).GetMethod("BuildGunModel", BindingFlags.NonPublic | BindingFlags.Instance);
            if (mi != null) mi.Invoke(wp, null);
        }
        gunRoot = cam.transform.Find("GunRoot");
        gunRest = new Vector3(0.22f, -0.18f, 0.45f);
        if (gunRoot != null)
        {
            gunRoot.localPosition = gunRest;
            baseGunRot = gunRoot.localRotation;
        }

        // muzzle flash
        if (gunRoot != null)
        {
            flashGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashGO.name = "RecFlash";
            flashGO.transform.SetParent(gunRoot);
            flashGO.transform.localPosition = new Vector3(0f, 0.02f, 0.58f);
            flashGO.transform.localScale = Vector3.one * 0.045f;
            Material fm = new Material(Shader.Find("Unlit/Color"));
            fm.color = new Color(1f, 0.86f, 0.38f);
            flashGO.GetComponent<Renderer>().material = fm;
            Object.DestroyImmediate(flashGO.GetComponent<Collider>());
            flashGO.SetActive(false);
        }

        // HUD / crosshair as 3D text parented to camera
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject hudGO = new GameObject("RecordHUD");
        hudGO.transform.SetParent(cam.transform);
        hudGO.transform.localPosition = new Vector3(0f, 0.13f, 1.30f);
        hud = hudGO.AddComponent<TextMesh>();
        hud.font = font; hud.fontSize = 48; hud.characterSize = 0.015f;
        hud.anchor = TextAnchor.MiddleCenter; hud.alignment = TextAlignment.Center;
        hud.color = new Color(1f, 0.93f, 0.72f);

        GameObject crossGOobj = new GameObject("RecordCross");
        crossGO = crossGOobj.transform;
        crossGO.SetParent(cam.transform);
        crossGO.localPosition = new Vector3(0f, 0f, 1.30f);
        cross = crossGOobj.AddComponent<TextMesh>();
        cross.font = font; cross.fontSize = 40; cross.characterSize = 0.016f;
        cross.anchor = TextAnchor.MiddleCenter; cross.alignment = TextAlignment.Center;
        cross.color = new Color(0.49f, 0.99f, 0f);
        cross.text = "+";

        cam.transform.LookAt(foes[1].transform.position + new Vector3(0f, 1.15f, 0f));
        baseRot = cam.transform.localRotation;

        Directory.CreateDirectory(FRAME_DIR);
        foreach (string f in Directory.GetFiles(FRAME_DIR, "*.png")) File.Delete(f);

        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);

        int total = 12 * FPS;
        for (int i = 0; i < total; i++) UpdateFrame(i);
        cam.targetTexture = null;
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("=== MATCH RECORDER DONE frames=" + total + " ===");
    }

    static int TargetAt(float t)
    {
        int n = 0;
        for (int i = 0; i < DROP_TIME.Length; i++) if (t >= DROP_TIME[i]) n = i + 1;
        return Mathf.Min(n, 2);
    }

    static void UpdateFrame(int i)
    {
        float t = i / (float)FPS;
        int target = TargetAt(t);

        // ---- gunmen strafe left / right, always facing the player ----
        for (int k = 0; k < 3; k++)
        {
            GameObject f = foes[k];
            float x = foeBase[k].x + Mathf.Sin(t * STRAFE_SPEED[k] + PHASE[k]) * STRAFE_AMP[k];
            float fall = Mathf.Clamp01((t - DROP_TIME[k]) / 0.75f);
            f.transform.position = new Vector3(x, -0.42f * fall, foeBase[k].z);
            f.transform.rotation = Quaternion.Euler(78f * fall, 180f, 0f);
            if (k != target) ClearFoe(k);
        }

        // ---- camera: slight sway plus a small follow of the tracked target ----
        Vector3 tgt = foes[target].transform.position + new Vector3(0f, 1.15f, 0f);
        float yawToTarget = Mathf.Atan2(tgt.x - cam.transform.position.x,
                                        tgt.z - cam.transform.position.z) * Mathf.Rad2Deg;
        float swayX = Mathf.Sin(t * 1.4f) * 0.30f;
        float recoil = t >= 3.8f && t < 10.1f ? Mathf.Sin(t * 8f) * 0.20f : 0f;
        cam.transform.localRotation = baseRot * Quaternion.Euler(swayX + recoil, yawToTarget * 0.22f, 0f);

        // ---- crosshair tracks the target across the screen ----
        Vector3 vp = cam.WorldToViewportPoint(tgt);
        float planeH = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.30f;
        float planeW = planeH * cam.aspect;
        if (rt != null) planeW = planeH * ((float)W / (float)H);
        crossGO.localPosition = new Vector3((vp.x - 0.5f) * planeW, (vp.y - 0.5f) * planeH, 1.30f);

        // ---- gun raise, then yaw follows the target horizontally ----
        if (gunRoot != null)
        {
            float raise = Mathf.Clamp01((t - 2.2f) / 0.8f);
            // small lateral slide conveys the tracking motion without rotating
            // the gun model edge-on to the camera
            Vector3 aimPos = new Vector3(0.19f, -0.14f, 0.44f) +
                             Vector3.right * Mathf.Clamp((vp.x - 0.5f) * 0.07f, -0.06f, 0.06f);
            gunRoot.localPosition = Vector3.Lerp(gunRest, aimPos, raise);
            gunRoot.localRotation = baseGunRot;
        }

        // ---- feint before the bell ----
        if (t >= 1.2f && t < 1.6f)
        {
            Transform hand = foes[0].transform.Find("Hand_R");
            if (hand != null) hand.localPosition = new Vector3(0.37f, 0.71f + Mathf.Sin(t * 30f) * 0.05f, 0.03f);
        }

        // ---- firing: flash, hit flash, recoil, then the target drops ----
        bool firing = false;
        for (int s = 0; s < SHOT_TIMES.Length; s++)
            if (Mathf.Abs(t - SHOT_TIMES[s]) < 0.6f / FPS) firing = true;
        if (flashGO != null) flashGO.SetActive(firing);
        if (firing)
        {
            FlashFoe(target, new Color(1f, 0.92f, 0.82f));
            if (gunRoot != null) gunRoot.localPosition += Vector3.back * 0.04f;
        }
        else if (t > 3.8f && t < 10.1f)
        {
            ClearFoe(target);
        }

        // ---- HUD ----
        Color hc = new Color(1f, 0.93f, 0.72f);
        string msg;
        if (t < 2.0f) msg = "WAIT FOR THE BELL...";
        else if (t < 2.4f) { msg = "DRAW!"; hc = new Color(1f, 0.32f, 0.16f); }
        else if (t < 3.5f) msg = "TRACK  -  LEFT / RIGHT";
        else if (t < 10.2f) msg = "FIRE!   TARGET " + (target + 1) + " / 3";
        else if (t < 11.2f) { msg = "ALL TARGETS DOWN   +300"; hc = new Color(1f, 0.85f, 0.35f); }
        else msg = "SCORE  300";
        hud.text = msg;
        hud.color = hc;
        cross.color = firing ? new Color(1f, 0.90f, 0.35f)
                             : (t >= 2.4f && t < 10.2f ? new Color(0.49f, 0.99f, 0f)
                                                       : new Color(1f, 0.35f, 0.25f));

        // ---- render ----
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(FRAME_DIR + "/f" + i.ToString("0000") + ".png", tex.EncodeToPNG());
    }

    static void FlashFoe(int k, Color c)
    {
        if (foeRenderers[k] == null) return;
        foreach (Renderer r in foeRenderers[k])
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }
    }

    static void ClearFoe(int k)
    {
        if (foeRenderers[k] == null) return;
        foreach (Renderer r in foeRenderers[k]) if (r != null) r.SetPropertyBlock(null);
    }
}
#endif
