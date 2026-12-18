import { server } from './index.js'
import { spawn } from 'node:child_process'
import { createHash } from 'node:crypto'
import fs from 'node:fs'
import { setTimeout as delay } from 'node:timers/promises'

const hash = '6957105acaf646bd45a85f651057bde93738a7124dc41d6324f8abfe530a7264'
if (!fs.existsSync('cloudflared.exe')) {
  const response = await fetch('https://github.com/cloudflare/cloudflared/releases/download/2026.12.2/cloudflared-windows-amd64.exe')
  if (!response.ok) throw Error('Tunnel download failed')
  fs.writeFileSync('cloudflared.exe', Buffer.from(await response.arrayBuffer()))
}
if (createHash('sha256').update(fs.readFileSync('cloudflared.exe')).digest('hex') !== hash)
  throw Error('Tunnel checksum mismatch')
const config = JSON.parse(fs.readFileSync('.vercel/project.json'))
fs.mkdirSync('address/.vercel', { recursive: true })
fs.writeFileSync('address/.vercel/project.json', JSON.stringify({projectId: config.projectId, orgId: config.orgId}))
await new Promise((resolve, reject) => server.once('error', reject).listen(34771, '127.0.0.1', resolve))
fs.rmSync('stop.flag', {force:true})
const tunnel = spawn('./cloudflared.exe', ['tunnel','--no-autoupdate','--protocol','http2','--url','http://127.0.0.1:34771'], {windowsHide:true})
process.on('exit', () => tunnel.kill())
process.on('SIGINT', () => process.exit())
setInterval(() => { if (fs.existsSync('stop.flag')) process.exit() }, 1000)
tunnel.on('exit', () => process.exit(1))
const url = await new Promise((resolve, reject) => {
  const timeout = setTimeout(() => reject(Error('Tunnel failed')), 45000)
  tunnel.stderr.on('data', chunk => {
    const match = /https:\/\/[a-z0-9-]+\.trycloudflare\.com/.exec(chunk.toString())
    if (match) { clearTimeout(timeout); resolve(match[0]) }
    if (chunk.toString().includes(' ERR ')) console.error(chunk.toString())
  })
})
console.log('Connecting', url)
for(let i=0;i<100;i++){
  try {
    const response = await fetch(url, {signal:AbortSignal.timeout(4000)})
    if(await response.text() === 'Facility rooms'){
      break
    }
  } catch {}
  if (i===99) throw Error('Tunnel not reachable')
  await delay(2000)
}
fs.writeFileSync('address/endpoint.txt', url)
const publish = spawn('cmd.exe', ['/d','/c','vercel.cmd deploy --prod --yes'], {cwd:'address', stdio:'inherit', windowsHide:true})
const result = await new Promise(resolve => publish.on('exit', resolve))
if (result) throw Error('Address update failed. Check vercel login.')
console.log('READY - keep this window open while playing. Press Ctrl+C to stop.')
