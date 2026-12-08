using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[System.Serializable] public class LudoNetServerEvent { public string type; public string roomCode; public string message; public int maxPlayers; public int seat; public LudoNetServerAction action; public LudoNetServerState gameState; public LudoNetServerState state; public LudoNetPlayer[] players; }
[System.Serializable] public class LudoNetServerAction { public string kind; public int token; public int dice; public bool noMove; public bool won; }
[System.Serializable] public class LudoNetServerState { public int turn; public int dice; public int[] tokens; }
[System.Serializable] public class LudoNetPlayer { public int seat; public string name; public bool connected; }

public class LudoBootstrap : MonoBehaviour
{
    static readonly Color[] Colors = {
        new Color(.91f,.16f,.18f), new Color(.12f,.66f,.31f),
        new Color(1f,.76f,.12f), new Color(.12f,.40f,.91f)
    };
    static readonly string[] Names = { "RED", "GREEN", "YELLOW", "BLUE" };
    static readonly int[] Starts = { 0, 13, 26, 39 };
    static readonly int[] Safe = { 0, 8, 13, 21, 26, 34, 39, 47 };
    readonly List<GameObject>[] pawns = new List<GameObject>[4];
    readonly int[,] progress = new int[4,4];
    readonly Vector3[] track = new Vector3[52];
    readonly Vector3[,] homeLane = new Vector3[4,6];
    readonly bool[] active = { true,true,true,true };
    int playerCount=4, turn=0, dice=0, consecutiveSix=0;
    bool rolled=false, gameOver=false, busy=false, soundOn=true, showMenu=true, showSettings=false, showOnline=false, showExitConfirm=false, showSplash=true;
    int winner=-1;
    Camera cam;
    AudioSource audioSource;
    GameObject diceObject;
    TextMesh diceLabel;
    Material[] playerMats = new Material[4];
    Material boardMat, tileMat, whiteMat, darkMat, skinMat, goldMat, trimMat;
    string message="Choose players and start the game";
    string playerName="Player", roomCode="", onlineStatus="Not connected";
    bool onlineGame=false; int onlineSeat=-1;
    LudoNetPlayer[] lobbyPlayers = new LudoNetPlayer[0];
    LudoOnlineClient onlineClient;
    Texture2D splashTexture;
    int lastHandledTouchFrame = -1;


