using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SuperLudoSceneBuilder
{
    [MenuItem("SUPER LUDO PRO/Create 3D Ludo Scene")]
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
        var cameraObject = new GameObject("Main Camera");
        var cam = cameraObject.AddComponent<Camera>();
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 15, -13);
        cameraObject.transform.rotation = Quaternion.Euler(48, 0, 0);
        cam.orthographic = true; cam.orthographicSize = 8.8f;
        cam.backgroundColor = new Color(0.035f, 0.06f, 0.12f);
        cameraObject.AddComponent<AudioListener>();

        var lightObject = new GameObject("Key Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.35f;
        lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);

        MakeCube("Board Base", Vector3.zero, new Vector3(10.8f, 0.35f, 10.8f), new Color(0.93f, 0.88f, 0.72f));
        float tile = 0.68f;
        for (int z = -7; z <= 7; z++)
        for (int x = -7; x <= 7; x++)
        {
            bool lane = Mathf.Abs(x) <= 1 || Mathf.Abs(z) <= 1;
            bool home = (x <= -3 && z >= 3) || (x >= 3 && z >= 3) || (x <= -3 && z <= -3) || (x >= 3 && z <= -3);
            if (lane && !home)
                MakeCube("Path Tile", new Vector3(x * tile, 0.22f, z * tile), new Vector3(tile * .96f, .08f, tile * .96f), new Color(.97f,.96f,.9f));
        }
        MakeHome("Red Home", new Vector3(-3.75f,.25f,3.75f), new Color(.78f,.08f,.16f));
        MakeHome("Green Home", new Vector3(3.75f,.25f,3.75f), new Color(.05f,.52f,.22f));
        MakeHome("Blue Home", new Vector3(-3.75f,.25f,-3.75f), new Color(.08f,.3f,.78f));
        MakeHome("Yellow Home", new Vector3(3.75f,.25f,-3.75f), new Color(.95f,.67f,.05f));
        MakeCube("Center", new Vector3(0,.32f,0), new Vector3(1.55f,.18f,1.55f), new Color(.94f,.82f,.52f));

        CreateCharacter("Red Player", new Vector3(-3.75f,.55f,3.75f), new Color(.85f,.08f,.15f));
        CreateCharacter("Green Player", new Vector3(3.75f,.55f,3.75f), new Color(.05f,.65f,.25f));
        CreateCharacter("Blue Player", new Vector3(-3.75f,.55f,-3.75f), new Color(.08f,.35f,.9f));
        CreateCharacter("Yellow Player", new Vector3(3.75f,.55f,-3.75f), new Color(1f,.72f,.05f));

        var dice = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dice.name = "3D Dice - tap to roll";
        dice.transform.position = new Vector3(0,.6f,-5.4f);
        dice.transform.localScale = Vector3.one * .8f;
        dice.GetComponent<Renderer>().sharedMaterial = MakeMaterial(Color.white);
        dice.AddComponent<DiceRoller>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/SuperLudo3D.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("SUPER LUDO PRO scene created: Assets/Scenes/SuperLudo3D.unity");
    }

    private static void MakeHome(string name, Vector3 pos, Color color)
    {
        MakeCube(name, pos, new Vector3(4.1f,.22f,4.1f), color);
        for(int i=0;i<4;i++)
        {
            float x=(i%2==0?-0.75f:0.75f), z=(i<2?0.75f:-0.75f);
            var baseObj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseObj.name=name+" Token Base "+(i+1);
            baseObj.transform.position=pos+new Vector3(x,.28f,z);
            baseObj.transform.localScale=new Vector3(.65f,.09f,.65f);
            baseObj.GetComponent<Renderer>().sharedMaterial=MakeMaterial(new Color(1f,.91f,.72f));
        }
    }

    private static void CreateCharacter(string name, Vector3 pos, Color color)
    {
        var root=new GameObject(name); root.transform.position=pos;
        var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name="Body"; body.transform.SetParent(root.transform,false);
        body.transform.localPosition=new Vector3(0,.48f,0); body.transform.localScale=new Vector3(.48f,.55f,.38f);
        body.GetComponent<Renderer>().sharedMaterial=MakeMaterial(color);
        var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name="Head"; head.transform.SetParent(root.transform,false);
        head.transform.localPosition=new Vector3(0,1.2f,0); head.transform.localScale=Vector3.one*.48f;
        head.GetComponent<Renderer>().sharedMaterial=MakeMaterial(new Color(1f,.78f,.58f));
        var mover=root.AddComponent<TokenMover>();
    }

    private static GameObject MakeCube(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name; go.transform.position=pos; go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=MakeMaterial(color); return go;
    }
    private static Material MakeMaterial(Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null) shader=Shader.Find("Standard");
        var mat=new Material(shader); mat.color=color; return mat;
    }
}