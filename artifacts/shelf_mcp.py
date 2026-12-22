import subprocess,os,tomllib,pathlib,json,sys
cfg=tomllib.loads((pathlib.Path.home()/'.codex/config.toml').read_text(encoding='utf-8-sig'))['mcp_servers']['meshy']
p=subprocess.Popen([cfg['command'],*cfg['args']],env={**os.environ,**cfg['env'],'npm_config_offline':'true'},stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,text=True,encoding="utf8")
def rpc(method,params,i=1):
 req=dict(jsonrpc="2.0",method=method,params=params)
 if i:req['id']=i
 p.stdin.write(json.dumps(req)+'\n');p.stdin.flush()
 if not i:return
 for l in p.stdout:
  try:d=json.loads(l)
  except:continue
  if d.get("id")==i:return d.get("result",d.get('error'))
 raise RuntimeError("MCP exited")
rpc('initialize',dict(protocolVersion='2024-11-05',capabilities={},clientInfo=dict(name='props',version='1')))
rpc('notifications/initialized',{},0)
def call(name,**args):
 return rpc('tools/call',dict(name=name,arguments=args),3)['content'][0]['text']
if __name__=='__main__':
 tools=rpc('tools/list',{},2)['tools']
 for t in tools:
  print(t['name'],json.dumps(t['inputSchema'])[:3200] if t['name'] in sys.argv else '')
  if 'balance' in t['name']:print(call(t['name'])[:220])
 p.terminate()
