#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Lets the user flip between the original Built-in look and the URP upgrade.
public static class VisualToggle
{
    const string URP = "Assets/Settings/URP_HighNoon.asset";

    [MenuItem("High Noon/Use URP Upgrade")]
    public static void UseURP()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP);
        if (asset == null) { Debug.LogError("URP asset missing: " + URP); return; }
        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;
        Debug.Log("=== High Noon: URP upgrade active. Open Assets/Scenes/MainVisualUpgrade.unity ===");
    }

    [MenuItem("High Noon/Use Original Built-in")]
    public static void UseBuiltIn()
    {
        GraphicsSettings.defaultRenderPipeline = null;
        QualitySettings.renderPipeline = null;
        Debug.Log("=== High Noon: original Built-in pipeline active. Open Assets/Scenes/Main.unity ===");
    }
}
#endif
