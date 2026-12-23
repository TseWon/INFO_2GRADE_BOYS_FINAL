const assert=require('assert'),fs=require('fs'),nodes={};
function node(){return {children:[],append(n){this.children.push(n)},replaceChildren(){this.children=[]}}}
const render=new Function('document','location','window','sessionStorage',fs.readFileSync('artifacts/MonitorCheck.js','utf8').split('poll();setInterval')[0]+';return render')({createElement:node,getElementById:id=>nodes[id]??=node()},{pathname:'/sample'},{scrollTo(){}},{});
let d={session:'test',solo:0,multi:0,discovery:true,stations:['multi','solo'].map((mode,i)=>({ip:'192.168.0.'+(i+1),age:0,game:{session:mode,mode,stage:'test',steps:5,step:i+1,solo:0,multi:0}}))};
render(d);assert.equal(nodes.boards.children.length,2);assert(nodes.alert.hidden);
d.stations[1].age=10;Object.assign(d.stations[0].game,{multi:1,lastMulti:true,history:'M1797928688514'});d.multi++;
render(d);assert(!nodes.alert.hidden);assert.equal(nodes.list.children.length,1);assert(nodes.count.textContent.startsWith('1'));nodes.alert.hidden=true;render(d);assert(nodes.alert.hidden);console.log('PASS cards, offline, clear history, alert dedup')
