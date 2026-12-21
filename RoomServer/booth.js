import {server,booth,rooms} from './index.js'
import {spawn} from 'node:child_process'
import {randomInt,randomBytes} from 'node:crypto'
import {setTimeout as delay} from 'node:timers/promises'
import {join} from 'node:path'
const directory='https://facility-booth-9354.vercel.app/api/room?code='
const owner=randomBytes(24).toString('hex')
booth.key=process.env.BOOTH_KEY
if(!/^[0-9a-f]{32}$/.test(booth.key))throw Error('Missing host key')
delete process.env.BOOTH_KEY
let child,url,closing=false
async function publish(code,remove=false){
 const result=await fetch(directory+code,{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({url,owner,remove}),signal:AbortSignal.timeout(7000)})
 if(result.status===409)return false
 if(!result.ok||await result.text()!=='ok')throw Error('Directory '+result.status)
 return true
}
async function stop(){
 if(closing)return
 closing=true
 child?.kill()
 if(booth.code)await publish(booth.code,true).catch(()=>{})
 process.exit()
}
process.stdin.resume()
process.stdin.on('end',stop)
process.stdin.on('data',stop)
process.on('exit',()=>child?.kill())
process.on('SIGTERM',stop)
process.on('SIGINT',stop)
async function run(){
 await new Promise((resolve,reject)=>server.once('error',reject).listen(0,'127.0.0.1',resolve))
 const port=server.address().port
 const local='http://127.0.0.1:'+port
 child=spawn(join(process.cwd(),'cloudflared.exe'),['tunnel','--no-autoupdate','--protocol','http2','--url',local],{windowsHide:true,stdio:['ignore','ignore','pipe']})
 child.on('exit',stop)
 child.on('error',stop)
 let log=''
 child.stderr.on('data',chunk=>{
  log=(log+chunk).slice(-4096)
  url??=log.match(/https:\/\/[a-z0-9-]+\.trycloudflare\.com/)?.[0]
 })
 const deadline=Date.now()+90000
 while(!closing){
  if(Date.now()>deadline)throw Error('Tunnel timeout')
  if(url){
   try{const r=await fetch(url,{signal:AbortSignal.timeout(4500)});if(await r.text()==='Facility rooms')break}catch{}
  }
  await delay(1200)
 }
 if(closing)return
 for(let i=0;i<5;i++){
  const code=String(randomInt(100000,1000000))
  if(!await publish(code))continue
  booth.code=code
  let verified=false
  for(let n=0;n<6 && !closing;n++){
   try{
    const response=await fetch(directory+code,{signal:AbortSignal.timeout(3500)})
    if(response.ok && await response.text()===url){verified=true;break}
   }catch{}
   await delay(700+n*300)
  }
  if(!verified)throw Error('Directory verification failed')
  console.log('READY '+port+' '+code)
  while(!closing){
   await delay(30000)
   if(closing||rooms.get(code)?.B)continue
   try{if(!await publish(code))return stop()}catch{}
  }
  return
 }
 throw Error('Room numbers busy')
}
run().catch(error=>{console.log('ERROR '+error.message);stop()})
