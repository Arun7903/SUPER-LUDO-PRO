#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class SuperLudoProjectSetup
{
    static SuperLudoProjectSetup()
    {
        PlayerSettings.productName = "SUPER LUDO PRO";
        PlayerSettings.companyName = "SUPER LUDO PRO";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.superludopro.game");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.statusBarHidden = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
        };
    }
}
#endif
