using System;
using System.Threading.Tasks;
using NativeWebSocket;
using UnityEngine;

[Serializable] public class LudoNetMessage {
    public string type;
    public string name;
    public string roomCode;
    public int maxPlayers;
    public LudoNetAction action;
}
[Serializable] public class LudoNetAction {
    public string kind;
    public int token=-1;
    public bool nextSeat;
}
public class LudoOnlineClient : MonoBehaviour {
    public static LudoOnlineClient Instance { get; private set; }
    [SerializeField] string serverUrl = "wss://YOUR-RENDER-SERVICE.onrender.com";
    WebSocket socket;
    public bool Connected => socket != null && socket.State == WebSocketState.Open;
    public string LastEvent { get; private set; } = "Offline mode";
    public event Action<string> OnServerMessage;

    void Awake() {
        if(Instance!=null && Instance!=this) { Destroy(gameObject); return; }
        Instance=this; DontDestroyOnLoad(gameObject);
    }
    public async void Connect(string url=null) {
        if(!string.IsNullOrWhiteSpace(url)) serverUrl=url.Trim();
        if(serverUrl.Contains("YOUR-RENDER-SERVICE")) {
            LastEvent="Set your deployed Render WSS URL first"; OnServerMessage?.Invoke(LastEvent); return;
        }
        try {
            socket=new WebSocket(serverUrl);
            socket.OnOpen += () => { LastEvent="Connected"; OnServerMessage?.Invoke(LastEvent); };
            socket.OnError += e => { LastEvent="Network error: "+e; OnServerMessage?.Invoke(LastEvent); };
            socket.OnClose += e => { LastEvent="Disconnected"; OnServerMessage?.Invoke(LastEvent); };
            socket.OnMessage += bytes => {
                LastEvent=System.Text.Encoding.UTF8.GetString(bytes);
                OnServerMessage?.Invoke(LastEvent);
            };
            await socket.Connect();
        } catch(Exception e) { LastEvent=e.Message; OnServerMessage?.Invoke(LastEvent); }
    }
    public async void CreateRoom(string playerName,int maxPlayers) =>
        await Send(new LudoNetMessage { type="create_room", name=playerName, maxPlayers=Mathf.Clamp(maxPlayers,2,4) });
    public async void JoinRoom(string playerName,string code) =>
        await Send(new LudoNetMessage { type="join_room", name=playerName, roomCode=code });
    public async void StartRoom() => await Send(new LudoNetMessage { type="start_game" });
    public async void LeaveRoom() => await Send(new LudoNetMessage { type="leave_room" });
    public async void SendAction(string kind,int token=-1,bool nextSeat=false) =>
        await Send(new LudoNetMessage { type="game_action", action=new LudoNetAction { kind=kind, token=token, nextSeat=nextSeat } });
    async Task Send(LudoNetMessage msg) {
        if(!Connected) { LastEvent="Not connected to online server"; OnServerMessage?.Invoke(LastEvent); return; }
        try { await socket.SendText(JsonUtility.ToJson(msg)); }
        catch(Exception e) { LastEvent=e.Message; OnServerMessage?.Invoke(LastEvent); }
    }
    void Update() { socket?.DispatchMessageQueue(); }
    async void OnApplicationQuit() { if(socket!=null) await socket.Close(); }
}
