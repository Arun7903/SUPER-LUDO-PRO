using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class LudoBuildSetup : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    [InitializeOnLoadMethod]
    static void ConfigureProject()
    {
        Configure();
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        Configure();
    }

    static void Configure()
    {
        PlayerSettings.productName = "SUPER LUDO PRO";
        PlayerSettings.companyName = "SUPER LUDO PRO";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.superludopro.game");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        const string mainScene = "Assets/Scenes/Main.unity";
        if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "Scenes/Main.unity")))
            throw new BuildFailedException("Required scene is missing: " + mainScene);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(mainScene, true)
        };
    }
}
