const dns = require('node:dns')
const {promisify} = require('node:util')
const system = promisify(dns.lookup)
const cache = new Map()

// Use literal resolver addresses with certificate checks against the TLS name.
async function httpsAnswers(host,family) {
  const type=family===6?28:1
  const query=(ip,name,path)=>new Promise((resolve,reject)=>{
    const req=require('node:https').get({
      host:ip,servername:name,headers:{host:name,accept:'application/dns-json'},
      path:path+'?name='+encodeURIComponent(host)+'&type='+type,
      signal:AbortSignal.timeout(2100)
    },res=>{
      let data=''
      res.on('data',chunk=>{data+=chunk})
      res.on('error',reject)
      res.on('end',()=>{
        try {
          const list=JSON.parse(data).Answer.filter(a=>a.type===type &&
            require('node:net').isIP(a.data)===(type===1?4:6))
          if(!list.length)throw Error('No address')
          resolve(list.map(a=>({address:a.data,family:type===1?4:6})))
        }catch(e){reject(e)}
      })
    })
    req.on('error',reject)
  })
  return Promise.any([query('1.1.1.1','cloudflare-dns.com','/dns-query'),
    query('8.8.8.8','dns.google','/resolve')])
}

// Only this game process uses fallback resolvers. Keep the hostname for TLS.
async function addresses(host, family, lookup = system, Resolver = dns.promises.Resolver) {
  const key = host + ':' + family
  const hit = cache.get(key)
  if (hit?.until > Date.now()) return hit.values
  const primary = lookup(host, {family, all:true})
  let timer
  const slow = new Promise(resolve => { timer = setTimeout(resolve, 800) })
  let values = await Promise.race([primary.catch(()=>null), slow])
  clearTimeout(timer)
  if (!values?.length) {
    const backup = async ip => {
      const resolver = new Resolver({timeout:1500, tries:1})
      resolver.setServers([ip])
      const ips = await (family===6 ? resolver.resolve6(host) : resolver.resolve4(host))
      if (!ips.length) throw Error('No addresses')
      return ips.map(address=>({address,family:family===6?6:4}))
    }
    let timeout
    try {
      values = await Promise.race([
        Promise.any([primary, backup('1.1.1.1'), backup('8.8.8.8'), ...(Resolver===dns.promises.Resolver ? [httpsAnswers(host,family)] : [])]),
        new Promise((_,reject)=>{timeout=setTimeout(()=>reject(Error('DNS timeout')),2300)})
      ])
    } finally { clearTimeout(timeout) }
  }
  cache.set(key,{values,until:Date.now()+30000})
  return values
}
function install() {
  dns.lookup = (host, opts, cb) => {
    if (typeof opts==='function') { cb=opts; opts={} }
    const family = typeof opts==='number' ? opts : opts?.family || 0
    addresses(host,family).then(list=>{
      if(opts?.all) cb(null,list)
      else cb(null,list[0].address,list[0].family)
    },()=>cb(Object.assign(Error('DNS lookup failed'),{code:'ENOTFOUND'})))
  }
}

