using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PrototypeBootstrap : MonoBehaviour
{
    private readonly Color[] colors = {
        new Color(.88f,.16f,.16f), new Color(.12f,.42f,.88f),
        new Color(.12f,.68f,.32f), new Color(.96f,.78f,.12f)
    };
    private readonly string[] names = { "RED", "BLUE", "GREEN", "YELLOW" };
    private readonly int[] starts = { 0, 13, 26, 39 };
    private Transform[,] tokens = new Transform[4,4];
    private int[,] progress = new int[4,4];
    private Vector3[] track = new Vector3[52];
    private Text statusText;
    private Text diceText;
    private int team;
    private int dice;
    private bool busy;
    private bool rolled;
    private bool gameWon;
    private bool capturedThisMove;
    private int selectedToken;
    private bool[] activeTeams = { true, true, true, true };
    private int playerCount = 4;

    void Start()
    {
        Application.targetFrameRate = 30;
        for(int t=0;t<4;t++) for(int p=0;p<4;p++) progress[t,p]=-1;
        BuildTrack();
        RenderSettings.ambientLight = new Color(.72f,.75f,.82f);
        var lightObject=new GameObject("Soft Directional Light");
        var light=lightObject.AddComponent<Light>();
        light.type=LightType.Directional; light.intensity=1.15f;
        light.transform.rotation=Quaternion.Euler(48,-32,0);
        BuildBoard(); BuildTokens(); BuildCamera(); BuildUI(); SetPlayerCount(4); RefreshStatus();
    }

    void BuildTrack()
    {
        // 52 unique cells around the four arms of a standard 15x15 Ludo cross.
        int[,] cells = {
            {6,1},{6,2},{6,3},{6,4},{6,5},
            {5,6},{4,6},{3,6},{2,6},{1,6},{0,6},
            {0,7},{0,8},{1,8},{2,8},{3,8},{4,8},{5,8},
            {6,9},{6,10},{6,11},{6,12},{6,13},{6,14},
            {7,14},{8,14},{8,13},{8,12},{8,11},{8,10},{8,9},
            {9,8},{10,8},{11,8},{12,8},{13,8},{14,8},
            {14,7},{14,6},{13,6},{12,6},{11,6},{10,6},{9,6},
            {8,5},{8,4},{8,3},{8,2},{8,1},{8,0},
            {7,0},{6,0}
        };
        for(int i=0;i<52;i++)
            track[i]=new Vector3(cells[i,1]-7f,.28f,7f-cells[i,0]);
    }
    bool IsSafeSquare(int square)
    {
        return square==0||square==8||square==13||square==21||
               square==26||square==34||square==39||square==47;
    }

    void BuildBoard()
    {
        var baseBoard=GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseBoard.name="15x15 Ludo Board Base";
        baseBoard.transform.position=new Vector3(0,-.2f,0);
        baseBoard.transform.localScale=new Vector3(15.5f,.35f,15.5f);
        baseBoard.GetComponent<Renderer>().material.color=new Color(.12f,.14f,.18f);

        // Light tile grid keeps the board readable on low-memory phones.
        for(int row=0;row<15;row++) for(int col=0;col<15;col++)
        {
            var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name="Board Cell "+row+"-"+col;
            tile.transform.position=new Vector3(col-7f,.015f,7f-row);
            tile.transform.localScale=new Vector3(.96f,.06f,.96f);
            tile.GetComponent<Renderer>().material.color=new Color(.91f,.91f,.87f);
        }

        int[,] homeCenters={{2,2},{2,12},{12,2},{12,12}};
        for(int t=0;t<4;t++)
        {
            var home=GameObject.CreatePrimitive(PrimitiveType.Cube);
            home.name=names[t]+" Home Zone";
            home.transform.position=new Vector3(homeCenters[t,1]-7f,.12f,7f-homeCenters[t,0]);
            home.transform.localScale=new Vector3(5.85f,.16f,5.85f);
            home.GetComponent<Renderer>().material.color=colors[t];
            var inner=GameObject.CreatePrimitive(PrimitiveType.Cube);
            inner.name=names[t]+" Token Yard";
            inner.transform.position=home.transform.position+new Vector3(0,.13f,0);
            inner.transform.localScale=new Vector3(3.65f,.12f,3.65f);
            inner.GetComponent<Renderer>().material.color=new Color(.94f,.93f,.88f);
        }

        // Shared track cells.
        for(int i=0;i<52;i++)
        {
            var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name="Track "+i;
            tile.transform.position=track[i]+new Vector3(0,.08f,0);
            tile.transform.localScale=new Vector3(.91f,.12f,.91f);
            tile.GetComponent<Renderer>().material.color=(i%13==0)?colors[i/13]:(IsSafeSquare(i)?new Color(.96f,.82f,.35f):new Color(.98f,.97f,.91f));
        }

        // Six-cell colored home lanes leading toward the center.
        Vector3[][] lanes = {
            new Vector3[]{new Vector3(-6,.34f,0),new Vector3(-5,.34f,0),new Vector3(-4,.34f,0),new Vector3(-3,.34f,0),new Vector3(-2,.34f,0),new Vector3(-1,.34f,0)},
            new Vector3[]{new Vector3(0,.34f,6),new Vector3(0,.34f,5),new Vector3(0,.34f,4),new Vector3(0,.34f,3),new Vector3(0,.34f,2),new Vector3(0,.34f,1)},
            new Vector3[]{new Vector3(6,.34f,0),new Vector3(5,.34f,0),new Vector3(4,.34f,0),new Vector3(3,.34f,0),new Vector3(2,.34f,0),new Vector3(1,.34f,0)},
            new Vector3[]{new Vector3(0,.34f,-6),new Vector3(0,.34f,-5),new Vector3(0,.34f,-4),new Vector3(0,.34f,-3),new Vector3(0,.34f,-2),new Vector3(0,.34f,-1)}
        };
        for(int t=0;t<4;t++) for(int i=0;i<6;i++)
        {
            var lane=GameObject.CreatePrimitive(PrimitiveType.Cube);
            lane.name=names[t]+" Home Lane "+i;
            lane.transform.position=lanes[t][i];
            lane.transform.localScale=new Vector3(.91f,.12f,.91f);
            lane.GetComponent<Renderer>().material.color=colors[t];
        }

        var center=GameObject.CreatePrimitive(PrimitiveType.Cube);
        center.name="Finish Center";
        center.transform.position=new Vector3(0,.22f,0);
        center.transform.localScale=new Vector3(1.8f,.18f,1.8f);
        center.GetComponent<Renderer>().material.color=new Color(.96f,.78f,.18f);
    }

    Vector3 HomePosition(int t,int p)
    {
        float x=(t==0||t==2)?-4f:4f;
        float z=(t==0||t==1)?4f:-4f;
        float dx=(p%2==0)?-.75f:.75f, dz=(p<2)?-.75f:.75f;
        return new Vector3(x+dx,.28f,z+dz);
    }

    GameObject MakeTokenPart(Transform parent,string partName,PrimitiveType shape,Vector3 localPosition,Vector3 localScale,Color color)
    {
        var part=GameObject.CreatePrimitive(shape);
        part.name=partName;
        part.transform.SetParent(parent,false);
        part.transform.localPosition=localPosition;
        part.transform.localScale=localScale;
        part.GetComponent<Renderer>().material.color=color;
        var collider=part.GetComponent<Collider>();
        if(collider!=null)Destroy(collider);
        return part;
    }

    void BuildTokens()
    {
        for(int t=0;t<4;t++) for(int p=0;p<4;p++)
        {
            var root=new GameObject(names[t]+" Character "+(p+1));
            root.transform.position=HomePosition(t,p);
            tokens[t,p]=root.transform;
            MakeTokenPart(root.transform,"Body",PrimitiveType.Capsule,new Vector3(0,.42f,0),new Vector3(.48f,.58f,.42f),colors[t]);
            MakeTokenPart(root.transform,"Head",PrimitiveType.Sphere,new Vector3(0,.94f,0),new Vector3(.42f,.42f,.42f),new Color(1f,.82f,.66f));
            MakeTokenPart(root.transform,"Left Arm",PrimitiveType.Capsule,new Vector3(-.31f,.48f,0),new Vector3(.17f,.38f,.17f),colors[t]);
            MakeTokenPart(root.transform,"Right Arm",PrimitiveType.Capsule,new Vector3(.31f,.48f,0),new Vector3(.17f,.38f,.17f),colors[t]);
            MakeTokenPart(root.transform,"Left Foot",PrimitiveType.Sphere,new Vector3(-.17f,.08f,.08f),new Vector3(.25f,.16f,.34f),new Color(.12f,.13f,.16f));
            MakeTokenPart(root.transform,"Right Foot",PrimitiveType.Sphere,new Vector3(.17f,.08f,.08f),new Vector3(.25f,.16f,.34f),new Color(.12f,.13f,.16f));
            Color eyeColor=new Color(.08f,.08f,.08f);
            MakeTokenPart(root.transform,"Left Eye",PrimitiveType.Sphere,new Vector3(-.085f,1.0f,.18f),new Vector3(.055f,.07f,.035f),eyeColor);
            MakeTokenPart(root.transform,"Right Eye",PrimitiveType.Sphere,new Vector3(.085f,1.0f,.18f),new Vector3(.055f,.07f,.035f),eyeColor);
            foreach(Collider hitArea in root.GetComponentsInChildren<Collider>())
            {
                var selector=hitArea.gameObject.AddComponent<TokenTapSelector>();
                selector.owner=this; selector.teamIndex=t; selector.tokenIndex=p;
            }
        }
    }

    void BuildCamera()
    {
        var cam=Camera.main;
        if(cam==null){var go=new GameObject("Main Camera");cam=go.AddComponent<Camera>();}
        cam.tag="MainCamera"; cam.transform.position=new Vector3(0,19,-15);
        cam.transform.rotation=Quaternion.Euler(52,0,0); cam.fieldOfView=48;
        cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.06f,.08f,.12f);
    }

    void BuildUI()
    {
        var root=new GameObject("Game UI"); var canvas=root.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        root.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.AddComponent<GraphicRaycaster>();
        // UI buttons require an EventSystem with the legacy input module.
        if(FindObjectOfType<UnityEngine.EventSystems.EventSystem>()==null)
        {
            var eventSystem=new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        statusText=MakeText(canvas.transform,"Turn Status",new Vector2(.08f,.88f),new Vector2(.92f,.98f),24);
        diceText=MakeText(canvas.transform,"Dice Result",new Vector2(.35f,.75f),new Vector2(.65f,.86f),34);
        MakeButton(canvas.transform,"2 PLAYERS",new Vector2(.04f,.04f),new Vector2(.32f,.12f),delegate{SetPlayerCount(2);});
        MakeButton(canvas.transform,"3 PLAYERS",new Vector2(.36f,.04f),new Vector2(.64f,.12f),delegate{SetPlayerCount(3);});
        MakeButton(canvas.transform,"4 PLAYERS",new Vector2(.68f,.04f),new Vector2(.96f,.12f),delegate{SetPlayerCount(4);});
        MakeButton(canvas.transform,"ROLL DICE",new Vector2(.3f,.15f),new Vector2(.7f,.25f),RollDice);
        MakeButton(canvas.transform,"NEXT TOKEN",new Vector2(.32f,.28f),new Vector2(.68f,.36f),SelectNextToken);
    }

    Text MakeText(Transform parent,string objectName,Vector2 min,Vector2 max,int size)
    {
        var go=new GameObject(objectName);go.transform.SetParent(parent,false);
        var text=go.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;
        var r=text.rectTransform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
        return text;
    }

    void MakeButton(Transform parent,string caption,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action)
    {
        var go=new GameObject(caption);go.transform.SetParent(parent,false);
        go.AddComponent<Image>().color=new Color(.96f,.68f,.12f);
        var button=go.AddComponent<Button>();button.onClick.AddListener(action);
        var r=go.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
        var label=new GameObject("Label").AddComponent<Text>();label.transform.SetParent(go.transform,false);
        label.font=Resources.GetBuiltinResource<Font>("Arial.ttf");label.fontSize=24;
        label.fontStyle=FontStyle.Bold;label.alignment=TextAnchor.MiddleCenter;
        label.color=Color.black;label.text=caption;
        var lr=label.rectTransform;lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=Vector2.zero;lr.offsetMax=Vector2.zero;
    }

    void SetPlayerCount(int count)
    {
        if(busy)return;
        playerCount=count;
        // Two-player mode uses opposite seats; three-player mode omits GREEN.
        activeTeams[0]=true; activeTeams[1]=count>=3;
        activeTeams[2]=count==4; activeTeams[3]=true;
        team=0; selectedToken=0; dice=0; rolled=false; busy=false; gameWon=false;
        for(int t=0;t<4;t++) for(int p=0;p<4;p++)
        {
            progress[t,p]=-1;
            if(tokens[t,p]!=null)
            {
                tokens[t,p].gameObject.SetActive(activeTeams[t]);
                tokens[t,p].position=HomePosition(t,p);
            }
        }
        if(diceText!=null)diceText.text=""+count+" PLAYERS";
        RefreshStatus();
    }

    int NextActiveTeam(int current)
    {
        for(int offset=1;offset<=4;offset++)
        {
            int candidate=(current+offset)%4;
            if(activeTeams[candidate])return candidate;
        }
        return current;
    }

    void RefreshStatus()
    {
        if(statusText!=null) statusText.text=names[team]+" TURN  |  TOKEN "+(selectedToken+1)+"/4  |  TAP YOUR TOKEN";
    }

    void SelectNextToken()
    {
        if(busy||rolled)return;
        selectedToken=(selectedToken+1)%4;RefreshStatus();
    }

    public void SelectToken(int teamIndex,int tokenIndex)
    {
        if(busy||rolled||gameWon||teamIndex!=team)return;
        selectedToken=tokenIndex;
        RefreshStatus();
    }

    void RollDice()
    {
        if(busy||rolled||gameWon)return;
        dice=Random.Range(1,7);diceText.text="DICE: "+dice;
        rolled=true;
        if(progress[team,selectedToken]<0)
        {
            if(dice==6) StartCoroutine(EnterToken());
            else EndTurn();
        }
        else StartCoroutine(MoveToken());
    }

    IEnumerator EnterToken()
    {
        busy=true;
        progress[team,selectedToken]=0;
        Vector3 target=track[starts[team]];
        yield return Animate(tokens[team,selectedToken],target);
        busy=false;
        if(dice!=6) EndTurn(); else {rolled=false;RefreshStatus();}
    }

    IEnumerator MoveToken()
    {
        busy=true;
        capturedThisMove=false;
        int next=progress[team,selectedToken]+dice;
        if(next>57){busy=false;EndTurn();yield break;}
        for(int i=0;i<dice && progress[team,selectedToken]<57;i++)
        {
            progress[team,selectedToken]++;
            Vector3 target=PositionFor(team,progress[team,selectedToken]);
            yield return Animate(tokens[team,selectedToken],target);
        }
        // Capture only on the final landing square, never while passing over a token.
        if(progress[team,selectedToken]>=0 && progress[team,selectedToken]<52)
            CaptureOpponents();
        busy=false;
        if(AllTokensFinished(team)){gameWon=true;statusText.text=names[team]+" WINS!";diceText.text="GAME OVER";rolled=false;yield break;}
        if(dice!=6 && !capturedThisMove) EndTurn(); else {rolled=false;RefreshStatus();}
    }

    void CaptureOpponents()
    {
        int landed=(starts[team]+progress[team,selectedToken])%52;
        if(IsSafeSquare(landed))return;
        for(int other=0;other<4;other++)
        {
            if(other==team || !activeTeams[other])continue;
            for(int p=0;p<4;p++)
            {
                if(progress[other,p]<0||progress[other,p]>=52)continue;
                int otherSquare=(starts[other]+progress[other,p])%52;
                if(otherSquare==landed)
                {
                    progress[other,p]=-1;
                    tokens[other,p].position=HomePosition(other,p);
                    capturedThisMove=true;
                }
            }
        }
    }

    bool AllTokensFinished(int t)
    {
        for(int p=0;p<4;p++) if(progress[t,p]!=57) return false;
        return true;
    }

    Vector3 PositionFor(int t,int step)
    {
        if(step<52)return track[(starts[t]+step)%52];
        int laneStep=step-52;
        if(t==0)return new Vector3(-6f+laneStep,.28f,0f);
        if(t==1)return new Vector3(0f,.28f,6f-laneStep);
        if(t==2)return new Vector3(6f-laneStep,.28f,0f);
        return new Vector3(0f,.28f,-6f+laneStep);
    }

    IEnumerator Animate(Transform item,Vector3 target)
    {
        Vector3 from=item.position;
        Transform leftArm=item.Find("Left Arm");
        Transform rightArm=item.Find("Right Arm");
        Quaternion leftRest=leftArm!=null?leftArm.localRotation:Quaternion.identity;
        Quaternion rightRest=rightArm!=null?rightArm.localRotation:Quaternion.identity;
        float elapsed=0f;
        while(elapsed<.24f)
        {
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/.24f);
            item.position=Vector3.Lerp(from,target,t);
            float swing=Mathf.Sin(t*Mathf.PI*4f)*28f;
            if(leftArm!=null)leftArm.localRotation=leftRest*Quaternion.Euler(swing,0,0);
            if(rightArm!=null)rightArm.localRotation=rightRest*Quaternion.Euler(-swing,0,0);
            yield return null;
        }
        item.position=target;
        if(leftArm!=null)leftArm.localRotation=leftRest;
        if(rightArm!=null)rightArm.localRotation=rightRest;
    }

    void EndTurn()
    {
        rolled=false;team=NextActiveTeam(team);selectedToken=0;
        diceText.text="";RefreshStatus();
    }
}

public class TokenTapSelector : MonoBehaviour
{
    public PrototypeBootstrap owner;
    public int teamIndex;
    public int tokenIndex;

    void OnMouseDown()
    {
        if(owner!=null) owner.SelectToken(teamIndex,tokenIndex);
    }
}
