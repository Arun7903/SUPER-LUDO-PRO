using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class LudoGameManager : MonoBehaviour
{
    [System.Serializable] public class Player
    {
        public string playerName;
        public Color color;
        public List<Transform> tokens = new List<Transform>();
        public int progress;
    }

    public Player[] players = new Player[4];
    public int currentPlayer;
    public int lastRoll;
    public bool canMove;
    private string status = "Tap ROLL DICE to begin";

    void Start()
    {
        if (players == null || players.Length != 4) players = new Player[4];
        Color[] colors = { new Color(0.9f,0.12f,0.12f), new Color(0.1f,0.72f,0.28f), new Color(1f,0.78f,0.08f), new Color(0.12f,0.38f,0.95f) };
        string[] names = { "RED", "GREEN", "YELLOW", "BLUE" };
        for (int i=0;i<4;i++)
        {
            if (players[i] == null) players[i] = new Player();
            players[i].playerName = names[i];
            players[i].color = colors[i];
            if (players[i].tokens == null) players[i].tokens = new List<Transform>();
        }
    }

    public void RegisterToken(int playerIndex, Transform token)
    {
        if (playerIndex < 0 || playerIndex >= 4 || token == null) return;
        players[playerIndex].tokens.Add(token);
    }

    public void RollDice()
    {
        if (canMove) { status = "Move your token first"; return; }
        lastRoll = Random.Range(1,7);
        canMove = true;
        status = players[currentPlayer].playerName + " rolled " + lastRoll + ". Tap MOVE TOKEN.";
    }

    public void MoveToken()
    {
        if (!canMove) { status = "Roll the dice first"; return; }
        Player p = players[currentPlayer];
        if (p.tokens.Count == 0) { status = "No token registered"; canMove=false; NextPlayer(); return; }
        p.progress += lastRoll;
        Transform token = p.tokens[0];
        float angle = (p.progress % 52) * (Mathf.PI * 2f / 52f);
        token.position = new Vector3(Mathf.Sin(angle)*3.25f, 0.45f, Mathf.Cos(angle)*3.25f);
        status = p.playerName + " moved " + lastRoll + " spaces.";
        canMove = false;
        if (lastRoll != 6) NextPlayer();
        else status += " Roll again!";
    }

    void NextPlayer() { currentPlayer = (currentPlayer + 1) % 4; }
    void OnGUI()
    {
        GUI.skin.button.fontSize = 22;
        GUI.skin.label.fontSize = 20;
        GUI.Label(new Rect(16,16,Screen.width-32,40), "SUPER LUDO PRO  |  " + players[currentPlayer].playerName + " TURN");
        GUI.Label(new Rect(16,58,Screen.width-32,40), status);
        float w = Mathf.Min(230, (Screen.width-48)/2f);
        if (GUI.Button(new Rect(16,Screen.height-82,w,62), "ROLL DICE")) RollDice();
        if (GUI.Button(new Rect(32+w,Screen.height-82,w,62), "MOVE TOKEN")) MoveToken();
    }
}