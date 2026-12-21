import {getCache} from '@vercel/functions'
export default async function handler(req,res){
 res.setHeader('Cache-Control','no-store')
 const code=req.query.code
 if(typeof code!=='string'||!/^\d{6}$/.test(code))return res.status(400).end()
 const cache=getCache({namespace:'booth1'})
 const entry=await cache.get(code)
 if(req.method==='GET'){
  if(!entry || !entry.url || entry.until<Date.now())return res.status(404).end()
  return res.status(200).send(entry.url)
 }
 if(req.method!=='POST')return res.status(405).end()
 const {url,owner,remove}=req.body||{}
 if(typeof owner!=='string'||!/^[a-f0-9]{48}$/.test(owner)||typeof url!=='string'||!/^https:\/\/[a-z0-9-]{1,63}\.trycloudflare\.com$/.test(url))return res.status(400).end()
 if(entry && entry.owner!==owner)return res.status(409).end()
 if(remove){if(entry)await cache.set(code,{owner,until:0},{ttl:10})}
 else await cache.set(code,{url,owner,until:Date.now()+90000},{ttl:90})
 return res.status(200).send('ok')
}
