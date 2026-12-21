import re
s=open("Assets/Scene/MultiScene1.unity",encoding="utf8").read()
d={i:b for i,b in re.findall(r"--- !u!\d+ &(\d+)(.*?)(?=--- !u!|\Z)",s,re.S)}
for i,b in d.items():
 if "m_LocalPosition:" not in b:continue
 g=d[re.search(r'm_GameObject: .fileID: (\d+)',b)[1]]
 n=re.search('m_Name: (.*)',g)[1]
 p,r,a=[re.search('m_Local'+k+': (.*)',b)[1] for k in ['Position','Rotation','Scale']]
 if re.search('Wall|Board|Route_|Pursuit|Gate|Barrier|Fence|Killer',n) or ('BoxCollider:' in ''.join(d.get(j,'')[:40] for j in re.findall('component: .fileID: (\\d+)',g)) and float(p.split('z: ')[1][:-1])>20):print(n,p,a if a!='{x: 1, y: 1, z: 1}' else '',r if r!='{x: 0, y: 0, z: 0, w: 1}' else '')
