using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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
    bool rolled=false, gameOver=false, busy=false, soundOn=true, showMenu=true, showSettings=false, showOnline=false, vsComputer=false, computerBusy=false;
    int winner=-1;
    Camera cam;
    AudioSource audioSource;
    Material[] playerMats = new Material[4];
    Material boardMat, tileMat, whiteMat, darkMat, skinMat, diceMat, pipMat;
    GameObject diceObject;
    readonly List<GameObject> dicePips=new List<GameObject>();
    string message="Choose players and start the game";
    string playerName="Player", roomCode="", onlineStatus="Not connected";
    bool onlineGame=false; int onlineSeat=-1;
    LudoOnlineClient onlineClient;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() {
        if (FindObjectOfType<LudoBootstrap>() == null)
            new GameObject("SUPER LUDO PRO").AddComponent<LudoBootstrap>();
    }

    void Start() {
        Application.targetFrameRate=60;
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) progress[p,i]=-1;
        boardMat=Mat(new Color(.10f,.13f,.20f)); tileMat=Mat(new Color(.94f,.93f,.87f));
        whiteMat=Mat(Color.white); darkMat=Mat(new Color(.12f,.15f,.22f));
        skinMat=Mat(new Color(1f,.78f,.60f));
        for(int p=0;p<4;p++) playerMats[p]=Mat(Colors[p]);
        BuildTrackCoordinates(); SetupCamera(); SetupAudio(); BuildBoard(); BuildPawns(); BuildDice();
        onlineClient=GetComponent<LudoOnlineClient>();
        if(onlineClient==null) onlineClient=gameObject.AddComponent<LudoOnlineClient>();
        onlineClient.OnServerMessage += HandleOnlineMessage;
        message="RED player: roll the dice";
    }
    void HandleOnlineMessage(string text) {
        onlineStatus=text;
        try {
            var evt=JsonUtility.FromJson<LudoNetServerEvent>(text);
            if(evt==null) return;
            if(!string.IsNullOrEmpty(evt.roomCode)) { roomCode=evt.roomCode; onlineStatus=evt.type+": room "+roomCode; }
            if(evt.type=="created" || evt.type=="joined") onlineSeat=evt.seat;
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
                    dice=evt.action.dice; StartCoroutine(AnimateDice(dice)); rolled=!evt.action.noMove;
                    if(evt.state!=null) ApplyOnlineState(evt.state);
                    if(evt.action.noMove) rolled=false;
                    message=Names[Mathf.Clamp(evt.seat,0,3)]+" rolled "+dice+(evt.action.noMove?" — no valid move":"");
                } else if(evt.action.kind=="move") {
                    rolled=false;
                    if(evt.state!=null) ApplyOnlineState(evt.state);
                    if(evt.action.won) { gameOver=true; winner=evt.seat; message=Names[winner]+" WINS!"; StartCoroutine(VictoryCelebration(winner)); }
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
    Material Mat(Color c) { var m=new Material(Shader.Find("Standard")); m.color=c; return m; }
    void SetupCamera() {
        var go=new GameObject("Main Camera"); cam=go.AddComponent<Camera>(); go.tag="MainCamera";
        go.transform.position=new Vector3(0,16,-11); go.transform.rotation=Quaternion.Euler(55,0,0);
        cam.orthographic=true; cam.orthographicSize=9.2f; cam.backgroundColor=new Color(.035f,.055f,.095f);
        var lightGo=new GameObject("Board Light"); var l=lightGo.AddComponent<Light>();
        l.type=LightType.Directional; l.intensity=1.25f; lightGo.transform.rotation=Quaternion.Euler(48,-28,0);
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
    void BuildBoard() {
        Cube("Board base",Vector3.zero,new Vector3(13,.38f,13),boardMat);
        Vector3[] centers={new Vector3(-4.35f,.24f,-4.35f),new Vector3(4.35f,.24f,-4.35f),new Vector3(4.35f,.24f,4.35f),new Vector3(-4.35f,.24f,4.35f)};
        for(int p=0;p<4;p++) {
            Cube(Names[p]+" home",centers[p],new Vector3(3.35f,.18f,3.35f),playerMats[p]);
            for(int i=0;i<4;i++) Sphere("Home socket",HomePos(p,i)+Vector3.up*.03f,new Vector3(.78f,.12f,.78f),whiteMat);
        }
        Material safeMarkerMat=Mat(new Color(1f,.82f,.28f));
        for(int i=0;i<52;i++) {
            Material m=tileMat;
            for(int p=0;p<4;p++) if(i==Starts[p]) m=playerMats[p];
            bool safe=false; foreach(int s in Safe) if(i==s) safe=true;
            Cube(safe?"Safe star":"Track "+i,track[i],new Vector3(.68f,.14f,.68f),m);
            if(safe) {
                Sphere("Safe marker "+i,track[i]+Vector3.up*.12f,new Vector3(.22f,.075f,.22f),safeMarkerMat);
            }
        }
        for(int p=0;p<4;p++) for(int i=0;i<6;i++)
            Cube(Names[p]+" lane "+i,homeLane[p,i],new Vector3(.58f,.15f,.58f),playerMats[p]);
        // Raised gold trim and decorative center medallion make the board easier to read.
        Material goldMat=Mat(new Color(.96f,.68f,.16f));
        Cube("Outer gold trim north",new Vector3(0,.25f,-6.52f),new Vector3(13.15f,.12f,.12f),goldMat);
        Cube("Outer gold trim south",new Vector3(0,.25f,6.52f),new Vector3(13.15f,.12f,.12f),goldMat);
        Cube("Outer gold trim east",new Vector3(6.52f,.25f,0),new Vector3(.12f,.12f,13.15f),goldMat);
        Cube("Outer gold trim west",new Vector3(-6.52f,.25f,0),new Vector3(.12f,.12f,13.15f),goldMat);
        Cube("Finish center",new Vector3(0,.30f,0),new Vector3(1.45f,.18f,1.45f),goldMat);
        Sphere("Center jewel",new Vector3(0,.55f,0),new Vector3(.58f,.22f,.58f),whiteMat);
        for(int p=0;p<4;p++) {
            Vector3 c=p==0?new Vector3(-.35f,.43f,-.35f):p==1?new Vector3(.35f,.43f,-.35f):p==2?new Vector3(.35f,.43f,.35f):new Vector3(-.35f,.43f,.35f);
            Cube("Finish "+Names[p],c,new Vector3(.55f,.12f,.55f),playerMats[p]);
        }
    }
    void BuildDice() {
        diceMat=Mat(new Color(.98f,.98f,.94f));
        pipMat=Mat(new Color(.08f,.10f,.14f));
        diceObject=new GameObject("3D Dice");
        diceObject.transform.position=new Vector3(0f,.78f,-5.65f);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name="Dice body"; cube.transform.SetParent(diceObject.transform,false);
        cube.transform.localScale=Vector3.one*.92f;
        cube.GetComponent<Renderer>().material=diceMat;
        // Top-face pips are repositioned for the rolled value.
        for(int i=0;i<6;i++) {
            var pip=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pip.name="Dice pip "+i; pip.transform.SetParent(diceObject.transform,false);
            pip.transform.localScale=Vector3.one*.13f;
            pip.GetComponent<Renderer>().material=pipMat;
            dicePips.Add(pip);
        }
        SetDiceFace(1);
    }
    void SetDiceFace(int value) {
        Vector2[] positions=new Vector2[6];
        int count=0;
        if(value==1) { positions[0]=Vector2.zero; count=1; }
        if(value==2) { positions[0]=new Vector2(-.22f,-.22f); positions[1]=new Vector2(.22f,.22f); count=2; }
        if(value==3) { positions[0]=new Vector2(-.22f,-.22f); positions[1]=Vector2.zero; positions[2]=new Vector2(.22f,.22f); count=3; }
        if(value==4) { positions[0]=new Vector2(-.22f,-.22f); positions[1]=new Vector2(-.22f,.22f); positions[2]=new Vector2(.22f,-.22f); positions[3]=new Vector2(.22f,.22f); count=4; }
        if(value==5) { positions[0]=new Vector2(-.22f,-.22f); positions[1]=new Vector2(-.22f,.22f); positions[2]=Vector2.zero; positions[3]=new Vector2(.22f,-.22f); positions[4]=new Vector2(.22f,.22f); count=5; }
        if(value==6) { positions[0]=new Vector2(-.22f,-.22f); positions[1]=new Vector2(-.22f,0); positions[2]=new Vector2(-.22f,.22f); positions[3]=new Vector2(.22f,-.22f); positions[4]=new Vector2(.22f,0); positions[5]=new Vector2(.22f,.22f); count=6; }
        for(int i=0;i<dicePips.Count;i++) {
            dicePips[i].SetActive(i<count);
            if(i<count) dicePips[i].transform.localPosition=new Vector3(positions[i].x,.49f,positions[i].y);
        }
    }
    IEnumerator AnimateDice(int value) {
        if(diceObject==null) yield break;
        float elapsed=0f, duration=.72f;
        Quaternion start=diceObject.transform.rotation;
        while(elapsed<duration) {
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/duration);
            diceObject.transform.position=new Vector3(0f,.78f+Mathf.Abs(Mathf.Sin(t*Mathf.PI*5f))*.48f,-5.65f);
            diceObject.transform.rotation=Quaternion.Euler(t*900f,t*720f,t*1080f);
            yield return null;
        }
        diceObject.transform.position=new Vector3(0f,.78f,-5.65f);
        diceObject.transform.rotation=Quaternion.identity;
        SetDiceFace(Mathf.Clamp(value,1,6));
        PlayTone(520f+value*45f,.16f);
    }
    void BuildPawns() {
        for(int p=0;p<4;p++) {
            pawns[p]=new List<GameObject>();
            for(int i=0;i<4;i++) {
                var root=new GameObject(Names[p]+" pawn "+(i+1));
                var body=GameObject.CreatePrimitive(PrimitiveType.Capsule); body.transform.SetParent(root.transform,false);
                body.transform.localPosition=new Vector3(0,.48f,0); body.transform.localScale=new Vector3(.48f,.48f,.48f);
                body.GetComponent<Renderer>().material=playerMats[p];
                var head=GameObject.CreatePrimitive(PrimitiveType.Sphere); head.transform.SetParent(root.transform,false);
                head.transform.localPosition=new Vector3(0,1.10f,0); head.transform.localScale=Vector3.one*.43f; head.GetComponent<Renderer>().material=skinMat;
                var hat=GameObject.CreatePrimitive(PrimitiveType.Sphere); hat.transform.SetParent(root.transform,false);
                hat.transform.localPosition=new Vector3(0,1.36f,0); hat.transform.localScale=new Vector3(.48f,.17f,.48f); hat.GetComponent<Renderer>().material=playerMats[p];
                // Simple low-poly cartoon face and limbs; all parts are children so the pawn animates as one character.
                var eyeMat=darkMat;
                for(int eye=0;eye<2;eye++) {
                    var e=GameObject.CreatePrimitive(PrimitiveType.Sphere); e.transform.SetParent(root.transform,false);
                    e.transform.localPosition=new Vector3(eye==0?-.105f:.105f,1.12f,.185f);
                    e.transform.localScale=new Vector3(.065f,.085f,.045f); e.GetComponent<Renderer>().material=eyeMat;
                }
                for(int side=0;side<2;side++) {
                    var arm=GameObject.CreatePrimitive(PrimitiveType.Capsule); arm.transform.SetParent(root.transform,false);
                    arm.transform.localPosition=new Vector3(side==0?-.29f:.29f,.58f,0);
                    arm.transform.localRotation=Quaternion.Euler(0,0,side==0?24f:-24f);
                    arm.transform.localScale=new Vector3(.14f,.30f,.14f); arm.GetComponent<Renderer>().material=playerMats[p];
                    var leg=GameObject.CreatePrimitive(PrimitiveType.Capsule); leg.transform.SetParent(root.transform,false);
                    leg.transform.localPosition=new Vector3(side==0?-.12f:.12f,.13f,0);
                    leg.transform.localScale=new Vector3(.15f,.24f,.15f); leg.GetComponent<Renderer>().material=darkMat;
                }
                root.transform.position=HomePos(p,i); pawns[p].Add(root);
            }
        }
    }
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
        dice=consecutiveSix>=2?Random.Range(1,6):Random.Range(1,7);
        StartCoroutine(AnimateDice(dice));
        PlayTone(420f+dice*55f,.12f);
        rolled=true;
        if(dice==6) consecutiveSix++;
        else consecutiveSix=0;
        bool any=false; for(int i=0;i<4;i++) if(CanMove(turn,i)) any=true;
        message=Names[turn]+" rolled "+dice+(any?" — choose a token":" — no valid move");
        if(!any) { rolled=false; NextTurn(); }
    }
    IEnumerator AnimateMove(int p,int i,Vector3 destination) {
        busy=true; Vector3 start=pawns[p][i].transform.position; float elapsed=0;
        while(elapsed<.28f) {
            elapsed+=Time.deltaTime; float t=Mathf.Clamp01(elapsed/.28f);
            pawns[p][i].transform.position=Vector3.Lerp(start,destination,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.35f);
            yield return null;
        }
        pawns[p][i].transform.position=destination; busy=false;
    }
    IEnumerator VictoryCelebration(int p) {
        float elapsed=0f;
        Vector3[] bases=new Vector3[4];
        for(int i=0;i<4;i++) bases[i]=PawnPosition(p,i);
        while(elapsed<2.4f) {
            elapsed+=Time.deltaTime;
            for(int i=0;i<4;i++) {
                Transform t=pawns[p][i].transform;
                t.position=bases[i]+Vector3.up*(.16f+Mathf.Abs(Mathf.Sin(elapsed*8f+i*.7f))*.42f);
                t.rotation=Quaternion.Euler(0f,elapsed*240f,0f);
            }
            yield return null;
        }
        for(int i=0;i<4;i++) {
            pawns[p][i].transform.position=bases[i];
            pawns[p][i].transform.rotation=Quaternion.identity;
        }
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
        if(won) { gameOver=true; winner=p; message=Names[p]+" WINS!"; PlayTone(880f,.45f); StartCoroutine(VictoryCelebration(p)); return; }
        if(dice!=6) NextTurn(); else message=Names[p]+" rolled a six — play again";
    }
    void NextTurn() {
        consecutiveSix=0; // consecutive sixes belong to one player's turn only
        for(int n=0;n<4;n++) { turn=(turn+1)%4; if(active[turn]) break; }
        if(!gameOver) message=Names[turn]+" player: roll the dice";
    }
    void SetPlayers(int count) {
        vsComputer=false; playerCount=count;
        for(int p=0;p<4;p++) active[p]=count==4||(count==3&&p<3)||(count==2&&(p==0||p==2));
        ResetGame(); showMenu=false;
    }
    void SetComputerMode() {
        vsComputer=true; playerCount=2;
        for(int p=0;p<4;p++) active[p]=(p==0||p==2);
        ResetGame(); showMenu=false;
    }
    int EvaluateComputerMove(int p,int token) {
        int old=progress[p,token];
        int next=old<0?0:old+dice;
        int score=0;
        // Prefer bringing a pawn onto the track, then making useful progress.
        if(old<0) score+=18;
        score+=next*2;
        if(next==58) score+=120;
        // Captures are valuable and send the opposing pawn back to its yard.
        if(next<52) {
            int landed=GlobalIndex(p,next);
            if(IsSafe(landed)) score+=8;
            else for(int op=0;op<4;op++) if(op!=p)
                for(int j=0;j<4;j++)
                    if(progress[op,j]>=0 && progress[op,j]<52 && GlobalIndex(op,progress[op,j])==landed)
                        score+=55;
        }
        // A six gives another move; prioritize a move that uses it productively.
        if(dice==6) score+=5;
        // Small deterministic variety avoids always selecting the first pawn.
        score+=Random.Range(0,4);
        return score;
    }
    int ChooseComputerMove(List<int> legal) {
        int best=legal[0], bestScore=int.MinValue;
        foreach(int token in legal) {
            int score=EvaluateComputerMove(turn,token);
            if(score>bestScore) { bestScore=score; best=token; }
        }
        return best;
    }
    IEnumerator ComputerTurn() {
        computerBusy=true;
        while(vsComputer && turn==2 && !gameOver && !onlineGame) {
            yield return new WaitForSeconds(.65f);
            if(!rolled) RollDice();
            if(!rolled || turn!=2) break;
            List<int> legal=new List<int>();
            for(int i=0;i<4;i++) if(CanMove(turn,i)) legal.Add(i);
            if(legal.Count==0) { rolled=false; NextTurn(); break; }
            int choice=ChooseComputerMove(legal);
            MovePawnLocal(choice);
            yield return new WaitForSeconds(.38f);
            if(turn!=2 || gameOver) break;
        }
        computerBusy=false;
    }
    void ResetGame() {
        StopAllCoroutines(); busy=false; rolled=false; dice=0; turn=0; gameOver=false; winner=-1; consecutiveSix=0;
        for(int p=0;p<4;p++) for(int i=0;i<4;i++) { progress[p,i]=-1; pawns[p][i].transform.position=HomePos(p,i); }
        message="RED player: roll the dice";
    }
    void Update() {
        if(Input.GetKeyDown(KeyCode.Space) && !(vsComputer && turn==2)) RollDice();
        if(vsComputer && turn==2 && !computerBusy && !gameOver && !showMenu)
            StartCoroutine(ComputerTurn());
        // A subtle idle bob keeps the cartoon pawns lively without expensive animation rigs.
        if(!busy && !showMenu && !gameOver) {
            float bob=Mathf.Sin(Time.time*2.2f)*.035f;
            for(int p=0;p<4;p++) for(int i=0;i<4;i++) {
                if(progress[p,i]<0) pawns[p][i].transform.position=HomePos(p,i)+Vector3.up*bob;
            }
        }
    }
    void DrawOnlineLobby(float x,float y,float w) {
        float h=Screen.height*.66f;
        GUI.Box(new Rect(x,y,w,h),"ONLINE LOBBY");
        GUI.Label(new Rect(x+12,y+30,w-24,20),"Player name");
        playerName=GUI.TextField(new Rect(x+12,y+52,w-24,28),playerName,18);
        GUI.Label(new Rect(x+12,y+84,w-24,20),"Room code (to join)");
        roomCode=GUI.TextField(new Rect(x+12,y+106,w-24,28),roomCode,6).ToUpperInvariant();
        if(!onlineClient.Connected) {
            if(GUI.Button(new Rect(x+12,y+142,w-24,32),"CONNECT TO SERVER")) onlineClient.Connect();
        } else {
            if(GUI.Button(new Rect(x+12,y+142,w-24,32),"CREATE ROOM (4 PLAYERS)")) onlineClient.CreateRoom(playerName,4);
            if(GUI.Button(new Rect(x+12,y+180,(w-30)*.5f,32),"JOIN ROOM")) onlineClient.JoinRoom(playerName,roomCode);
            if(GUI.Button(new Rect(x+18+(w-30)*.5f,y+180,(w-30)*.5f,32),"START (HOST)")) onlineClient.StartRoom();
        }
        GUI.Label(new Rect(x+12,y+216,w-24,36),onlineStatus);
        if(GUI.Button(new Rect(x+w-82,y+8,70,24),"CLOSE")) showOnline=false;
    }
    void OnGUI() {
        GUI.skin.label.fontSize=Mathf.Max(14,Screen.height/42);
        GUI.skin.button.fontSize=Mathf.Max(13,Screen.height/48);
        GUI.skin.box.fontSize=Mathf.Max(16,Screen.height/40);
        float margin=12, panelW=Mathf.Min(Screen.width-24,520);
        GUI.Box(new Rect(margin,margin,panelW,92),"SUPER LUDO PRO");
        GUI.Label(new Rect(margin+16,margin+34,panelW-32,26),message);
        if(showMenu) {
            GUI.Box(new Rect(Screen.width*.10f,Screen.height*.12f,Screen.width*.80f,Screen.height*.78f),"SELECT GAME MODE");
            float x=Screen.width*.22f,w=Screen.width*.56f,y=Screen.height*.20f,h=40;
            if(GUI.Button(new Rect(x,y,w,h),"2 PLAYERS (RED vs YELLOW)")) SetPlayers(2);
            if(GUI.Button(new Rect(x,y+42,w,h),"PLAY VS COMPUTER")) SetComputerMode();
            if(GUI.Button(new Rect(x,y+84,w,h),"3 PLAYERS")) SetPlayers(3);
            if(GUI.Button(new Rect(x,y+126,w,h),"4 PLAYERS")) SetPlayers(4);
            if(GUI.Button(new Rect(x,y+168,w,h),"SOUND: "+(soundOn?"ON":"OFF"))) soundOn=!soundOn;
            if(GUI.Button(new Rect(x,y+210,w,h),"ONLINE MULTIPLAYER")) showOnline=true;
            if(showOnline) DrawOnlineLobby(Screen.width*.18f,Screen.height*.18f,Screen.width*.64f);
            return;
        }
        float bottom=Screen.height-190, bw=(Screen.width-50)/2f;
        if(GUI.Button(new Rect(15,bottom,bw,52),rolled?"DICE: "+dice:"ROLL DICE")) RollDice();
        if(GUI.Button(new Rect(25+bw,bottom,bw,52),"NEW GAME")) { ResetGame(); showMenu=true; }
        for(int i=0;i<4;i++) {
            bool legal=rolled&&CanMove(turn,i);
            GUI.enabled=legal&&!busy&&!(vsComputer&&turn==2);
            if(GUI.Button(new Rect(15+(i%2)*(bw+10),bottom+60+(i/2)*48,bw,42),"MOVE TOKEN "+(i+1))) MovePawn(i);
        }
        GUI.enabled=true;
        if(gameOver&&GUI.Button(new Rect(Screen.width*.25f,Screen.height*.42f,Screen.width*.5f,60),Names[winner]+" WINS — PLAY AGAIN")) { ResetGame(); showMenu=true; }
        if(GUI.Button(new Rect(Screen.width-125,18,110,38),"MENU")) showMenu=true;
        if(GUI.Button(new Rect(Screen.width-125,62,110,38),"SETTINGS")) showSettings=!showSettings;
        if(showSettings) {
            GUI.Box(new Rect(Screen.width*.18f,Screen.height*.34f,Screen.width*.64f,150),"GAME SETTINGS");
            if(GUI.Button(new Rect(Screen.width*.25f,Screen.height*.42f,Screen.width*.50f,42),"SOUND: "+(soundOn?"ON":"OFF"))) soundOn=!soundOn;
            if(GUI.Button(new Rect(Screen.width*.25f,Screen.height*.49f,Screen.width*.50f,42),"CLOSE")) showSettings=false;
        }
    }
}