    static Texture2D blueButtonTexture, blueButtonHoverTexture, blueButtonPressedTexture, menuPanelTexture;
    Texture2D MakeButtonTexture(Color color) {
        Texture2D texture=new Texture2D(1,1,TextureFormat.RGBA32,false);
        texture.SetPixel(0,0,color);
        texture.Apply();
        return texture;
    }
    void ApplyBlueButtonStyle() {
        if(blueButtonTexture==null) blueButtonTexture=MakeButtonTexture(new Color(.05f,.32f,.82f,1f));
        if(blueButtonHoverTexture==null) blueButtonHoverTexture=MakeButtonTexture(new Color(.10f,.48f,1f,1f));
        if(blueButtonPressedTexture==null) blueButtonPressedTexture=MakeButtonTexture(new Color(.28f,.82f,1f,1f));
        GUIStyle button=GUI.skin.button;
        button.normal.background=blueButtonTexture;
        button.hover.background=blueButtonHoverTexture;
        button.active.background=blueButtonPressedTexture;
        button.focused.background=blueButtonHoverTexture;
        button.normal.textColor=Color.white;
        button.hover.textColor=Color.white;
        button.active.textColor=new Color(.02f,.10f,.25f);
        button.focused.textColor=Color.white;
        button.border=new RectOffset(8,8,6,6);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() {
        if (FindObjectOfType<LudoBootstrap>() == null)
            new GameObject("SUPER LUDO PRO").AddComponent<LudoBootstrap>();
    }

    void Start() {
        // Enter immersive landscape gameplay and hide Android system bars.
        Screen.orientation=ScreenOrientation.LandscapeLeft;
        Screen.fullScreen=true;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        ApplyImmersiveFullscreen();
        splashTexture=Resources.Load<Texture2D>("SuperLudoSplash");
        Input.simulateMouseWithTouches=true;

        Application.targetFrameRate=60;
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) progress[p,i]=-1;
        boardMat=Mat(new Color(.10f,.13f,.20f)); tileMat=Mat(new Color(.94f,.93f,.87f));
        whiteMat=Mat(Color.white); darkMat=Mat(new Color(.12f,.15f,.22f));
        skinMat=Mat(new Color(1f,.78f,.60f)); goldMat=Mat(new Color(1f,.72f,.12f)); trimMat=Mat(new Color(.035f,.075f,.15f));
        for(int p=0;p<4;p++) playerMats[p]=Mat(Colors[p]);
        BuildTrackCoordinates(); SetupCamera(); UpdateCameraFraming(); SetupAudio(); BuildBoard(); BuildDice(); BuildPawns();
        onlineClient=GetComponent<LudoOnlineClient>();
        if(onlineClient==null) onlineClient=gameObject.AddComponent<LudoOnlineClient>();
        onlineClient.OnServerMessage += HandleOnlineMessage;
        message=PlayerLabel(0)+" (RED): roll the dice";
    }
    void HandleOnlineMessage(string text) {
        if(string.IsNullOrWhiteSpace(text)) return;
        if(text=="Connected") { onlineStatus="Connected to server"; return; }
        if(text=="Disconnected") { onlineStatus="Disconnected from server"; onlineGame=false; return; }
        if(text.StartsWith("Network error:") || text.StartsWith("Message parse error:") || text=="Not connected to online server") { onlineStatus=text; return; }
        try {
            var evt=JsonUtility.FromJson<LudoNetServerEvent>(text);
            if(evt==null) return;
            if(!string.IsNullOrEmpty(evt.roomCode)) { roomCode=evt.roomCode; onlineStatus=evt.type+": room "+roomCode; }
            if(evt.players!=null) lobbyPlayers=evt.players;
            if(evt.type=="created" || evt.type=="joined") onlineSeat=evt.seat;
            if(evt.type=="room_update") onlineStatus="Room "+roomCode+" — "+lobbyPlayers.Length+" player(s)";
            if(evt.type=="game_started") {
                onlineGame=true; showOnline=false; showMenu=false;
                playerCount=evt.players==null?2:evt.players.Length;
                for(int p=0;p<4;p++) active[p]=p<playerCount;
                ResetGame();
                if(evt.gameState!=null) ApplyOnlineState(evt.gameState);
                message="ONLINE GAME STARTED";
            }
            if(evt.type=="game_action" && evt.action!=null) {
                if(evt.action.kind=="roll") {
                    dice=evt.action.dice; rolled=!evt.action.noMove;
                    if(evt.state!=null) ApplyOnlineState(evt.state);
                    if(evt.action.noMove) rolled=false;
                    message=Names[Mathf.Clamp(evt.seat,0,3)]+" rolled "+dice+(evt.action.noMove?" — no valid move":"");
                } else if(evt.action.kind=="move") {
                    rolled=false;
                    if(evt.state!=null) ApplyOnlineState(evt.state);
                    if(evt.action.won) { gameOver=true; winner=evt.seat; message=Names[winner]+" WINS!"; }
                }
            }
            if(evt.type=="error" && !string.IsNullOrEmpty(evt.message)) onlineStatus=evt.message;
        } catch(Exception e) { onlineStatus="Message parse error: "+e.Message; }
    }
    void ApplyOnlineState(LudoNetServerState state) {
        if(state==null) return;
        turn=Mathf.Clamp(state.turn,0,Mathf.Max(0,playerCount-1));
        if(state.tokens==null || state.tokens.Length<16) return;
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) { progress[p,i]=state.tokens[p*4+i]; pawns[p][i].transform.position=PawnPosition(p,i); }
    }
    void SetupAudio() {
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false;
        audioSource.volume=.18f;
    }
    void PlayTone(float frequency, float duration) {
        if(!soundOn || audioSource==null) return;
        int rate=22050, count=Mathf.CeilToInt(rate*duration);
        AudioClip clip=AudioClip.Create("Ludo UI tone",count,1,rate,false);
        float[] samples=new float[count];
        for(int i=0;i<count;i++) {
            float envelope=1f-(float)i/count;
            samples[i]=Mathf.Sin(2f*Mathf.PI*frequency*i/rate)*envelope*.18f;
        }
        clip.SetData(samples,0);
        audioSource.PlayOneShot(clip);
    }
    Material Mat(Color c) {
        // Use shaders that match the project's active render pipeline.
        // Selecting URP/Lit in a Built-in Render Pipeline project produces
        // Unity's magenta error material on Android.
        Shader shader=null;
        if(GraphicsSettings.currentRenderPipeline!=null) {
            shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Universal Render Pipeline/Simple Lit");
            if(shader==null) shader=Shader.Find("Universal Render Pipeline/Unlit");
        } else {
            shader=Shader.Find("Standard");
            if(shader==null) shader=Shader.Find("Legacy Shaders/Diffuse");
            if(shader==null) shader=Shader.Find("Unlit/Color");
        }
        if(shader==null) {
            Debug.LogError("SUPER LUDO PRO: No compatible shader found for the active render pipeline.");
            return null;
        }
        Material material=new Material(shader);
        if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",c);
        if(material.HasProperty("_Color")) material.SetColor("_Color",c);
        material.color=c;
        Debug.Log("SUPER LUDO PRO: Using material shader "+shader.name);
        return material;
    }
    void SetupCamera() {
        var go=new GameObject("Main Camera"); cam=go.AddComponent<Camera>(); go.tag="MainCamera";
        // Straight top-down camera: keep the complete square board centered and visible.
        go.transform.position=new Vector3(0,20,0);
        go.transform.rotation=Quaternion.Euler(90,0,0);
        cam.orthographic=true;
        cam.orthographicSize=6.9f; // Initial value; UpdateCameraFraming adapts it to each device aspect ratio.
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.035f,.055f,.095f);
        cam.cullingMask=~0;
        cam.enabled=true;
        var lightGo=new GameObject("Board Light"); var l=lightGo.AddComponent<Light>();
        l.type=LightType.Directional; l.intensity=1.25f; lightGo.transform.rotation=Quaternion.Euler(48,-28,0);
    }
    void UpdateCameraFraming() {
        if(cam==null) return;
        // The board is 13 world units square. Orthographic size is half the
        // vertical view; widen it on narrow landscape screens so the full
        // board remains visible on phones and tablets with different ratios.
        float aspect=(float)Mathf.Max(1,Screen.width)/Mathf.Max(1,Screen.height);
        float halfBoard=6.5f;
        float margin=1.08f;
        cam.orthographic=true;
        cam.aspect=aspect;
        cam.orthographicSize=Mathf.Max(halfBoard,halfBoard/Mathf.Max(.5f,aspect))*margin;
    }
    GameObject Cube(string n,Vector3 p,Vector3 s,Material m) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.position=p; g.transform.localScale=s;
        g.GetComponent<Renderer>().material=m; return g;
    }
    GameObject Sphere(string n,Vector3 p,Vector3 s,Material m) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name=n; g.transform.position=p; g.transform.localScale=s;
        g.GetComponent<Renderer>().material=m; return g;
    }
    void BuildTrackCoordinates() {
        // 13 spaces per side, arranged as a square loop.
        // Continuous 52-space square loop: 13 spaces on each side, no duplicated corners.
        for(int i=0;i<13;i++) {
            float step=.45f;
            track[i]=new Vector3(-2.7f+i*step,.30f,-2.7f);
            track[13+i]=new Vector3(2.7f,.30f,-2.25f+i*step);
            track[26+i]=new Vector3(2.25f-i*step,.30f,2.7f);
            track[39+i]=new Vector3(-2.7f,.30f,2.25f-i*step);
        }
        // Dedicated colored home lanes lead toward the center.
        for(int p=0;p<4;p++) for(int i=0;i<6;i++) {
            float d=1.95f-i*.39f;
            if(p==0) homeLane[p,i]=new Vector3(-d,.40f,-.65f);
            if(p==1) homeLane[p,i]=new Vector3(.65f,.40f,-d);
            if(p==2) homeLane[p,i]=new Vector3(d,.40f,.65f);
            if(p==3) homeLane[p,i]=new Vector3(-.65f,.40f,d);
        }
    }
    Vector3 HomePos(int p,int i) {
        float cx=(p==0||p==3)?-4.35f:4.35f, cz=(p==0||p==1)?-4.35f:4.35f;
        return new Vector3(cx+(i%2)*1.05f-.52f,.42f,cz+(i/2)*1.05f-.52f);
    }
    void BuildSafeStar(Vector3 tilePosition) {
        var star=new GameObject("Golden safe star");
        star.transform.position=tilePosition+Vector3.up*.086f;
        var mesh=new Mesh();
        var vertices=new Vector3[11];
        vertices[0]=Vector3.zero;
        for(int i=0;i<10;i++) {
            float angle=(90f+i*36f)*Mathf.Deg2Rad;
            float radius=(i%2==0)?.145f:.067f;
            vertices[i+1]=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
        }
        var triangles=new List<int>();
        for(int i=0;i<10;i++) {
            int a=i+1, b=((i+1)%10)+1;
            triangles.Add(0); triangles.Add(b); triangles.Add(a);
            triangles.Add(0); triangles.Add(a); triangles.Add(b);
        }
        mesh.vertices=vertices; mesh.triangles=triangles.ToArray(); mesh.RecalculateNormals();
        star.AddComponent<MeshFilter>().sharedMesh=mesh;
        star.AddComponent<MeshRenderer>().material=goldMat;
    }
    void BuildBoard() {
        Cube("Board shadow",new Vector3(0,-.25f,0),new Vector3(13.35f,.28f,13.35f),trimMat);
        Cube("Board gold rim",new Vector3(0,-.085f,0),new Vector3(13.12f,.12f,13.12f),goldMat);
        Cube("Board base",Vector3.zero,new Vector3(13,.38f,13),boardMat);
        Vector3[] centers={new Vector3(-4.35f,.24f,-4.35f),new Vector3(4.35f,.24f,-4.35f),new Vector3(4.35f,.24f,4.35f),new Vector3(-4.35f,.24f,4.35f)};
        for(int p=0;p<4;p++) {
            Cube(Names[p]+" home outer trim",centers[p]+Vector3.up*.035f,new Vector3(3.48f,.22f,3.48f),goldMat);
            Cube(Names[p]+" home",centers[p]+Vector3.up*.075f,new Vector3(3.35f,.18f,3.35f),playerMats[p]);
            Cube(Names[p]+" home inset",centers[p]+Vector3.up*.17f,new Vector3(2.92f,.025f,2.92f),playerMats[p]);
            for(int i=0;i<4;i++) {
                var pad=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name=Names[p]+" character pad";
                pad.transform.position=HomePos(p,i)+Vector3.up*.02f;
                pad.transform.localScale=new Vector3(.78f,.08f,.78f);
                pad.GetComponent<Renderer>().material=darkMat;
            }
        }
        for(int i=0;i<52;i++) {
            Material m=tileMat;
            for(int p=0;p<4;p++) if(i==Starts[p]) m=playerMats[p];
            bool safe=false; foreach(int s in Safe) if(i==s) safe=true;
            Cube(safe?"Safe star tile":"Track "+i,track[i],new Vector3(.40f,.14f,.40f),m);
            if(safe) BuildSafeStar(track[i]);
        }
        for(int p=0;p<4;p++) for(int i=0;i<6;i++)
            Cube(Names[p]+" lane "+i,homeLane[p,i],new Vector3(.34f,.15f,.34f),playerMats[p]);
        // Total playable path tiles: 52 outer track + 24 colored home-lane tiles = 76.
        Debug.Log("SUPER LUDO PRO: Board built with 52 outer track tiles and 24 home-lane tiles (76 total).");
        Cube("Finish gold surround",new Vector3(0,.30f,0),new Vector3(1.62f,.22f,1.62f),goldMat);
        Cube("Finish center",new Vector3(0,.42f,0),new Vector3(1.45f,.18f,1.45f),whiteMat);
        for(int p=0;p<4;p++) {
            Vector3 c=p==0?new Vector3(-.35f,.43f,-.35f):p==1?new Vector3(.35f,.43f,-.35f):p==2?new Vector3(.35f,.43f,.35f):new Vector3(-.35f,.43f,.35f);
            Cube("Finish "+Names[p],c,new Vector3(.55f,.12f,.55f),playerMats[p]);
        }
    }
    void BuildDice() {
        // Large physical die near the lower edge of the board; tap it to roll.
        diceObject=GameObject.CreatePrimitive(PrimitiveType.Cube);
        diceObject.name="Touch To Roll Dice";
        diceObject.transform.position=new Vector3(0,.92f,-5.45f);
        diceObject.transform.localScale=new Vector3(1.35f,.90f,1.35f);
        diceObject.GetComponent<Renderer>().material=whiteMat;
        var labelObject=new GameObject("Dice Number");
        labelObject.transform.SetParent(diceObject.transform,false);
        labelObject.transform.localPosition=new Vector3(0,.53f,0);
        labelObject.transform.localRotation=Quaternion.Euler(-90,0,0);
        diceLabel=labelObject.AddComponent<TextMesh>();
        diceLabel.text="TAP";
        diceLabel.anchor=TextAnchor.MiddleCenter;
        diceLabel.alignment=TextAlignment.Center;
        diceLabel.fontSize=72;
        diceLabel.characterSize=.018f;
        diceLabel.color=new Color(.08f,.12f,.20f);
        diceLabel.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
    }
    void BuildPawns() {
        // Overhead-readable 3D cartoon people: head, torso, arms and legs are
        // deliberately spread across the board plane so they remain recognizable
        // with the straight top-down Ludo camera.
        for(int p=0;p<4;p++) {
            pawns[p]=new List<GameObject>();
            for(int i=0;i<4;i++) {
                var root=new GameObject(Names[p]+" character "+(i+1));
                var tokenBase=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tokenBase.name="Token gold base"; tokenBase.transform.SetParent(root.transform,false);
                tokenBase.transform.localPosition=new Vector3(0,.13f,0);
                tokenBase.transform.localScale=new Vector3(.66f,.10f,.66f);
                tokenBase.GetComponent<Renderer>().material=goldMat;
                var inset=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                inset.name="Token color inset"; inset.transform.SetParent(root.transform,false);
                inset.transform.localPosition=new Vector3(0,.19f,0);
                inset.transform.localScale=new Vector3(.54f,.055f,.54f);
                inset.GetComponent<Renderer>().material=playerMats[p];
                // Rounded colored torso, oriented from head (top) toward feet.
                var torso=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                torso.name="Character torso"; torso.transform.SetParent(root.transform,false);
                torso.transform.localPosition=new Vector3(0,.28f,.02f);
                torso.transform.localRotation=Quaternion.Euler(90,0,0);
                torso.transform.localScale=new Vector3(.34f,.30f,.72f);
                torso.GetComponent<Renderer>().material=playerMats[p];
                // Large skin-tone head with eyes facing the overhead camera.
                var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name="Character head"; head.transform.SetParent(root.transform,false);
                head.transform.localPosition=new Vector3(0,.48f,-.43f);
                head.transform.localScale=new Vector3(.48f,.20f,.48f);
                head.GetComponent<Renderer>().material=skinMat;
                // Two visible eyes on the upward-facing side of the head.
                for(int eye=0;eye<2;eye++) {
                    var e=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    e.name=eye==0?"Left eye":"Right eye"; e.transform.SetParent(root.transform,false);
                    e.transform.localPosition=new Vector3(eye==0?-.105f:.105f,.595f,-.48f);
                    e.transform.localScale=new Vector3(.075f,.035f,.09f);
                    e.GetComponent<Renderer>().material=darkMat;
                }
                var collar=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                collar.name="White collar"; collar.transform.SetParent(root.transform,false);
                collar.transform.localPosition=new Vector3(0,.54f,-.22f);
                collar.transform.localScale=new Vector3(.23f,.055f,.12f);
                collar.GetComponent<Renderer>().material=whiteMat;
                // Small colored cap, offset so it does not hide the face.
                var cap=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cap.name="Team cap"; cap.transform.SetParent(root.transform,false);
                cap.transform.localPosition=new Vector3(0,.59f,-.62f);
                cap.transform.localScale=new Vector3(.30f,.09f,.20f);
                cap.GetComponent<Renderer>().material=playerMats[p];
                // Arms extend sideways and legs extend toward the bottom of the token.
                for(int side=-1;side<=1;side+=2) {
                    var arm=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    arm.name=side<0?"Left arm":"Right arm"; arm.transform.SetParent(root.transform,false);
                    arm.transform.localPosition=new Vector3(side*.32f,.25f,-.02f);
                    arm.transform.localRotation=Quaternion.Euler(0,0,90);
                    arm.transform.localScale=new Vector3(.13f,.24f,.13f);
                    arm.GetComponent<Renderer>().material=playerMats[p];
                    var leg=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    leg.name=side<0?"Left leg":"Right leg"; leg.transform.SetParent(root.transform,false);
                    leg.transform.localPosition=new Vector3(side*.12f,.20f,.43f);
                    leg.transform.localRotation=Quaternion.Euler(90,0,0);
                    leg.transform.localScale=new Vector3(.14f,.25f,.14f);
                    leg.GetComponent<Renderer>().material=darkMat;
                }
                root.transform.position=HomePos(p,i);
                pawns[p].Add(root);
            }
        }
    }
    string PlayerLabel(int p) { return Names[p]; }
    int GlobalIndex(int p,int step) { return (Starts[p]+step)%52; }
    Vector3 PawnPosition(int p,int i) {
        int s=progress[p,i];
        if(s<0) return HomePos(p,i);
        if(s<52) return track[GlobalIndex(p,s)];
        if(s<58) return homeLane[p,s-52];
        return new Vector3(0,.48f,0)+new Vector3((i%2)*.18f,0,(i/2)*.18f);
    }
    bool IsSafe(int index) { foreach(int s in Safe) if(s==index) return true; return false; }
    bool CanMove(int p,int i) {
        int s=progress[p,i];
        if(s==-1) return dice==6;
        if(s>=58) return false;
        return s+dice<=58;
    }
    void RollDice() {
        if(onlineGame) { if(onlineSeat==turn && !rolled && !busy) onlineClient.SendAction("roll"); return; }
        if(rolled||gameOver||busy) return;
        // A player may roll a six at most twice in succession.
        // After two sixes, the next roll is restricted to 1–5.
        dice=consecutiveSix>=2?UnityEngine.Random.Range(1,6):UnityEngine.Random.Range(1,7);
        PlayTone(420f+dice*55f,.12f);
        if(diceLabel!=null) diceLabel.text=dice.ToString();
        if(diceObject!=null) StartCoroutine(AnimateDice());
        rolled=true;
        if(dice==6) consecutiveSix++;
        else consecutiveSix=0;
        bool any=false; for(int i=0;i<4;i++) if(CanMove(turn,i)) any=true;
        message=PlayerLabel(turn)+" ("+Names[turn]+") rolled "+dice+(any?" — choose a token":" — no valid move");
        if(!any) { rolled=false; NextTurn(); }
    }
    IEnumerator AnimateDice() {
        if(diceObject==null) yield break;
        Quaternion start=diceObject.transform.rotation;
        Quaternion end=Quaternion.Euler(UnityEngine.Random.Range(0,4)*90f,0,UnityEngine.Random.Range(0,4)*90f);
        float elapsed=0;
        while(elapsed<.42f) {
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/.42f);
            diceObject.transform.rotation=Quaternion.Slerp(start,end,t);
            yield return null;
        }
        diceObject.transform.rotation=end;
    }
    IEnumerator AnimateMove(int p,int i,Vector3 destination) {
        busy=true; Vector3 start=pawns[p][i].transform.position; float elapsed=0;
        while(elapsed<.28f) {
            elapsed+=Time.deltaTime; float t=Mathf.Clamp01(elapsed/.28f);
            pawns[p][i].transform.position=Vector3.Lerp(start,destination,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.35f);
            Transform root=pawns[p][i].transform;
            float swing=Mathf.Sin(elapsed*24f)*28f;
            if(root.childCount>8) {
                root.GetChild(5).localRotation=Quaternion.Euler(0,0,90f+swing*.45f);
                root.GetChild(6).localRotation=Quaternion.Euler(0,0,90f-swing*.45f);
                root.GetChild(7).localRotation=Quaternion.Euler(90f,0,swing*.35f);
                root.GetChild(8).localRotation=Quaternion.Euler(90f,0,-swing*.35f);
            }
            yield return null;
        }
        pawns[p][i].transform.position=destination;
        if(pawns[p][i].transform.childCount>8) {
            pawns[p][i].transform.GetChild(5).localRotation=Quaternion.Euler(0,0,90f);
            pawns[p][i].transform.GetChild(6).localRotation=Quaternion.Euler(0,0,90f);
            pawns[p][i].transform.GetChild(7).localRotation=Quaternion.Euler(90f,0,0);
            pawns[p][i].transform.GetChild(8).localRotation=Quaternion.Euler(90f,0,0);
        }
        busy=false;
    }
    void MovePawn(int i) {
        if(onlineGame) { if(onlineSeat==turn && rolled && !busy && CanMove(turn,i)) onlineClient.SendAction("move",i); return; }
        MovePawnLocal(i);
    }
    void MovePawnLocal(int i) {
        if(!rolled||busy||!CanMove(turn,i)) return;
        int p=turn; int old=progress[p,i];
        progress[p,i]=old<0?0:old+dice;
        PlayTone(620f,.09f);
        StartCoroutine(AnimateMove(p,i,PawnPosition(p,i)));
        if(progress[p,i]<52) {
            int landed=GlobalIndex(p,progress[p,i]);
            if(!IsSafe(landed)) for(int op=0;op<4;op++) if(op!=p)
                for(int j=0;j<4;j++) if(progress[op,j]>=0&&progress[op,j]<52&&GlobalIndex(op,progress[op,j])==landed) {
                    progress[op,j]=-1; pawns[op][j].transform.position=HomePos(op,j);
                    message="Captured "+Names[op]+" token!";
                }
        }
        bool won=true; for(int j=0;j<4;j++) if(progress[p,j]!=58) won=false;
        rolled=false;
        if(won) { gameOver=true; winner=p; message=PlayerLabel(p)+" ("+Names[p]+") WINS!"; PlayTone(880f,.45f); return; }
        if(dice!=6) NextTurn(); else message=Names[p]+" rolled a six — play again";
    }
    void NextTurn() { for(int n=0;n<4;n++) { turn=(turn+1)%4; if(active[turn]) break; } if(!gameOver) message=PlayerLabel(turn)+" ("+Names[turn]+") player: roll the dice"; }
    void SetPlayers(int count) {
        playerCount=count; for(int p=0;p<4;p++) active[p]=count==4||(count==3&&p<3)||(count==2&&(p==0||p==2));
        ResetGame();
        showMenu=false;
        showOnline=false;
        showSettings=false;
        showExitConfirm=false;
        onlineGame=false;
        if(cam!=null) cam.enabled=true;
        message=playerCount+" PLAYER GAME — "+Names[turn]+": ROLL THE DICE";
    }
    void ResetGame() {
        StopAllCoroutines(); busy=false; rolled=false; dice=0; turn=0; gameOver=false; winner=-1; consecutiveSix=0;
        if(diceLabel!=null) diceLabel.text="TAP";
        if(diceObject!=null) diceObject.transform.rotation=Quaternion.identity;
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) { progress[p,i]=-1; pawns[p][i].transform.position=HomePos(p,i); }
        message=PlayerLabel(0)+" (RED): roll the dice";
    }
    bool MenuButton(Rect r,string label) {
        // First use Unity IMGUI's normal mouse/touch simulation.
        if (GUI.Button(r,label)) return true;

        // Fallback for Android devices where simulated mouse clicks are not
        // delivered to IMGUI. Use the touch release position in GUI coordinates.
        if (lastHandledTouchFrame == Time.frameCount || Input.touchCount == 0) return false;
        Touch touch = Input.GetTouch(0);
        if (touch.phase != TouchPhase.Ended) return false;
        Vector2 guiPoint = new Vector2(touch.position.x, Screen.height - touch.position.y);
        if (!r.Contains(guiPoint)) return false;
        lastHandledTouchFrame = Time.frameCount;
        return true;
    }
    void ApplyImmersiveFullscreen() {
        Screen.fullScreen=true;
#if UNITY_ANDROID && !UNITY_EDITOR
        try {
            using(AndroidJavaClass unityPlayer=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(AndroidJavaObject activity=unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using(AndroidJavaObject window=activity.Call<AndroidJavaObject>("getWindow"))
            using(AndroidJavaObject decor=window.Call<AndroidJavaObject>("getDecorView")) {
                // IMMERSIVE_STICKY | LAYOUT_STABLE | LAYOUT_HIDE_NAVIGATION |
                // LAYOUT_FULLSCREEN | HIDE_NAVIGATION | FULLSCREEN
                decor.Call("setSystemUiVisibility",5894);
            }
        } catch(Exception e) {
            Debug.LogWarning("SUPER LUDO PRO: Could not enable immersive fullscreen: "+e.Message);
        }
#endif
    }
    void OnApplicationFocus(bool hasFocus) {
        if(hasFocus) ApplyImmersiveFullscreen();
    }
    void LateUpdate() {
        // Recalculate after orientation changes, display resizing or split-screen changes.
        UpdateCameraFraming();
    }
    void Update() {
        if(Input.GetKeyDown(KeyCode.Space)) RollDice();

        // Highlight all four tokens belonging to the player whose turn it is.
        float pulse=1f+Mathf.PingPong(Time.time*2.4f,.13f);
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) {
            if(pawns[p]!=null && pawns[p][i]!=null)
                pawns[p][i].transform.localScale=(p==turn && !showMenu && !gameOver)?Vector3.one*pulse:Vector3.one;
        }

        // Tap a 3D token directly instead of using the old MOVE TOKEN buttons.
        if(!showSplash && !showMenu && !showSettings && !showExitConfirm && !gameOver && !busy) {
            bool tapped=false;
            Vector2 screenPoint=Vector2.zero;
            if(Input.touchCount>0 && Input.GetTouch(0).phase==TouchPhase.Began) {
                screenPoint=Input.GetTouch(0).position;
                tapped=true;
            }
#if UNITY_EDITOR
            else if(Input.GetMouseButtonDown(0)) {
                screenPoint=Input.mousePosition;
                tapped=true;
            }
#endif
            if(tapped) TrySelectPawnAt(screenPoint);
        }

        if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) {
            if(showSplash) showSplash=false;
            else if(showExitConfirm) showExitConfirm=false;
            else if(showOnline) showOnline=false;
            else if(showSettings) showSettings=false;
            else showExitConfirm=true;
        }
    }
    void TrySelectPawnAt(Vector2 screenPoint) {
        if(cam==null) return;
        Ray ray=cam.ScreenPointToRay(screenPoint);
        RaycastHit[] hits=Physics.RaycastAll(ray,100f);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        for(int h=0;h<hits.Length;h++) {
            Transform hitTransform=hits[h].transform;
            if(diceObject!=null && (hitTransform==diceObject.transform || hitTransform.IsChildOf(diceObject.transform))) {
                if(!rolled) RollDice();
                return;
            }
            if(!rolled) continue;
            for(int i=0;i<4;i++) {
                if(pawns[turn][i]!=null && (hitTransform==pawns[turn][i].transform || hitTransform.IsChildOf(pawns[turn][i].transform))) {
                    if(CanMove(turn,i)) MovePawn(i);
                    return;
                }
            }
        }
    }
    void DrawOnlineLobby(float x,float y,float w) {
        float h=Screen.height*.66f;
        GUI.Box(new Rect(x,y,w,h),"ONLINE LOBBY");
        GUIStyle fieldLabel=new GUIStyle(GUI.skin.label);
        fieldLabel.alignment=TextAnchor.MiddleLeft;
        fieldLabel.clipping=TextClipping.Clip;
        fieldLabel.wordWrap=false;
        float left=x+12, fieldW=w-24;
        GUI.Label(new Rect(left,y+28,fieldW,28),"Player name",fieldLabel);
        playerName=GUI.TextField(new Rect(left,y+56,fieldW,34),playerName,18);
        GUI.Label(new Rect(left,y+98,fieldW,28),"Room code (to join)",fieldLabel);
        roomCode=GUI.TextField(new Rect(left,y+126,fieldW,34),roomCode,6).ToUpperInvariant();
        if(!onlineClient.Connected) {
            if(MenuButton(new Rect(left,y+174,fieldW,36),"CONNECT TO SERVER")) onlineClient.Connect();
        } else {
            if(MenuButton(new Rect(left,y+174,fieldW,36),"CREATE ROOM (4 PLAYERS)")) onlineClient.CreateRoom(playerName,4);
            if(MenuButton(new Rect(left,y+218,(w-30)*.5f,36),"JOIN ROOM")) onlineClient.JoinRoom(playerName,roomCode);
            if(MenuButton(new Rect(x+18+(w-30)*.5f,y+218,(w-30)*.5f,36),"START (HOST)")) onlineClient.StartRoom();
        }
        GUI.Label(new Rect(left,y+264,fieldW,40),onlineStatus,fieldLabel);
        for(int i=0;i<lobbyPlayers.Length && i<4;i++) {
            var lp=lobbyPlayers[i];
            GUI.Label(new Rect(left,y+306+i*24,fieldW,24),(lp==null?"":("Seat "+(lp.seat+1)+": "+lp.name+(lp.connected?"":" (offline)"))),fieldLabel);
        }
        if(MenuButton(new Rect(x+w-82,y+8,70,24),"CLOSE")) showOnline=false;
    }
    static Texture2D splashPixel;
    void SplashRect(Rect r, Color c) {
        if(splashPixel==null) { splashPixel=new Texture2D(1,1,TextureFormat.RGBA32,false); splashPixel.SetPixel(0,0,Color.white); splashPixel.Apply(); }
        GUI.color=c; GUI.DrawTexture(r,splashPixel); GUI.color=Color.white;
    }
    void SplashText(Rect r, string value, int size, Color color, TextAnchor anchor=TextAnchor.MiddleCenter, FontStyle style=FontStyle.Bold) {
        GUIStyle s=new GUIStyle(GUI.skin.label); s.fontSize=size; s.fontStyle=style; s.alignment=anchor; s.normal.textColor=color; s.wordWrap=false;
        GUI.Label(r,value,s);
    }
    void DrawFallbackSplash() {
        float w=Screen.width, h=Screen.height, unit=Mathf.Min(w/16f,h/9f);
        Color navy=new Color(.025f,.055f,.16f), blue=new Color(.045f,.16f,.39f), gold=new Color(1f,.78f,.25f);
        SplashRect(new Rect(0,0,w,h),navy);
        SplashRect(new Rect(0,0,w,h*.12f),new Color(.035f,.10f,.27f));
        SplashRect(new Rect(0,0,w,5),gold); SplashRect(new Rect(0,h-5,w,5),gold);
        SplashRect(new Rect(0,0,5,h),gold); SplashRect(new Rect(w-5,0,5,h),gold);
        SplashText(new Rect(0,h*.07f,w,h*.13f),"SUPER",Mathf.RoundToInt(unit*1.05f),new Color(1f,.96f,.82f));
        SplashText(new Rect(0,h*.18f,w,h*.19f),"LUDO",Mathf.RoundToInt(unit*1.65f),gold);
        SplashRect(new Rect(w*.43f,h*.37f,w*.14f,h*.075f),gold);
        SplashText(new Rect(w*.43f,h*.37f,w*.14f,h*.075f),"PRO",Mathf.RoundToInt(unit*.42f),navy);
        float bw=Mathf.Min(w*.38f,h*1.05f), bh=Mathf.Min(h*.40f,bw*.78f), bx=(w-bw)*.5f, by=h*.48f;
        SplashRect(new Rect(bx-7,by-7,bw+14,bh+14),gold);
        SplashRect(new Rect(bx,by,bw,bh),new Color(.96f,.92f,.82f));
        float gap=5, qw=(bw-gap*3)/2f, qh=(bh-gap*3)/2f;
        Color[] c={new Color(.88f,.12f,.18f),new Color(.08f,.62f,.30f),new Color(.08f,.34f,.82f),new Color(1f,.72f,.08f)};
        Rect[] q={new Rect(bx+gap,by+gap,qw,qh),new Rect(bx+gap*2+qw,by+gap,qw,qh),new Rect(bx+gap,by+gap*2+qh,qw,qh),new Rect(bx+gap*2+qw,by+gap*2+qh,qw,qh)};
        for(int i=0;i<4;i++) {
            SplashRect(q[i],c[i]);
            float d=Mathf.Min(qw,qh)*.22f;
            for(int j=0;j<4;j++) {
                float cx=q[i].x+qw*(j%2==0?.30f:.70f), cy=q[i].y+qh*(j<2?.30f:.70f);
                SplashRect(new Rect(cx-d*.5f,cy-d*.5f,d,d),Color.white);
            }
        }
        SplashRect(new Rect(bx+bw*.47f,by, bw*.06f,bh),Color.white);
        SplashRect(new Rect(bx,by+bh*.47f,bw,bh*.06f),Color.white);
        SplashRect(new Rect(bx+bw*.47f,by+bh*.47f,bw*.06f,bh*.06f),gold);
        SplashText(new Rect(0,h*.91f,w,h*.05f),"ROLL  •  PLAY  •  WIN",Mathf.RoundToInt(unit*.27f),new Color(1f,.88f,.58f));
    }
    void OnGUI() {
        if(showSplash) {
            // Splash accepts the same simulated mouse event generated by Android touch.
            if(Event.current.type==EventType.MouseDown) { showSplash=false; Event.current.Use(); return; }
            if(Input.touchCount>0 && Input.GetTouch(0).phase==TouchPhase.Ended) { showSplash=false; return; }
            // Keep the complete 16:9 poster visible on wide Android screens.
            SplashRect(new Rect(0,0,Screen.width,Screen.height),new Color(.015f,.025f,.09f));
            if(splashTexture!=null) {
                float imageAspect=(float)splashTexture.width/Mathf.Max(1,splashTexture.height);
                float screenAspect=(float)Screen.width/Mathf.Max(1,Screen.height);
                Rect posterRect;
                if(screenAspect>imageAspect) {
                    float drawW=Screen.height*imageAspect;
                    posterRect=new Rect((Screen.width-drawW)*.5f,0,drawW,Screen.height);
                } else {
                    float drawH=Screen.width/imageAspect;
                    posterRect=new Rect(0,(Screen.height-drawH)*.5f,Screen.width,drawH);
                }
                GUI.DrawTexture(posterRect,splashTexture,ScaleMode.ScaleToFit,true);
            } else {
                DrawFallbackSplash();
            }
            return;
        }

        ApplyBlueButtonStyle();
        GUI.skin.label.fontSize=Mathf.Max(14,Screen.height/42);
        GUI.skin.button.fontSize=Mathf.Max(13,Screen.height/48);
        GUI.skin.box.fontSize=Mathf.Max(16,Screen.height/40);
        float margin=12, panelW=Mathf.Min(Screen.width-24,520);
        GUI.Box(new Rect(margin,margin,panelW,92),"SUPER LUDO PRO");
        GUI.Label(new Rect(margin+16,margin+34,panelW-32,26),message);
        if(showMenu) {
            GUI.Box(new Rect(Screen.width*.10f,Screen.height*.12f,Screen.width*.80f,Screen.height*.78f),"SELECT GAME MODE");
            if(showOnline) { DrawOnlineLobby(Screen.width*.18f,Screen.height*.18f,Screen.width*.64f); }
            else {
            float x=Screen.width*.22f,w=Screen.width*.56f,y=Screen.height*.25f,h=40;
            if(MenuButton(new Rect(x,y,w,h),"2 PLAYERS (RED vs YELLOW)")) SetPlayers(2);
            if(MenuButton(new Rect(x,y+46,w,h),"3 PLAYERS")) SetPlayers(3);
            if(MenuButton(new Rect(x,y+92,w,h),"4 PLAYERS")) SetPlayers(4);
            if(MenuButton(new Rect(x,y+138,w,h),"SOUND: "+(soundOn?"ON":"OFF"))) soundOn=!soundOn;
            if(MenuButton(new Rect(x,y+184,w,h),"ONLINE MULTIPLAYER")) showOnline=true;
            if(MenuButton(new Rect(Screen.width-145,Screen.height-58,125,42),"EXIT GAME")) showExitConfirm=true;
            }
            if(showExitConfirm) {
                GUI.Box(new Rect(Screen.width*.20f,Screen.height*.60f,Screen.width*.60f,145),"EXIT SUPER LUDO PRO?");
                if(MenuButton(new Rect(Screen.width*.25f,Screen.height*.72f,Screen.width*.22f,42),"EXIT")) Application.Quit();
                if(MenuButton(new Rect(Screen.width*.53f,Screen.height*.72f,Screen.width*.22f,42),"CANCEL")) showExitConfirm=false;
            }
            return;
        }
        // Keep the New Game control in the right-side safe margin so it never covers the board.
        float newGameW=210f, newGameH=44f;
        if(MenuButton(new Rect(Screen.width-newGameW-18,110,newGameW,newGameH),"NEW GAME")) { ResetGame(); showMenu=true; }
        GUI.enabled=true;
        if(gameOver&&MenuButton(new Rect(Screen.width*.25f,Screen.height*.42f,Screen.width*.5f,60),Names[winner]+" WINS — PLAY AGAIN")) { ResetGame(); showMenu=true; }
        if(MenuButton(new Rect(Screen.width-125,18,110,38),"MENU")) showMenu=true;
        if(MenuButton(new Rect(Screen.width-125,62,110,38),"SETTINGS")) showSettings=!showSettings;
        if(showSettings) {
            GUI.Box(new Rect(Screen.width*.18f,Screen.height*.34f,Screen.width*.64f,150),"GAME SETTINGS");
            if(MenuButton(new Rect(Screen.width*.25f,Screen.height*.42f,Screen.width*.50f,42),"SOUND: "+(soundOn?"ON":"OFF"))) soundOn=!soundOn;
            if(MenuButton(new Rect(Screen.width*.25f,Screen.height*.49f,Screen.width*.50f,42),"CLOSE")) showSettings=false;
        }
        if(showExitConfirm) {
            GUI.Box(new Rect(Screen.width*.20f,Screen.height*.60f,Screen.width*.60f,145),"EXIT SUPER LUDO PRO?");
            if(MenuButton(new Rect(Screen.width*.25f,Screen.height*.72f,Screen.width*.22f,42),"EXIT")) Application.Quit();
            if(MenuButton(new Rect(Screen.width*.53f,Screen.height*.72f,Screen.width*.22f,42),"CANCEL")) showExitConfirm=false;
        }
    }
}