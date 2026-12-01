#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;

// 构建三国转珠 WebGL 可直接游玩版本。
public static class SanguoWebGLBuild
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";
    const string OUT = "C:/Users/User/Builds/SanguoWebGL";

    public static void Build()
    {
        if (!Directory.Exists(OUT)) Directory.CreateDirectory(OUT);

        // 用已构建好的三国场景（含主画面+副本+商店+充值）
        if (!File.Exists(SCENE))
        {
            Debug.LogError("SANGUO WEBGL: scene missing " + SCENE);
            return;
        }
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

        PlayerSettings.productName = "三国逆转";
        PlayerSettings.companyName = "Sanguo";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.defaultScreenWidth = 720;
        PlayerSettings.defaultScreenHeight = 1280;
        // WebGL 不压缩，方便直接用静态 http 服务托管（无需服务端 gzip 头）
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.template = "PROJECT:SanguoVertical";
        PlayerSettings.runInBackground = true;

        var opts = new BuildPlayerOptions();
        opts.scenes = new[] { SCENE };
        opts.locationPathName = OUT;
        opts.target = BuildTarget.WebGL;
        opts.options = BuildOptions.None;

        Debug.Log("===== SANGUO WEBGL BUILD -> " + OUT + " =====");
        var report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log("===== SANGUO WEBGL SUCCESS size=" + report.summary.totalSize + " =====");
        else
            Debug.LogError("===== SANGUO WEBGL FAILED: " + report.summary.result + " =====");
    }
}
#endif
