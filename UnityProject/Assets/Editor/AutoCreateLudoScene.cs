#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

[InitializeOnLoad]
public static class AutoCreateLudoScene
{
    static AutoCreateLudoScene()
    {
        EditorApplication.delayCall += EnsureScene;
    }

    static void EnsureScene()
    {
        const string folder="Assets/Scenes";
        const string scenePath=folder+"/Main.unity";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        if (File.Exists(scenePath)) return;

        Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        GameObject board=new GameObject("Ludo Board Builder");
        board.AddComponent<LudoBoardBuilder>();
        GameObject manager=new GameObject("Ludo Game Manager");
        manager.AddComponent<LudoGameManager>();

        GameObject cameraObject=new GameObject("Main Camera");
        Camera cam=cameraObject.AddComponent<Camera>();
        cameraObject.tag="MainCamera";
        cameraObject.transform.position=new Vector3(0,10,-8);
        cameraObject.transform.rotation=Quaternion.Euler(48,0,0);
        cam.fieldOfView=48;
        cameraObject.AddComponent<AudioListener>();

        GameObject lightObject=new GameObject("Directional Light");
        Light light=lightObject.AddComponent<Light>();
        light.type=LightType.Directional;
        light.intensity=1.25f;
        lightObject.transform.rotation=Quaternion.Euler(50,-30,0);

        EditorSceneManager.SaveScene(scene,scenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("SUPER LUDO PRO starter scene created.");
    }
}
#endif