async function guest(Client, Server, directory) {
  const code=process.env.BOOTH_JOIN
  if (!/^[1-9]\d{5}$/.test(code)) throw Error('Invalid code')
  let url=process.env.BOOTH_INVITE
  if (!url) {
    const response=await fetch(directory+code,{redirect:'error',signal:AbortSignal.timeout(8500)})
    if (!response.ok) throw Error('Directory '+response.status)
    url=(await response.text()).trim().replace(/^https:\/\/(z\d{1,3})--([a-z0-9-]{1,55})\.trycloudflare\.com$/,'https://$2.$1.trycloudflare.com')
    if (!url.endsWith('.trycloudflare.com')) throw Error('Invalid directory record')
  }
  if (!/^https:\/\/[a-z0-9-]{1,63}(?:\.z\d{1,3}\.trycloudflare\.com|\.trycloudflare\.com|(?:\.app)?\.lhr\.life)$/.test(url))
    throw Error('Invalid invitation')
  const bridge = new Server({host:'127.0.0.1',port:0,path:'/play',maxPayload:4096})
  bridge.on('connection',local=>{
    const remote = new Client('wss://'+new URL(url).host+'/play',{handshakeTimeout:24000,maxPayload:4096,perMessageDeflate:false})
    let acknowledged=false
    const send=(data,binary)=>{
      if(remote.readyState!==1)return
      if(binary) forward(remote,data)
      else remote.send(data,{binary:false})
    }
    local.on('message',(data,binary)=>{
      if(remote.readyState===0) remote.once('open',()=>send(data,binary))
      else send(data,binary)
    })
    remote.on('message',(data,binary)=>{
      if(local.readyState!==1)return
      if(binary) return local.send(data)
      if(acknowledged) return signal(remote,data)
      if(data.toString()!==code)return remote.close(1008)
      acknowledged=true
      // Wait for ICE before starting Unity's handshake timeout.
      negotiate(remote,()=>local,false,()=>{if(local.readyState===1)local.send(code)})
    })
    remote.on('error',()=>local.terminate())
    local.on('error',()=>remote.terminate())
    remote.on('close',code=>local.close(code===1008?1008:1011))
    local.on('close',()=>remote.terminate())
  })
  await require('node:events').once(bridge,'listening')
  console.log('GUEST '+bridge.address().port+' '+code+' OK')
}
module.exports={install,guest,addresses}


// Only authenticated room members exchange ICE candidates over the existing WSS link.
// Unity Transport already handles ordering/retries. Keep voice and motion datagrams fresh.
function forward(ws,data){
  const dc=ws.direct
  if(dc?.isOpen()){
    try { if(dc.bufferedAmount()<65536 && dc.sendMessageBinary(data)) return }catch{}
  }
  if(ws.readyState===1 && ws.bufferedAmount<65536)ws.send(data)
}
function signal(ws,data){
  if(!ws.rtc || data.length>4096 || ++ws.signalCount>64)return
  try{
    const msg=JSON.parse(data.toString())
    if(typeof msg.candidate==='string') ws.rtc.addRemoteCandidate(msg.candidate,'0')
    else if(typeof msg.sdp==='string' && msg.type===ws.expected && !ws.rtc.remoteDescription())
      ws.rtc.setRemoteDescription(msg.sdp,msg.type)
  }catch{}
}
function negotiate(ws,recipient,host,ready=()=>{}){
  let done=false
  const start=()=>{if(!done){done=true;ready()}}
  const timer=setTimeout(start,12000)
  ws.once('close',()=>{
    clearTimeout(timer)
    ws.direct?.close()
    ws.rtc?.close()
  })
  try{
    const rtc=require('./node_datachannel.node')
    const pc=ws.rtc=new rtc.PeerConnection(host?'Host':'Guest',{
      iceServers:['stun:stun.l.google.com:19302','stun:stun.cloudflare.com:3478']
    })
    ws.signalCount=0
    ws.expected=host?'answer':'offer'
    function write(msg){if(ws.readyState===1)ws.send(JSON.stringify(msg))}
    pc.onLocalDescription((sdp,type)=>write({sdp,type}))
    pc.onLocalCandidate((candidate,mid)=>write({candidate,mid}))
    function attach(channel){
      channel.onMessage(data=>{
        const local=recipient()
        if(Buffer.isBuffer(data)&&data.length<=4096&&local?.readyState===1)local.send(data)
      })
      channel.onOpen(()=>{
        ws.direct=channel
        clearTimeout(timer)
        console.error('Direct data channel established')
        start()
      })
      channel.onClosed(()=>{ws.direct=null})
    }
    if(host)attach(pc.createDataChannel('game',{unordered:true,maxRetransmits:0}))
    else pc.onDataChannel(attach)
  }catch(e){console.error(e.message);start()}
}
Object.assign(module.exports,{forward,signal,negotiate})
