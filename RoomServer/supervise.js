import {spawn} from 'node:child_process'
import fs from 'node:fs'
import {setTimeout as delay} from 'node:timers/promises'
import {once} from 'node:events'
const stop = 'stop.flag'
fs.rmSync(stop,{force:true})
let worker
process.once('SIGINT',()=>{fs.writeFileSync(stop,'stop');worker?.kill()})
let wait=3000
while(!fs.existsSync(stop)){
  const start=Date.now()
  worker=spawn(process.execPath,['start.js'],{stdio:'inherit',windowsHide:true,env:{...process.env,FACILITY_SUPERVISED:'1'}})
  await once(worker,'exit')
  if(fs.existsSync(stop)) break
  if(Date.now()-start>120000) wait=3000
  console.log('Relay interrupted. Retrying in',wait/1000,'seconds.')
  await delay(wait)
  wait=Math.min(60000,wait*2)
}
