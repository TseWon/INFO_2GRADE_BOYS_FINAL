const {addresses}=require('../Assets/StreamingAssets/BoothRelay/network.cjs')
const assert=require('node:assert/strict')
let calls=0
class Resolver {
  setServers(ips){this.ip=ips[0]}
  async resolve4(){calls++;if(this.ip==='1.1.1.1')throw Error('blocked');return ['192.0.2.1']}
}
;(async()=>{
  for(const [host,lookup] of [['blocked.invalid',async()=>{throw Error('offline')}],['slow.invalid',()=>new Promise(()=>{})]]){
    const result=await addresses(host,0,lookup,Resolver)
    assert.equal(result[0].address,'192.0.2.1')
    assert.equal(await addresses(host,0,lookup,Resolver),result)
  }
  assert.equal(calls,4)
  console.log('PASS failed DNS, delayed DNS, secondary resolver, cache')
})()
