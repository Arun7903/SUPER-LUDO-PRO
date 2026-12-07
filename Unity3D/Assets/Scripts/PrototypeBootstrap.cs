using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PrototypeBootstrap : MonoBehaviour
{
    private readonly Color[] teamColors = {
        new Color(0.88f, 0.16f, 0.16f), new Color(0.12f, 0.42f, 0.88f),
        new Color(0.12f, 0.68f, 0.32f), new Color(0.96f, 0.78f, 0.12f)
    };
    private readonly string[] teamNames = { "RED", "BLUE", "GREEN", "YELLOW" };
    private Transform[] tokens = new Transform[4];
    private int[] steps = new int[4];
    private int currentTeam;
    private int lastRoll = 1;
    private bool moving;

    void Start()
    {
        Application.targetFrameRate = 30;
        BuildLighting();
        BuildBoard();
        BuildTokens();
        BuildCamera();
        BuildUI();
    }

    void BuildLighting()
    {
        RenderSettings.ambientLight = new Color(.72f, .75f, .82f);
        var lightObject = new GameObject("Soft Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
    }

    void BuildBoard()
    {
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Board Base";
        board.transform.position = new Vector3(0, -.18f, 0);
        board.transform.localScale = new Vector3(15.4f, .35f, 15.4f);
        board.GetComponent<Renderer>().material.color = new Color(.16f,.18f,.22f);

        for (int x = 0; x < 15; x++)
        for (int z = 0; z < 15; z++)
        {
            bool path = (x >= 6 && x <= 8) || (z >= 6 && z <= 8);
            bool home = (x < 6 && z < 6) || (x > 8 && z < 6) ||
                        (x < 6 && z > 8) || (x > 8 && z > 8);
            if (!path && !home) continue;
            var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = "Board Tile";
            tile.transform.position = new Vector3(x - 7, .03f, z - 7);
            tile.transform.localScale = new Vector3(.94f,.12f,.94f);
            var renderer = tile.GetComponent<Renderer>();
            renderer.material.color = path ? new Color(.94f,.93f,.87f) : new Color(.25f,.27f,.31f);
        }

        int[,] centers = { {2,2},{12,2},{2,12},{12,12} };
        for (int t = 0; t < 4; t++)
        {
            var zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            zone.name = teamNames[t] + " Home";
            zone.transform.position = new Vector3(centers[t,0]-7, .16f, centers[t,1]-7);
            zone.transform.localScale = new Vector3(4.8f,.18f,4.8f);
            zone.GetComponent<Renderer>().material.color = teamColors[t];
        }
        var center = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        center.name = "Center";
        center.transform.position = new Vector3(0,.24f,0);
        center.transform.localScale = new Vector3(1.45f,.12f,1.45f);
        center.GetComponent<Renderer>().material.color = new Color(.96f,.78f,.18f);
    }

    void BuildTokens()
    {
        Vector3[] homes = { new Vector3(-5,-5), new Vector3(5,-5), new Vector3(-5,5), new Vector3(5,5) };
        for (int t=0;t<4;t++)
        {
            var token = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            token.name = teamNames[t] + " Token";
            token.transform.position = new Vector3(homes[t].x,.65f,homes[t].y);
            token.transform.localScale = Vector3.one * .72f;
            token.GetComponent<Renderer>().material.color = teamColors[t];
            tokens[t] = token.transform;
        }
    }

    void BuildCamera()
    {
        var cam = Camera.main;
        if (cam == null) { var go = new GameObject("Main Camera"); cam = go.AddComponent<Camera>(); }
        cam.transform.position = new Vector3(0,18,-13);
        cam.transform.rotation = Quaternion.Euler(55,0,0);
        cam.fieldOfView = 48;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.08f,.10f,.14f);
    }

    void BuildUI()
    {
        var canvasObject = new GameObject("Game UI");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();
        var panel = new GameObject("Control Panel");
        panel.transform.SetParent(canvas.transform,false);
        var image = panel.AddComponent<Image>();
        image.color = new Color(.04f,.05f,.08f,.88f);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.18f,.02f); rect.anchorMax = new Vector2(.82f,.16f);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var label = new GameObject("Status").AddComponent<Text>();
        label.transform.SetParent(panel.transform,false);
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 28; label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white; label.text = "SUPER LUDO 3D  |  RED'S TURN";
        var lr = label.rectTransform; lr.anchorMin=Vector2.zero; lr.anchorMax=Vector2.one; lr.offsetMin=Vector2.zero; lr.offsetMax=Vector2.zero;
        var buttonObject = new GameObject("Roll Dice");
        buttonObject.transform.SetParent(canvas.transform,false);
        var buttonImage = buttonObject.AddComponent<Image>(); buttonImage.color = new Color(.95f,.68f,.12f);
        var button = buttonObject.AddComponent<Button>(); button.onClick.AddListener(RollDice);
        var br = buttonObject.GetComponent<RectTransform>();
        br.anchorMin=new Vector2(.35f,.19f); br.anchorMax=new Vector2(.65f,.29f); br.offsetMin=Vector2.zero; br.offsetMax=Vector2.zero;
        var text = new GameObject("Button Text").AddComponent<Text>();
        text.transform.SetParent(buttonObject.transform,false); text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize=30; text.fontStyle=FontStyle.Bold; text.alignment=TextAnchor.MiddleCenter; text.color=Color.black; text.text="ROLL DICE";
        var tr=text.rectTransform; tr.anchorMin=Vector2.zero; tr.anchorMax=Vector2.one; tr.offsetMin=Vector2.zero; tr.offsetMax=Vector2.zero;
    }

    void RollDice()
    {
        if (moving) return;
        lastRoll = Random.Range(1,7);
        StartCoroutine(MoveToken(currentTeam, lastRoll));
    }

    IEnumerator MoveToken(int team, int count)
    {
        moving = true;
        Vector3[] path = new Vector3[4] {
            new Vector3(-5, .65f, -5), new Vector3(5,.65f,-5),
            new Vector3(5,.65f,5), new Vector3(-5,.65f,5)
        };
        for (int i=0;i<count;i++)
        {
            steps[team]++;
            Vector3 target = path[team] + new Vector3(Mathf.Sin(steps[team]*.35f)*.8f,0,Mathf.Cos(steps[team]*.35f)*.8f);
            float elapsed=0; Vector3 start=tokens[team].position;
            while(elapsed<.18f)
            {
                elapsed += Time.deltaTime;
                tokens[team].position=Vector3.Lerp(start,target,elapsed/.18f);
                yield return null;
            }
        }
        currentTeam=(currentTeam+1)%4;
        moving=false;
    }
}
