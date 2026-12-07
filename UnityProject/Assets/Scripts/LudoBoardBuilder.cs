using UnityEngine;

public class LudoBoardBuilder : MonoBehaviour
{
    public Material boardMaterial;
    public Material[] playerMaterials = new Material[4];

    void Start()
    {
        BuildBoard();
        BuildTokens();
    }

    void BuildBoard()
    {
        CreateCube("Board Base", Vector3.zero, new Vector3(8f,0.35f,8f), new Color(0.12f,0.16f,0.23f));
        CreateCube("Center", new Vector3(0,0.22f,0), new Vector3(1.45f,0.12f,1.45f), new Color(0.95f,0.78f,0.35f));
        Color[] c = { new Color(0.85f,0.12f,0.12f), new Color(0.1f,0.65f,0.25f), new Color(0.95f,0.72f,0.08f), new Color(0.12f,0.35f,0.9f) };
        Vector3[] pos = { new Vector3(-2.45f,0.3f,2.45f), new Vector3(2.45f,0.3f,2.45f), new Vector3(2.45f,0.3f,-2.45f), new Vector3(-2.45f,0.3f,-2.45f) };
        for(int i=0;i<4;i++) CreateCube("Player Yard "+i,pos[i],new Vector3(2.6f,0.16f,2.6f),c[i]);
        for(int i=0;i<52;i++)
        {
            float a=i*Mathf.PI*2f/52f;
            Vector3 p=new Vector3(Mathf.Sin(a)*3.25f,0.25f,Mathf.Cos(a)*3.25f);
            CreateCube("Path "+i,p,new Vector3(0.38f,0.12f,0.38f),Color.white);
        }
    }

    void BuildTokens()
    {
        Color[] c = { new Color(0.95f,0.1f,0.1f), new Color(0.1f,0.85f,0.25f), new Color(1f,0.8f,0.05f), new Color(0.1f,0.4f,1f) };
        Vector3[] homes = { new Vector3(-2.9f,0.48f,2.9f), new Vector3(2.9f,0.48f,2.9f), new Vector3(2.9f,0.48f,-2.9f), new Vector3(-2.9f,0.48f,-2.9f) };
        LudoGameManager gm=FindObjectOfType<LudoGameManager>();
        for(int p=0;p<4;p++) for(int t=0;t<4;t++)
        {
            Vector3 offset=new Vector3((t%2)*0.55f,0,(t/2)*-0.55f);
            GameObject token=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            token.name=new string[]{"Red","Green","Yellow","Blue"}[p]+" Token "+(t+1);
            token.transform.position=homes[p]+offset;
            token.transform.localScale=new Vector3(0.42f,0.55f,0.42f);
            token.GetComponent<Renderer>().material.color=c[p];
            if(gm!=null && t==0) gm.RegisterToken(p,token.transform);
        }
    }

    GameObject CreateCube(string n,Vector3 p,Vector3 s,Color c)
    {
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=n; o.transform.position=p; o.transform.localScale=s;
        o.GetComponent<Renderer>().material.color=c;
        return o;
    }
}