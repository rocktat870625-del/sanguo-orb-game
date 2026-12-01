#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

// Creates a separate "MainVisualUpgrade" scene with URP + CC0 PBR textures + post processing.
// The original Main.unity and its materials are left untouched.
public static class VisualUpgrade
{
    const string TEXDIR = "Assets/Textures/PolyHaven/";
    const string COPY = "Assets/Scenes/MainVisualUpgrade.unity";
    const string MATDIR = "Assets/Materials/URP";

    static Texture2D LoadTex(string path, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            TextureImporterType want = srgb ? TextureImporterType.Default : TextureImporterType.NormalMap;
            if (imp.textureType != want) { imp.textureType = want; dirty = true; }
            if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
            if (!srgb && imp.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int i = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }
    }

    static void EnsurePipeline()
    {
        EnsureFolder("Assets/Settings");
        string rp = "Assets/Settings/URP_HighNoon.asset";
        string rdPath = "Assets/Settings/URP_Renderer.asset";
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
        if (rd == null)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rd, rdPath);
        }
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rp);
        if (asset != null)
        {
            AssetDatabase.DeleteAsset(rp);
            asset = null;
        }
        // Use URP factory so editor resources + renderer list are initialized correctly.
        asset = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(asset, rp);
        EditorUtility.SetDirty(asset);
        EditorUtility.SetDirty(rd);
        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;
        AssetDatabase.SaveAssets();
        Debug.Log("=== URP PIPELINE SET ===");
    }

    static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        foreach (var c in p.components) if (c is T t) return t;
        return p.Add<T>(true);
    }

    static void EnsurePost()
    {
        EnsureFolder(MATDIR);
        string vp = MATDIR + "/DuskPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, vp);
        }
        var bloom = Get<Bloom>(profile);
        bloom.active = true;
        bloom.intensity.Override(0.55f);
        bloom.threshold.Override(0.82f);
        bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(1f, 0.78f, 0.48f));

        var col = Get<ColorAdjustments>(profile);
        col.active = true;
        col.postExposure.Override(0.12f);
        col.contrast.Override(16f);
        col.saturation.Override(10f);
        col.colorFilter.Override(new Color(1f, 0.95f, 0.88f));

        var tone = Get<Tonemapping>(profile);
        tone.active = true;
        tone.mode.Override(TonemappingMode.ACES);

        var vig = Get<Vignette>(profile);
        vig.active = true;
        vig.intensity.Override(0.34f);
        vig.smoothness.Override(0.52f);
        vig.color.Override(new Color(0.14f, 0.05f, 0.08f));

        var wb = Get<WhiteBalance>(profile);
        wb.active = true;
        wb.temperature.Override(14f);
        wb.tint.Override(6f);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        var go = GameObject.Find("DuskPostVolume");
        if (go == null) go = new GameObject("DuskPostVolume");
        var vol = go.GetComponent<Volume>();
        if (vol == null) vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = profile;
    }

    static Material Upgrade(Material src, Texture2D mud, Texture2D mudN, Texture2D wood, Texture2D woodN)
    {
        EnsureFolder(MATDIR);
        string path = MATDIR + "/" + src.name + "_URP.mat";
        Material dst = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool unlit = src.name == "SunDisc" || src.name == "WindowGlow";
        string shaderName = unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit";
        Shader sh = Shader.Find(shaderName);
        if (sh == null) { Debug.LogError("MISSING SHADER " + shaderName); return src; }
        if (dst == null || dst.shader != sh)
        {
            if (dst != null) AssetDatabase.DeleteAsset(path);
            dst = new Material(sh);
            AssetDatabase.CreateAsset(dst, path);
        }

        Color c = src.HasProperty("_Color") ? src.color : Color.white;
        Texture main = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
        float metal = src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f;
        float smooth = src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : 0.12f;
        dst.SetColor("_BaseColor", c);
        dst.SetTexture("_BaseMap", main);
        dst.SetFloat("_Metallic", metal);
        dst.SetFloat("_Smoothness", smooth);

        if (src.name == "DirtStreet" && mud != null)
        {
            dst.SetTexture("_BaseMap", mud);
            dst.SetTextureScale("_BaseMap", new Vector2(3f, 18f));
            dst.SetColor("_BaseColor", new Color(0.92f, 0.83f, 0.70f));
            dst.SetFloat("_Smoothness", 0.06f);
            if (mudN != null)
            {
                dst.SetTexture("_BumpMap", mudN);
                dst.SetTextureScale("_BumpMap", new Vector2(3f, 18f));
                dst.SetFloat("_BumpScale", 0.85f);
                dst.EnableKeyword("_NORMALMAP");
            }
        }
        else if ((src.name == "WoodWall" || src.name == "WoodWall2" || src.name == "RoofWood" || src.name == "WoodTrim") && wood != null)
        {
            dst.SetTexture("_BaseMap", wood);
            dst.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            dst.SetColor("_BaseColor", src.name == "WoodWall2" ? new Color(1f, 0.92f, 0.83f) : new Color(0.88f, 0.80f, 0.72f));
            dst.SetFloat("_Smoothness", 0.18f);
            if (woodN != null)
            {
                dst.SetTexture("_BumpMap", woodN);
                dst.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                dst.SetFloat("_BumpScale", 0.55f);
                dst.EnableKeyword("_NORMALMAP");
            }
        }
        if (src.name == "SunDisc")
        {
            dst.SetColor("_BaseColor", new Color(2.4f, 1.65f, 0.85f)); // HDR -> bloom
        }
        if (src.name == "WindowGlow")
        {
            dst.SetColor("_BaseColor", new Color(1.7f, 1.05f, 0.42f));
        }
        EditorUtility.SetDirty(dst);
        return dst;
    }

    public static void Apply()
    {
        AssetDatabase.Refresh();
        EnsurePipeline();
        var mud = LoadTex(TEXDIR + "brown_mud_diff_2k.jpg", true);
        var mudN = LoadTex(TEXDIR + "brown_mud_nor_gl_1k.jpg", false);
        var wood = LoadTex(TEXDIR + "wood_plank_wall_diff_1k.jpg", true);
        var woodN = LoadTex(TEXDIR + "wood_plank_wall_nor_gl_1k.jpg", false);
        Debug.Log("TEXTURES " + (mud != null) + "," + (mudN != null) + "," + (wood != null) + "," + (woodN != null));

        var srcScene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        EditorSceneManager.SaveScene(srcScene, COPY, true);
        var scene = EditorSceneManager.OpenScene(COPY);

        var cache = new System.Collections.Generic.Dictionary<string, Material>();
        int changed = 0;
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            // TextMesh uses the built-in GUI/Text font material; replacing it makes signs disappear.
            if (r.GetComponent<TextMesh>() != null) continue;
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            bool dirty = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                Material up;
                if (!cache.TryGetValue(m.name, out up))
                {
                    up = Upgrade(m, mud, mudN, wood, woodN);
                    cache[m.name] = up;
                }
                if (up != m) { mats[i] = up; dirty = true; changed++; }
            }
            if (dirty) r.sharedMaterials = mats;
        }

        foreach (var cam in Object.FindObjectsOfType<Camera>(true))
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cam.allowHDR = true;
        }
        EnsurePost();

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("=== VISUAL UPGRADE DONE materials=" + changed + " scene=" + COPY + " ===");
    }
}
#endif
