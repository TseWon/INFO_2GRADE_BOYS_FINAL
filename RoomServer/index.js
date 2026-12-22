import network from '../Assets/StreamingAssets/BoothRelay/network.cjs'
import { createServer } from 'node:http'
import { randomInt } from 'node:crypto'
import { WebSocketServer } from 'ws'

export const server = createServer((req, res) => {
  res.end('Facility rooms')
})
const sockets = new WebSocketServer({ server, path: '/play', maxPayload: 4096 })
export const rooms = new Map()
export const booth = { code:null, key:null }
const attempts = new Map()

function remove(room) {
  if (rooms.get(room.code) !== room) return
  rooms.delete(room.code)
  for (const player of [room.A, room.B]) player?.socket?.close(1008)
}

sockets.on('connection', (ws, req) => {
  const ip = req.headers['cf-connecting-ip'] || req.socket.remoteAddress
  let room, seat, player, count = 0, since = Date.now()
  const deadline = setTimeout(() => ws.terminate(), 10000)
  ws.alive = true
  ws.on('pong', () => { ws.alive = true })
  ws.on('error', () => ws.terminate())
  ws.on('close', () => {
    clearTimeout(deadline)
    if (player?.socket !== ws) return
    player.socket = null
    setTimeout(() => { if (!player.socket) remove(room) }, 20000).unref()
  })
  ws.on('message', (bytes, binary) => {
    if (ws.readyState !== 1) return
    if (Date.now() - since > 1000) { count = 0; since = Date.now() }
    if (++count > 200) return ws.close(1008)
    if (player) {
      if (!binary && seat==='B' && player.socket===ws) return network.signal(ws,bytes)
      if (!binary || player.socket !== ws) return ws.close(1008)
      const peer = room[seat === 'A' ? 'B' : 'A']?.socket
      if (peer?.readyState === 1) network.forward(peer,bytes)
      return
    }
    const match = !binary && /^([AB]) (new|resume) (\d{6}) ([a-f0-9]{32})$/.exec(bytes.toString())
    if (!match) return ws.close(1008)
    const [, role, mode, code, token] = match
    seat = role
    room = rooms.get(code)
    if (mode === 'new') {
      attempts.set(ip, (attempts.get(ip) || 0) + 1)
      if (attempts.get(ip) > 30) return ws.close(1008)
      if (seat === 'A') {
        if (booth.key && (token !== booth.key || !booth.code || rooms.size)) return ws.close(1008)
        if (rooms.size >= 64) return ws.close(1008)
        do { room = { code: booth.code || String(randomInt(100000, 1000000)) } } while (rooms.has(room.code))
        rooms.set(room.code, room)
      } else if (!room?.A?.socket || room.B) return ws.close(1008)
      room[seat] = { token }
    } else if (room?.[seat]?.token !== token) return ws.close(1008)
    player = room[seat]
    player.socket?.terminate()
    player.socket = ws
    clearTimeout(deadline)
    ws.send(room.code)
    if(seat==="B" && room.A?.socket)network.negotiate(ws,()=>room.A?.socket,true)
  })
})

setInterval(() => attempts.clear(), 60000).unref()
setInterval(() => {
  for (const ws of sockets.clients) {
    if (!ws.alive) ws.terminate()
    else { ws.alive = false; ws.ping() }
  }
}, 15000).unref()
