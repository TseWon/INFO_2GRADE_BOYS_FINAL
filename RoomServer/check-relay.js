import {WebSocket} from 'ws'
import {once} from 'node:events'
import {randomBytes} from 'node:crypto'
import assert from 'node:assert/strict'
import {server} from './index.js'
const timer=setTimeout(()=>process.exit(2),20000)
let url=process.argv[2]
if(!url){
 server.listen(0,'127.0.0.1')
 await once(server,'listening')
 url='ws://127.0.0.1:'+server.address().port+'/play'
}
async function join(role,code='000000',token=randomBytes(16).toString('hex'),mode='new'){
 const socket=new WebSocket(url)
 await once(socket,'open')
 socket.send([role,mode,code,token].join(' '))
 const [data]=await once(socket,'message')
 assert.match(data.toString(),/^\d{6}$/)
 if(role==='B')assert.equal(data.toString(),code)
 return {socket,token,code:data.toString()}
}
const a=await join('A')
const b=await join('B',a.code)
async function send(from,to){
 const buf=randomBytes(1100)
 from.socket.send(buf)
 const [received]=await once(to.socket,'message')
 assert.deepEqual(buf,received)
}
await send(a,b)
await send(b,a)
b.socket.close()
await once(b.socket,'close')
const again=await join('B',a.code,b.token,'resume')
await send(a,again)
console.log('PASS: six-digit join, bidirectional packets, reconnect')
again.socket.close()
a.socket.close()
if(server.listening) server.close()
clearTimeout(timer)
