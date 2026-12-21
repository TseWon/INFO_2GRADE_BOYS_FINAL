import {spawn} from 'node:child_process'
import {once} from 'node:events'
import {randomBytes} from 'node:crypto'
import {WebSocket} from 'ws'
import assert from 'node:assert/strict'
import {resolve} from 'node:path'
const cwd=resolve('../Assets/StreamingAssets/BoothRelay')
const key=randomBytes(16).toString('hex')
const child=spawn(cwd+'/node.exe',['booth.cjs'],{cwd,windowsHide:true,env:{...process.env,BOOTH_KEY:key},stdio:['pipe','pipe','inherit']})
const timer=setTimeout(()=>{child.stdin.end();process.exit(2)},130000)
try{
 const line=String((await once(child.stdout,'data'))[0]).trim()
 console.log(line)
 const [state,port,code]=line.split(' ')
 assert.equal(state,'READY')
 const lookup='https://facility-booth-9354.vercel.app/api/room?code='+code
 const url=await (await fetch(lookup)).text()
 const a=new WebSocket('ws://127.0.0.1:'+port+'/play')
 await once(a,'open')
 a.send('A new 000000 '+key)
 assert.equal(String((await once(a,'message'))[0]),code)
 const b=new WebSocket(url.replace('https:','wss:')+'/play')
 await once(b,'open')
 b.send('B new '+code+' '+randomBytes(16).toString('hex'))
 assert.equal(String((await once(b,'message'))[0]),code)
 for(const [from,to] of [[a,b],[b,a]]){
 const packet=randomBytes(1200); from.send(packet); assert.deepEqual((await once(to,'message'))[0],packet)
 }
 console.log('PASS join and packets')
 child.stdin.end()
 await once(child,'exit')
 assert.equal((await fetch(lookup)).status,404)
 console.log('PASS shutdown and removal')
}finally{child.stdin.end();clearTimeout(timer)}
