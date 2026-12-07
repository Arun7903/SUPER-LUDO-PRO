using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PrototypeBootstrap : MonoBehaviour
{
    private readonly Color[] teamColors = {
        new Color(.88f,.16f,.16f), new Color(.12f,.42f,.88f),
        new Color(.12f,.68f,.32f), new Color(.96f,.78f,.12f)
    };
    private readonly string[] teamNames = { "RED", "BLUE", "GREEN", "YELLOW" };
    private Transform[] tokens = new Transform[4];
    private int[] steps = new int[4];
    private int currentTeam;
    private bool moving;

    void Start()
    {
        Application.targetFrameRate = 30;
        RenderSettings.ambientLight = new Color(.72f,.75f,.82f);
        var lightObject = new GameObject("Soft Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.15f;
        light.transform.rotation = Quaternion.Euler(48f,-32f,0f);
        BuildBoard(); BuildTokens(); BuildCamera(); BuildUI();
    }

    void BuildBoard()
    {
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name="Board Base"; board.transform.position=new Vector3(0,-.18f,0);
        board.transform.localScale=new Vector3(15.4f,.35f,15.4f);
        board.GetComponent<Renderer>().material.color=new Color(.16f,.18f,.22f);
        for(int x=0;x<15;x++) for(int z=0;z<15;z++)
        {
            bool path=(x>=6&&x<=8)||(z>=6&&z<=8);
            bool home=(x<6&&z<6)||(x>8&&z<6)||(x<6&&z>8)||(x>8&&z>8);
            if(!path&&!home) continue;
            var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name="Board Tile"; tile.transform.position=new Vector3(x-7,.03f,z-7);
            tile.transform.localScale=new Vector3(.94f,.12f,.94f);
            tile.GetComponent<Renderer>().material.color=path?new Color(.94f,.93f,.87f):new Color(.25f,.27f,.31f);
        }
        int[,] centers={{2,2},{12,2},{2,12},{12,12}};
        for(int t=0;t<4;t++)
        {
            var zone=GameObject.CreatePrimitive(PrimitiveType.Cube);
            zone.name=teamNames[t]+" Home";
            zone.transform.position=new Vector3(centers[t,0]-7,.16f,centers[t,1]-7);
            zone.transform.localScale=new Vector3(4.8f,.18f,4.8f);
            zone.GetComponent<Renderer>().material.color=teamColors[t];
        }
        var center=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        center.name="Center"; center.transform.position=new Vector3(0,.24f,0);
        center.transform.localScale=new Vector3(1.45f,.12f,1.45f);
        center.GetComponent<Renderer>().material.color=new Color(.96f,.78f,.18f);
    }

    void BuildTokens()
    {
        Vector3[] homes={new Vector3(-5,.65f,-5),new Vector3(5,.65f,-5),new Vector3(-5,.65f,5),new Vector3(5,.65f,5)};
        for(int t=0;t<4;t++)
        {
            var token=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            token.name=teamNames[t]+" Token"; token.transform.position=homes[t];
            token.transform.localScale=Vector3.one*.72f;
            token.GetComponent<Renderer>().material.color=teamColors[t]; tokens[t]=token.transform;
        }
    }

    void BuildCamera()
    {
        var cam=Camera.main;
        if(cam==null){var go=new GameObject("Main Camera");cam=go.AddComponent<Camera>();}
        cam.tag="MainCamera"; cam.transform.position=new Vector3(0,18,-13);
        cam.transform.rotation=Quaternion.Euler(55,0,0); cam.fieldOfView=48;
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.08f,.10f,.14f);
    }

    void BuildUI()
    {
        var root=new GameObject("Game UI"); var canvas=root.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        root.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.AddComponent<GraphicRaycaster>();
        var buttonObject=new GameObject("Roll Dice"); buttonObject.transform.SetParent(canvas.transform,false);
        buttonObject.AddComponent<Image>().color=new Color(.95f,.68f,.12f);
        var button=buttonObject.AddComponent<Button>(); button.onClick.AddListener(RollDice);
        var br=buttonObject.GetComponent<RectTransform>();
        br.anchorMin=new Vector2(.3f,.04f); br.anchorMax=new Vector2(.7f,.16f);
        br.offsetMin=Vector2.zero;br.offsetMax=Vector2.zero;
        var caption=new GameObject("Button Text").AddComponent<Text>();
        caption.transform.SetParent(buttonObject.transform,false);
        caption.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        caption.fontSize=28;caption.fontStyle=FontStyle.Bold;caption.alignment=TextAnchor.MiddleCenter;
        caption.color=Color.black;caption.text="ROLL DICE";
        var cr=caption.rectTransform;cr.anchorMin=Vector2.zero;cr.anchorMax=Vector2.one;cr.offsetMin=Vector2.zero;cr.offsetMax=Vector2.zero;
    }

    void RollDice(){if(!moving)StartCoroutine(MoveToken(currentTeam,Random.Range(1,7)));}

    IEnumerator MoveToken(int team,int count)
    {
        moving=true;
        Vector3[] starts={new Vector3(-5,.65f,-5),new Vector3(5,.65f,-5),new Vector3(-5,.65f,5),new Vector3(5,.65f,5)};
        for(int i=0;i<count;i++)
        {
            steps[team]++;
            Vector3 target=starts[team]+new Vector3(Mathf.Sin(steps[team]*.35f)*.8f,0,Mathf.Cos(steps[team]*.35f)*.8f);
            Vector3 from=tokens[team].position;float elapsed=0;
            while(elapsed<.18f){elapsed+=Time.deltaTime;tokens[team].position=Vector3.Lerp(from,target,elapsed/.18f);yield return null;}
        }
        currentTeam=(currentTeam+1)%4;moving=false;
    }
}
