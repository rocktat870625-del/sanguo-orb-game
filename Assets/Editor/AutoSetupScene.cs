#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Automatically builds the High Noon game scene once, on script reload.
// Guarded by a flag file so it never overwrites work after the first run.
[InitializeOnLoad]
public static class AutoSetupScene
{
    static AutoSetupScene()
    {
        EditorApplication.delayCall += TrySetup;
    }

    static void TrySetup()
    {
        string flag = "C:/Users/User/HN_build_134519/Assets/Scenes/.autosetup_done.txt";
        if (System.IO.File.Exists(flag))
        {
            return;
        }

        string scenePath = "Assets/Scenes/Main.unity";
        System.IO.Directory.CreateDirectory("C:/Users/User/HN_build_134519/Assets/Scenes");

        BuildScript.SetupScene();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        System.IO.File.WriteAllText(flag, "auto scene built at " + System.DateTime.Now.ToString());
        Debug.Log("=== AutoSetupScene DONE: " + scenePath + " ===");
    }
}
#endif
