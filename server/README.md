# SUPER LUDO PRO online server (MVP)

This service provides WebSocket room creation/joining, 2–4 player waiting rooms, host start, turn ownership checks, and game-action broadcast.

## Run locally
```bash
npm install
npm start
```
Health endpoint: `/health`; WebSocket endpoint: `ws://localhost:3000`.

## Render
Deploy this folder as a Node web service (or use `render.yaml`). After deployment, use the service's secure `wss://` URL in the Unity client.

## Protocol
- `{"type":"create_room","name":"Player","maxPlayers":4}`
- `{"type":"join_room","name":"Player","roomCode":"ABC123"}`
- `{"type":"start_game"}` (host only, minimum two players)
- `{"type":"game_action","action":{"kind":"roll"}}`
- `{"type":"game_action","action":{"kind":"move","token":0,"nextSeat":true}}`
- `{"type":"leave_room"}`

Server events: `created`, `joined`, `room_update`, `game_started`, `game_action`, `left`, and `error`.

## Important security and release limitations
This is an initial room/turn relay MVP, not a production authoritative game server. It does not yet validate dice rolls, token movement, captures, safe squares, win conditions, player identity, abuse/rate limits, or reconnect/resume. Do not expose it as a secure competitive game until those checks are implemented. Use TLS (wss) in production. No real-money play or wagering is supported.
