from store_tasks import *
def log(*msg):
 with (root/'queue.log').open('a',encoding='utf8') as file:print(time.strftime('%H:%M:%S'),*msg,file=file)
for turn in range(100):
 active=0;complete=0;todo=[]
 for key in designs:
  if (root/(key+'.glb')).exists() and (root/(key+'.glb')).stat().st_size>50000:
   complete+=1;continue
  for stage in ['preview','paint']:
   rec=root/(key+'.'+stage)
   if not rec.exists():
    todo.append((key,stage));break
   tid=rec.read_text().strip()
   if not (root/(key+'.'+stage+'.ok')).exists():
    result=call('meshy_get_task_status',task_id=tid,task_type="text-to-3d",wait=False,response_format='json')
    status=re.search(r'"status"\s*:\s*"([^"]+)"',result)
    if not status:
     log(key,'bad status',result[:150]);active+=1;break
    log(key,stage,status[1])
    if status[1] in ('FAILED','CANCELED'):break
    if status[1]!='SUCCEEDED':
     active+=1;break
    (root/(key+'.'+stage+'.ok')).touch()
   if stage=='paint':
    result=call('meshy_download_model',task_id=tid,task_type="text-to-3d",format="glb",save_to=str(root/(key+'.glb')),include_textures=False)
    log(key,'download', (root/(key+'.glb')).exists(),result[:110])
 if complete==len(designs):break
 for key,stage in sorted(todo,key=lambda it:it[1]):
  if active>=6:break
  tid=submit(key,stage)
  log(key,stage,'submitted' if tid else 'error')
  if not tid:break
  active+=1
 if not active and not todo:break
 time.sleep(18)
log(call('meshy_check_balance'))
p.terminate()
