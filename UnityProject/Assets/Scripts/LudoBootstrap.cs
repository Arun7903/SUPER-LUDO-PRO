using System.Collections.Generic;
using UnityEngine;

public class LudoBootstrap : MonoBehaviour
{
    static readonly Color[] PlayerColors = {
        new Color(0.92f, 0.16f, 0.18f), new Color(0.12f, 0.68f, 0.32f),
        new Color(1f, 0.78f, 0.12f), new Color(0.12f, 0.42f, 0.92f)
    };
    readonly List<GameObject>[] pawns = new List<GameObject>[4];
    readonly int[] progress = { -1, -1, -1, -1 };
    readonly int[] pawnProgress = new int[16];
    int players = 4, currentPlayer, diceValue, selectedPawn;
    bool hasRolled, soundOn = true;
    Camera cam;
    Material boardMat, tileMat, whiteMat, darkMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() {
        if (FindObjectOfType<LudoBootstrap>() == null)
            new GameObject("SUPER LUDO PRO").AddComponent<LudoBootstrap>();
    }

    void Start() {
        Application.targetFrameRate = 60;
        boardMat = Mat(new Color(.12f,.15f,.22f));
        tileMat = Mat(new Color(.94f,.92f,.84f));
        whiteMat = Mat(Color.white);
        darkMat = Mat(new Color(.12f,.14f,.2f));
        SetupCamera();
        BuildBoard();
        BuildPawns();
    }

