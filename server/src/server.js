const http = require("http");
const { WebSocket, WebSocketServer } = require("ws");
const crypto = require("crypto");

const PORT = Number(process.env.PORT || 3000);
const rooms = new Map();
const STARTS = [0, 13, 26, 39];
const SAFE = new Set([0, 8, 13, 21, 26, 34, 39, 47]);
const server = http.createServer((req, res) => {
  if (req.url === "/health") {
    res.writeHead(200, { "content-type": "application/json" });
    return res.end(JSON.stringify({ ok: true, service: "super-ludo-pro", rooms: rooms.size }));
  }
  res.writeHead(404); res.end("Not found");
});
const wss = new WebSocketServer({ server, maxPayload: 16 * 1024 });

function send(ws, type, data = {}) {
  if (ws.readyState === WebSocket.OPEN) ws.send(JSON.stringify({ type, ...data }));
}
function roomSnapshot(room) {
  return {
    roomCode: room.code,
    status: room.status,
    players: room.players.map((p, index) => ({ seat: index, name: p.name, connected: p.ws.readyState === WebSocket.OPEN })),
    maxPlayers: room.maxPlayers,
    gameState: room.gameState
  };
}
function broadcast(room, type, data = {}) {
  for (const p of room.players) send(p.ws, type, data);
}
function safeName(value) {
  return String(value || "Player").replace(/[^a-zA-Z0-9 _-]/g, "").trim().slice(0, 18) || "Player";
}
function leave(ws) {
  const code = ws.roomCode;
  if (!code) return;
  const room = rooms.get(code);
  ws.roomCode = null;
  if (!room) return;
  room.players = room.players.filter(p => p.ws !== ws);
  if (room.players.length === 0) rooms.delete(code);
  else broadcast(room, "room_update", roomSnapshot(room));
}
function join(ws, msg) {
  const code = String(msg.roomCode || "").toUpperCase().replace(/[^A-Z0-9]/g, "").slice(0, 6);
  const room = rooms.get(code);
  if (!room) return send(ws, "error", { code: "ROOM_NOT_FOUND", message: "Room not found" });
  if (room.players.length >= room.maxPlayers) return send(ws, "error", { code: "ROOM_FULL", message: "Room is full" });
  if (room.status === "playing") return send(ws, "error", { code: "GAME_STARTED", message: "Game already started" });
  leave(ws);
  room.players.push({ ws, name: safeName(msg.name) });
  ws.roomCode = code;
  send(ws, "joined", { ...roomSnapshot(room), seat: room.players.length - 1 });
  broadcast(room, "room_update", roomSnapshot(room));
}
function create(ws, msg) {
  leave(ws);
  const maxPlayers = Math.max(2, Math.min(4, Number(msg.maxPlayers) || 4));
  let code;
  do { code = crypto.randomBytes(3).toString("hex").toUpperCase(); } while (rooms.has(code));
  const room = { code, maxPlayers, status: "waiting", players: [{ ws, name: safeName(msg.name) }], currentSeat: 0, gameState: { version: 1, turn: 0, dice: null, consecutiveSix: 0, tokens: Array(16).fill(-1), moves: [] } };
  rooms.set(code, room); ws.roomCode = code;
  send(ws, "created", { ...roomSnapshot(room), seat: 0 });
}
function handle(ws, msg) {
  if (!msg || typeof msg.type !== "string") return send(ws, "error", { code: "BAD_MESSAGE", message: "Invalid message" });
  if (msg.type === "create_room") return create(ws, msg);
  if (msg.type === "join_room") return join(ws, msg);
  if (msg.type === "leave_room") { leave(ws); return send(ws, "left"); }
  const room = rooms.get(ws.roomCode);
  if (!room) return send(ws, "error", { code: "NOT_IN_ROOM", message: "Join a room first" });
  const seat = room.players.findIndex(p => p.ws === ws);
  if (msg.type === "start_game") {
    if (room.status !== "waiting") return send(ws, "error", { code: "ALREADY_STARTED", message: "This room has already started" });
    if (seat !== 0) return send(ws, "error", { code: "HOST_ONLY", message: "Only host can start" });
    if (room.players.length < 2) return send(ws, "error", { code: "NEED_PLAYERS", message: "Need at least two players" });
    room.status = "playing"; room.gameState.turn = 0;
    broadcast(room, "game_started", roomSnapshot(room)); return;
  }
  if (msg.type === "game_action") {
    if (room.status !== "playing") return send(ws, "error", { code: "NOT_STARTED", message: "Game has not started" });
    if (seat !== room.gameState.turn) return send(ws, "error", { code: "NOT_YOUR_TURN", message: "Wait for your turn" });
    const action = msg.action;
    if (!action || !["roll","move"].includes(action.kind)) return send(ws, "error", { code: "BAD_ACTION", message: "Unsupported action" });
    if (action.kind === "roll") {
      if (room.gameState.dice !== null) return send(ws, "error", { code: "ROLL_ALREADY_DONE", message: "Move a token before rolling again" });
      const dice = room.gameState.consecutiveSix >= 2 ? crypto.randomInt(1, 6) : crypto.randomInt(1, 7);
      room.gameState.consecutiveSix = dice === 6 ? room.gameState.consecutiveSix + 1 : 0;
      room.gameState.dice = dice;
      const offset = seat * 4;
      const hasMove = room.gameState.tokens.slice(offset, offset + 4).some(pos => pos === -1 ? dice === 6 : pos < 58 && pos + dice <= 58);
      const event = { kind: "roll", dice, noMove: !hasMove };
      if (!hasMove) {
        room.gameState.dice = null;
        room.gameState.turn = (room.gameState.turn + 1) % room.players.length;
      }
      room.gameState.moves.push({ seat, action: event, at: Date.now() });
      return broadcast(room, "game_action", { seat, action: event, state: room.gameState });
    }
    if (room.gameState.dice === null) return send(ws, "error", { code: "ROLL_FIRST", message: "Roll the dice first" });
    if (!Number.isInteger(action.token) || action.token < 0 || action.token > 3) return send(ws, "error", { code: "BAD_TOKEN", message: "Token must be between 0 and 3" });
    const rolledValue = room.gameState.dice;
    const tokenIndex = seat * 4 + action.token;
    const oldProgress = room.gameState.tokens[tokenIndex];
    if (oldProgress === -1 && rolledValue !== 6) return send(ws, "error", { code: "NEED_SIX", message: "A six is required to leave home" });
    if (oldProgress >= 58 || (oldProgress >= 0 && oldProgress + rolledValue > 58)) return send(ws, "error", { code: "INVALID_MOVE", message: "That token cannot move with this dice" });
    const newProgress = oldProgress === -1 ? 0 : oldProgress + rolledValue;
    room.gameState.tokens[tokenIndex] = newProgress;
    const captured = [];
    if (newProgress < 52) {
      const landing = (STARTS[seat] + newProgress) % 52;
      if (!SAFE.has(landing)) {
        for (let otherSeat = 0; otherSeat < room.players.length; otherSeat++) {
          if (otherSeat === seat) continue;
          for (let token = 0; token < 4; token++) {
            const idx = otherSeat * 4 + token;
            const pos = room.gameState.tokens[idx];
            if (pos >= 0 && pos < 52 && (STARTS[otherSeat] + pos) % 52 === landing) {
              room.gameState.tokens[idx] = -1;
              captured.push({ seat: otherSeat, token });
            }
          }
        }
      }
    }
    const won = room.gameState.tokens.slice(seat * 4, seat * 4 + 4).every(pos => pos === 58);
    const event = { kind: "move", token: action.token, dice: rolledValue, progress: newProgress, captured, won };
    room.gameState.moves.push({ seat, action: event, at: Date.now() });
    room.gameState.dice = null;
    if (!won && rolledValue !== 6) room.gameState.turn = (room.gameState.turn + 1) % room.players.length;
    if (won) room.status = "finished";
    broadcast(room, "game_action", { seat, action: event, state: room.gameState });
  }
}
wss.on("connection", ws => {
  ws.on("message", raw => {
    try { handle(ws, JSON.parse(raw.toString())); }
    catch { send(ws, "error", { code: "BAD_JSON", message: "Invalid JSON message" }); }
  });
  ws.on("close", () => leave(ws));
  ws.on("error", () => leave(ws));
});
server.listen(PORT, "0.0.0.0", () => console.log("SUPER LUDO PRO server listening on " + PORT));
