import {server,booth,rooms} from './index.js'
import {spawn} from 'node:child_process'
import {randomInt,randomBytes} from 'node:crypto'
import {setTimeout as delay} from 'node:timers/promises'
import {join} from 'node:path'
import network from '../Assets/StreamingAssets/BoothRelay/network.cjs'
import { WebSocket, WebSocketServer } from 'ws'
network.install()
const directory='https://facility-booth-9354.vercel.app/api/room?code='
const owner=randomBytes(24).toString('hex')
booth.key=process.env.BOOTH_KEY
if(!/^[0-9a-f]{32}$/.test(booth.key))throw Error('Missing host key')
delete process.env.BOOTH_KEY
let child,url,closing=false,listed=false
// The deployed directory accepts one DNS label. Encode only the zone in
// the directory record, never in the actual TLS / WebSocket endpoint.
function directoryUrl(){
 return url.replace(/^https:\/\/([a-z0-9-]+)\.(z\d+)\.trycloudflare\.com$/, 'https://$2--$1.trycloudflare.com')
}
async function publish(code,remove=false){
 const result=await fetch(directory+code,{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({url:directoryUrl(),owner,remove}),signal:AbortSignal.timeout(7000)})
 if(result.status===409)return false
 if(!result.ok||await result.text()!=='ok')throw Error('Directory '+result.status)
 return true
}
async function stop(){
 if(closing)return
 closing=true
 child?.kill()
 if(listed)await publish(booth.code,true).catch(()=>{})
 process.exit()
}
process.stdin.resume()
process.stdin.on('end',stop)
process.stdin.on('data',stop)
process.on('exit',()=>child?.kill())
process.on('SIGTERM',stop)
process.on('SIGINT',stop)
async function testTunnel(port){
 const targets=await network.addresses('localhost.run',4)
 if(closing)return
 // SSH host key pinned to the ED25519 fingerprint published by localhost.run.
 child=spawn(join(process.env.SystemRoot,'System32','OpenSSH','ssh.exe'),[
  '-F','NUL','-T','-o','BatchMode=yes','-o','IdentityAgent=none','-o','PubkeyAuthentication=no',
  '-o','UserKnownHostsFile=booth_hosts.txt','-o','StrictHostKeyChecking=yes','-o','ExitOnForwardFailure=yes',
  '-o','ServerAliveInterval=15','-o','ConnectTimeout=12','-R','80:127.0.0.1:'+port,'-o','HostKeyAlias=localhost.run','nokey@'+targets[0].address
 ],{windowsHide:true,stdio:['ignore','pipe','ignore']})
 child.on('error',()=>{console.log('ERROR OpenSSH');stop()})
 child.on('exit',()=>{if(!closing&&!booth.code)console.log('ERROR Test tunnel closed');stop()})
 let log=''
 child.stdout.on('data',chunk=>{
  log=(log+chunk).slice(-16384)
  url??=log.match(/https:\/\/[a-z0-9-]{1,63}(?:\.app)?\.lhr\.life\b/)?.[0]
 })
 const deadline=Date.now()+40000
 while(!closing){
  if(Date.now()>deadline)throw Error('Test tunnel timeout')
  if(url){
   try{
    const r=await fetch(url,{redirect:'error',signal:AbortSignal.timeout(6500)})
    if(r.ok && await r.text()==='Facility rooms'){
     booth.code=String(randomInt(100000,1000000))
     console.log('DIRECT '+port+' '+booth.code+' '+url)
     return
    }
   }catch{}
  }
  await delay(800)
 }
}
async function run(){
 await new Promise((resolve,reject)=>server.once('error',reject).listen(0,'127.0.0.1',resolve))
 const port=server.address().port
 if(process.argv.includes('--test-room'))return testTunnel(port)
 const local='http://127.0.0.1:'+port
 child=spawn(join(process.cwd(),'cloudflared.exe'),['tunnel','--no-autoupdate','--protocol','http2','--url',local],{windowsHide:true,stdio:['ignore','ignore','pipe']})
 child.on('exit',()=>{if(!closing&&!booth.code)console.log('ERROR '+(limited?'Cloudflare 429':'Tunnel exited'));stop()})
 child.on('error',stop)
 let log='',registered=false,limited=false
 child.stderr.on('data',chunk=>{
  log=(log+chunk).slice(-8192)
  if(log.includes('status 429'))limited=true
  url??=log.match(/https:\/\/[a-z0-9-]{1,55}(?:\.z\d{1,3})?\.trycloudflare\.com\b/)?.[0]
  if(log.includes('Registered tunnel connection'))registered=true
 })
 // Verify the public endpoint, not just the local origin or the tunnel process.
 const deadline=Date.now()+65000
 let detail='Tunnel timeout'
 while(!closing){
  if(Date.now()>deadline)throw Error(detail)
  if(url && registered){
   try{
    const response=await fetch(url,{redirect:'error',signal:AbortSignal.timeout(4500)})
    if(response.ok && await response.text()==='Facility rooms')break
    detail='Public HTTP '+response.status
   }catch(e){detail='Public '+(e.cause?.code||e.name)}
  }
  await delay(url?2200:300)
 }
 if(closing)return
 for(let i=0;i<5;i++){
  const code=String(randomInt(100000,1000000))
  try{if(!await publish(code))continue;listed=true}
  catch{booth.code=code;console.log('DIRECT '+port+' '+code+' '+url);return}
  booth.code=code
  let verified=false
  for(let n=0;n<6 && !closing;n++){
   try{
    const response=await fetch(directory+code,{signal:AbortSignal.timeout(3500)})
    if(response.ok && await response.text()===directoryUrl()){verified=true;break}
   }catch{}
   await delay(700+n*300)
  }
  if(!verified){console.log('DIRECT '+port+' '+code+' '+url);return}
  console.log('READY '+port+' '+code+' '+url)
  while(!closing){
   await delay(30000)
   if(closing||rooms.get(code)?.B)continue
   try{if(!await publish(code))return stop()}catch{}
  }
  return
 }
 throw Error('Room numbers busy')
}
;(process.env.BOOTH_JOIN ? network.guest(WebSocket,WebSocketServer,directory) : run()).catch(error=>{console.log('ERROR '+error.message);stop()})