    Material Mat(Color c) { var m = new Material(Shader.Find("Standard")); m.color=c; return m; }
    void SetupCamera() {
        var go = new GameObject("Main Camera"); cam=go.AddComponent<Camera>();
        go.tag="MainCamera"; go.transform.position=new Vector3(0,15,-11);
        go.transform.rotation=Quaternion.Euler(52,0,0); cam.orthographic=true; cam.orthographicSize=9.4f;
        cam.backgroundColor=new Color(.055f,.075f,.12f);
        var lightGo=new GameObject("Sun"); var light=lightGo.AddComponent<Light>();
        light.type=LightType.Directional; light.intensity=1.25f;
        lightGo.transform.rotation=Quaternion.Euler(50,-30,0);
    }
    GameObject Cube(string n, Vector3 p, Vector3 s, Material m) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.position=p; g.transform.localScale=s; g.GetComponent<Renderer>().material=m; return g;
    }
    GameObject Sphere(string n, Vector3 p, float scale, Material m) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name=n; g.transform.position=p; g.transform.localScale=Vector3.one*scale; g.GetComponent<Renderer>().material=m; return g;
    }
    void BuildBoard() {
        Cube("Board Base",Vector3.zero,new Vector3(13,.35f,13),boardMat);
        Cube("Center",new Vector3(0,.22f,0),new Vector3(2.6f,.12f,2.6f),whiteMat);
        Vector3[] homes={new Vector3(-4.4f,.25f,-4.4f),new Vector3(4.4f,.25f,-4.4f),new Vector3(4.4f,.25f,4.4f),new Vector3(-4.4f,.25f,4.4f)};
        for(int p=0;p<4;p++){
            var home=Cube("Player Home "+p,homes[p],new Vector3(3.2f,.16f,3.2f),Mat(PlayerColors[p]));
            home.GetComponent<Renderer>().material.color=PlayerColors[p];
            for(int i=0;i<4;i++){
                float x=homes[p].x+((i%2)*1.05f-.52f), z=homes[p].z+((i/2)*1.05f-.52f);
                var pad=Sphere("Home Pad",new Vector3(x,.43f,z),.78f,whiteMat);
            }
        }
        for(int i=0;i<52;i++){
            float a=(i/13)*Mathf.PI*.5f;
            float t=(i%13)/13f;
            float x,z;
            if(i<13){x=-5.4f+t*10.8f;z=-2.35f;}
            else if(i<26){x=2.35f;z=-5.4f+t*10.8f;}
            else if(i<39){x=5.4f-t*10.8f;z=2.35f;}
            else{x=-2.35f;z=5.4f-t*10.8f;}
            Cube("Track "+i,new Vector3(x,.27f,z),new Vector3(.68f,.13f,.68f),tileMat);
        }
        for(int i=-1;i<=1;i++){
            Cube("Center Red",new Vector3(i*.42f,.32f,-.42f),new Vector3(.38f,.12f,.38f),Mat(PlayerColors[0]));
            Cube("Center Green",new Vector3(.42f,.32f,i*.42f),new Vector3(.38f,.12f,.38f),Mat(PlayerColors[1]));
            Cube("Center Yellow",new Vector3(i*.42f,.32f,.42f),new Vector3(.38f,.12f,.38f),Mat(PlayerColors[2]));
            Cube("Center Blue",new Vector3(-.42f,.32f,i*.42f),new Vector3(.38f,.12f,.38f),Mat(PlayerColors[3]));
        }
    }
    void BuildPawns() {
        for(int p=0;p<4;p++){
            pawns[p]=new List<GameObject>();
            for(int i=0;i<4;i++){
                var root=new GameObject("Player "+p+" Pawn "+i);
                var body=GameObject.CreatePrimitive(PrimitiveType.Capsule); body.transform.SetParent(root.transform);
                body.transform.localPosition=new Vector3(0,.58f,0); body.transform.localScale=new Vector3(.48f,.55f,.48f);
                body.GetComponent<Renderer>().material=Mat(PlayerColors[p]);
                var head=GameObject.CreatePrimitive(PrimitiveType.Sphere); head.transform.SetParent(root.transform);
                head.transform.localPosition=new Vector3(0,1.22f,0); head.transform.localScale=Vector3.one*.48f; head.GetComponent<Renderer>().material=Mat(new Color(1f,.78f,.58f));
                var hat=GameObject.CreatePrimitive(PrimitiveType.Sphere); hat.transform.SetParent(root.transform);
                hat.transform.localPosition=new Vector3(0,1.48f,0); hat.transform.localScale=new Vector3(.5f,.2f,.5f); hat.GetComponent<Renderer>().material=Mat(PlayerColors[p]);
                var pos=HomePos(p,i); root.transform.position=pos; pawns[p].Add(root);
            }
        }
    }
    Vector3 HomePos(int p,int i) {
        float cx=(p==0||p==3)?-4.4f:4.4f, cz=(p==0||p==1)?-4.4f:4.4f;
        return new Vector3(cx+((i%2)*1.05f-.52f),.42f,cz+((i/2)*1.05f-.52f));
    }
    Vector3 TrackPos(int p,int step) {
        int index=(p*13+step)%52; float x,z;
        if(index<13){x=-5.4f+(index%13)*.83f;z=-2.35f;}
        else if(index<26){x=2.35f;z=-5.4f+(index-13)*.83f;}
        else if(index<39){x=5.4f-(index-26)*.83f;z=2.35f;}
        else{x=-2.35f;z=5.4f-(index-39)*.83f;}
        return new Vector3(x,.42f,z);
    }
    void Update() {
        if(Input.GetKeyDown(KeyCode.Space) && !hasRolled) Roll();
    }
    void Roll() { diceValue=Random.Range(1,7); hasRolled=true; selectedPawn=-1; }
    void MovePawn(int pawn) {
        if(!hasRolled)return;
        int idx=currentPlayer*4+pawn;
        if(pawnProgress[idx]<0){if(diceValue==6)pawnProgress[idx]=0;}
        else pawnProgress[idx]+=diceValue;
        if(pawnProgress[idx]>=51)pawnProgress[idx]=51;
        pawns[currentPlayer][pawn].transform.position=TrackPos(currentPlayer,Mathf.Max(0,pawnProgress[idx]));
        hasRolled=false;
        if(diceValue!=6) currentPlayer=(currentPlayer+1)%players;
    }
    void OnGUI() {
        GUI.skin.label.fontSize=Mathf.RoundToInt(Screen.height*.027f);
        GUI.skin.button.fontSize=Mathf.RoundToInt(Screen.height*.025f);
        GUI.Box(new Rect(12,12,Screen.width-24,82),"SUPER LUDO PRO  •  LOCAL PASS & PLAY");
        GUI.Label(new Rect(25,42,Screen.width-50,35),"Turn: "+new[]{"RED","GREEN","YELLOW","BLUE"}[currentPlayer]+"     "+(hasRolled?"Dice: "+diceValue:"Roll the dice"));
        float w=(Screen.width-60)/2f, y=Screen.height-150;
        if(GUI.Button(new Rect(20,y,w,58),hasRolled?"DICE: "+diceValue:"ROLL DICE")) {if(!hasRolled)Roll();}
        if(GUI.Button(new Rect(40+w,y,w,58),"MOVE TOKEN 1")) {if(hasRolled)MovePawn(0);}
        if(GUI.Button(new Rect(20,y+68,w,48),"2 PLAYERS")) {players=2;currentPlayer%=players;}
        if(GUI.Button(new Rect(40+w,y+68,w,48),"4 PLAYERS")) {players=4;}
        if(GUI.Button(new Rect(20,y+124,Screen.width-40,42),"RESET GAME")) {for(int i=0;i<16;i++)pawnProgress[i]=-1;currentPlayer=0;hasRolled=false;BuildPawns();}
    }
}
