
const el=id=>document.getElementById(id);
let ctx,enabled=false,last=0,busy=false;
function ring(){
 if(!enabled||!ctx)return;
 ctx.resume().catch(()=>{});
 [659,880,1318].forEach((f,i)=>{const o=ctx.createOscillator(),g=ctx.createGain(),t=ctx.currentTime+i*.16;
 o.frequency.value=f;g.gain.setValueAtTime(.001,t);g.gain.exponentialRampToValueAtTime(.24,t+.02);g.gain.exponentialRampToValueAtTime(.001,t+.45);
 o.connect(g);g.connect(ctx.destination);o.start(t);o.stop(t+.46)})
}
el('sound').onclick=async()=>{try{ctx=ctx||new (window.AudioContext||window.webkitAudioContext)();await ctx.resume();enabled=!enabled;el('sound').textContent=enabled?'소리 알림 끄기':'소리 알림 켜기';ring()}catch{el('sound').textContent='소리 지원 안 됨'}};
function alertUser(txt,m){el('alert').hidden=false;el('alert').className=m?'multi':'';el('message').textContent=txt;ring();window.scrollTo(0,0)}
el('test').onclick=()=>alertUser('테스트 알림',false);
const storage='seen:'+location.pathname;
let session,seen={};
function add(parent,tag,txt,cls){
 const node=document.createElement(tag);node.textContent=txt;if(cls)node.className=cls;parent.append(node);return node
}
function render(data){
 const boards=el('boards'),list=el('list'),rows=[];
 boards.replaceChildren();list.replaceChildren();
 let online=0,delta=0,notice;
 if(session!==data.session){
   session=data.session;seen={};el('alert').hidden=true;
   try{const saved=JSON.parse(sessionStorage.getItem(storage));if(saved?.session===session)seen=saved.seen||{}}catch{}
 }
 el('warning').hidden=data.discovery;
 el('solo').textContent=data.solo;el('multi').textContent=data.multi;
 for(const station of data.stations){
   const g=station.game, live=station.age<9, label={solo:'솔로',multi:'멀티',menu:'대기'}[g.mode];
   if(live)online++;
   const id=station.ip+' · '+g.session.slice(0,4).toUpperCase();
   const card=add(boards,'div','', 'station '+g.mode+(live?'':' off'));
   const top=add(card,'header','');
   add(top,'span',label+(g.role?' / '+g.role:''),'tag');add(top,'small',id);
   const success=g.stage==='탈출 성공';
   add(card,'h3',(g.step?g.step+' / '+g.steps+'　':'')+g.stage);
   if(g.detail)add(card,'small',g.detail);
   if(g.steps){
     const bar=add(card,'div','','bar');
     for(let i=1;i<=g.steps;i++)add(bar,'div','',i<g.step||success?'done':i===g.step?'now':'');
   }
   add(card,'small',(live?'연결됨':'연결 끊김 · '+station.age+'초 전')+
    (g.round?'　라운드 '+g.round:'')+'　음량 '+g.volume+'%　클리어 '+(g.solo+g.multi)+'회');
   const total=g.solo+g.multi, prior=seen[g.session]||0;
   if(total>prior){delta+=total-prior;notice={id,m:g.lastMulti}}
   seen[g.session]=total;
   for(const event of (g.history||'').split(',')){
     if(/^[SM]\d{13}$/.test(event))rows.push({id,m:event[0]==='M',ms:Number(event.slice(1))})
   }
 }
 el('count').textContent=online+'대 연결 · '+(data.stations.length-online)+'대 오프라인';
 el('empty').hidden=rows.length>0;
 for(const row of rows.sort((a,b)=>b.ms-a.ms).slice(0,50)){
   const item=add(list,'li','');add(item,row.m?'i':'b',row.m?'멀티':'솔로');
   add(item,'span',row.id);add(item,'time',new Date(row.ms).toLocaleTimeString('ko-KR',{hour12:false}));
 }
 if(delta)alertUser((notice.m?'멀티':'솔로')+' 탈출 성공! '+notice.id+(delta>1?' 외 '+(delta-1)+'건':''),notice.m);
 try{sessionStorage.setItem(storage,JSON.stringify({session,seen}))}catch{}
}
async function poll(){
 if(busy)return;busy=true;
 const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),3500);
 try{
 const res=await fetch(location.pathname+'/state',{cache:'no-store',signal:controller.signal});if(!res.ok)throw Error();
 render(await res.json());el('status').className='on';el('status').textContent='● 실시간 연결됨';
 }catch{el('status').className='';el('status').textContent='● 연결 끊김 · 재시도 중';el('count').textContent='마지막 수신 상태'}
 finally{clearTimeout(timer);busy=false}
}
poll();setInterval(poll,1200);document.addEventListener('visibilitychange',poll)

