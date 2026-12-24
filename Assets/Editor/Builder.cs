using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Builder {
    const string Scene = "Assets/Garagem.unity", Hall = "Assets/CorredorPSX.unity";
    public const string Versao = "0.27";
    static void Prepare() {
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
        var h2 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Corredor").AddComponent<Corredor>(); EditorSceneManager.SaveScene(h2, Hall);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true), new EditorBuildSettingsScene(Hall, true) };
        PlayerSettings.companyName = "Fio Solto"; PlayerSettings.productName = "Fio Solto"; PlayerSettings.bundleVersion = System.Environment.GetEnvironmentVariable("FIO_VERSAO") ?? Versao;
        PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.resizableWindow = true;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").First());
        var h = so.FindProperty("activeInputHandler"); if (h != null) { h.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
        AssetDatabase.SaveAssets();
    }
    static void Build(BuildTarget t, string path) {
        Prepare();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene, Hall }, target = t, targetGroup = BuildTargetGroup.Standalone, locationPathName = path }); System.IO.File.WriteAllText(System.IO.Path.GetDirectoryName(path) + "/steam_appid.txt", "480");
        Debug.Log("BUILD " + t + ": " + r.summary.result + " erros=" + r.summary.totalErrors);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
    [MenuItem("Fio Solto/Gerar Windows")] public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/FioSolto.exe");
    [MenuItem("Fio Solto/Gerar Linux")] public static void Linux() => Build(BuildTarget.StandaloneLinux64, (System.Environment.GetEnvironmentVariable("FIO_SAIDA") ?? "Builds/Linux") + "/FioSolto.x86_64");
}
