import {spawn} from 'node:child_process'
import {once} from 'node:events'
import {randomBytes} from 'node:crypto'
import {fileURLToPath} from 'node:url'
import assert from 'node:assert/strict'
const cwd=fileURLToPath(new URL('../Assets/StreamingAssets/BoothRelay/',import.meta.url))
const key=randomBytes(16).toString('hex')
const test=process.argv.includes('--test-room')
let guest
const child=spawn(cwd+'/node.exe',test?['booth.cjs','--test-room']:['booth.cjs'],{cwd,windowsHide:true,env:{...process.env,BOOTH_KEY:key},stdio:['pipe','pipe','inherit']})
const timer=setTimeout(()=>{child.stdin.end();process.exit(2)},130000)
try{
 const line=String((await once(child.stdout,'data'))[0]).trim()
 if(!line.startsWith(test?'DIRECT ':'READY '))throw Error(line)
 const [state,port,code,invite]=line.split(' ')
 assert.equal(state,test?'DIRECT':'READY')
 const lookup='https://facility-booth-9354.vercel.app/api/room?code='+code
 const record=test?invite:await (await fetch(lookup)).text()
 const url=record.replace(/^https:\/\/(z[0-9]{1,3})--([a-z0-9-]{1,55})\.trycloudflare\.com$/,'https://$2.$1.trycloudflare.com')
 assert.match(url,test?/^https:\/\/[a-z0-9-]+(?:\.app)?\.lhr\.life$/:/^https:\/\/[a-z0-9-]{1,63}(?:\.z[0-9]{1,3})?\.trycloudflare\.com$/)
 const a=new WebSocket('ws://127.0.0.1:'+port+'/play')
 await once(a,'open')
 a.send('A new 000000 '+key)
 assert.equal((await once(a,'message'))[0].data,code)
 console.log('PASS host',test?'test invite':'directory')
 guest=spawn(cwd+'/node.exe',['booth.cjs'],{cwd,windowsHide:true,env:{...process.env,BOOTH_KEY:randomBytes(16).toString('hex'),BOOTH_JOIN:code,BOOTH_INVITE:test?invite:''},stdio:['pipe','pipe','inherit']})
 const reply=String((await once(guest.stdout,'data'))[0]).trim()
 assert.match(reply,/^GUEST [0-9]+ [0-9]{6} OK$/)
 const b=new WebSocket('ws://127.0.0.1:'+reply.split(' ')[1]+'/play')
 await once(b,'open',{signal:AbortSignal.timeout(18000)})
 b.send('B new '+code+' '+randomBytes(16).toString('hex'))
 assert.equal((await once(b,'message'))[0].data,code)
 console.log('PASS external WSS guest')
 for(const [from,to] of [[a,b],[b,a]]){
 to.binaryType='arraybuffer'
  const packet=randomBytes(1200); from.send(packet); assert.deepEqual(Buffer.from((await once(to,'message'))[0].data),packet)
 }
 console.log('PASS join and packets')
 a.close(); b.close()
 child.stdin.end()
 await once(child,'exit')
 if(!test){
 for(let n=0;n<6 && (await fetch(lookup)).status!==404;n++)await new Promise(r=>setTimeout(r,1000))
 assert.equal((await fetch(lookup)).status,404)
 }
 console.log('PASS shutdown')
}finally{guest?.stdin.end();child.stdin.end();clearTimeout(timer)}
