using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class SuperLudoEditorTools
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("SUPER LUDO/1. Create Main Scene")]
    public static void CreateMainScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game = new GameObject("Game");
        game.AddComponent<PrototypeBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.productName = "SUPER LUDO PRO";
        PlayerSettings.companyName = "SUPER LUDO PRO";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.superludopro.game");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        Debug.Log("SUPER LUDO PRO Main scene created. Switch platform to Android before building.");
    }

    [MenuItem("SUPER LUDO/2. Build Android APK")]
    public static void BuildAndroidApk()
    {
        if (!EditorUserBuildSettings.activeBuildTarget.Equals(BuildTarget.Android))
        {
            Debug.LogError("Select File > Build Settings > Android > Switch Platform, then run this command again.");
            return;
        }

        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Main scene not found. Run SUPER LUDO > 1. Create Main Scene first.");
            return;
        }

        Directory.CreateDirectory("Builds/Android");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Android/SUPER-LUDO-PRO.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log("APK BUILD SUCCESS: " + options.locationPathName + " (" + report.summary.totalSize + " bytes)");
        else
            Debug.LogError("APK BUILD FAILED: " + report.summary.result + " — " + report.summary.totalErrors + " errors");
    }
}
