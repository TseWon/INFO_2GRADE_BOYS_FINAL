import bpy, numpy as np
s=bpy.context.scene
a=bpy.context.object
o=max((x for x in s.objects if x.type=='MESH'),key=lambda x:len(x.data.vertices))
e=np.empty(len(o.data.edges)*2,np.int32)
o.data.edges.foreach_get('vertices',e)
def lengths(m):
 v=np.empty(len(m.vertices)*3,np.float32)
 m.vertices.foreach_get('co',v)
 return np.linalg.norm(v.reshape(-1,3)[e[::2]]-v.reshape(-1,3)[e[1::2]],axis=1)
r=lengths(o.data)
for i in range(47,103,5):
 s.frame_set(i)
 d=lengths(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data)
 print(i, [tuple(round(c,2) for c in a.matrix_world@a.pose.bones[n+'Foot'].head) for n in ['Left','Right']],round(np.percentile(d/np.maximum(r,.00001),99.9),2))
