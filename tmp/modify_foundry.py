from pathlib import Path
def edit(name,*pairs):
 p=Path('MultiEscape'+name+'.cs')
 s=p.read_text(encoding='utf-8')
 for a,b in pairs:
  assert a in s,a
  s=s.replace(a,b)
 p.write_text(s,encoding='utf-8')
edit('CampaignRules',('2.75 : phase < 5.5 ? 1.2 : phase < 7 ? 4.45 : 2.1','2.92 : phase < 5.5 ? 1.2 : phase < 7 ? 4.72 : 2.23'))
edit('Campaign',('dt*2.75f','dt*2.92f'),('d*3.85f','d*3.54f'),('.036f*motion*Mathf.Abs(Mathf.Sin(phase))','.022f*motion*(1+Mathf.Cos(2*phase))+.005f*breath'),('Mathf.Max(0,sign*Mathf.Cos(phase))*(42+12*rush)','Mathf.Pow(Mathf.Max(0,sign*Mathf.Cos(phase+.32f)),2)*(48+13*rush)+5'),('27*swing-5*motion','26*Mathf.Sin(phase-.21f)*motion-5*motion'),('AtVent(killer.position) ? .48f : 1','Mathf.Lerp(.48f,1,Mathf.SmoothStep(0,1,(Mathf.Max(Mathf.Abs(killer.position.x+16)-2.32f,Mathf.Abs(killer.position.z-24)-.85f))/.72f))'),('            Physics.SyncTransforms();\n        }\n\n        private void Awake()', '''            var pipe = Instantiate(Resources.Load<GameObject>("Foundry/Culvert"),bend,false);
            pipe.transform.position = new Vector3(-16,.56f,24);
            foreach(var part in pipe.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = part.name.StartsWith("Face") ? concrete :
                    part.name.StartsWith("Lip") ? paint : steel;
            // Flat walkway and capsule guides keep the camera inside the curved liner.
            foreach(int side in new[]{-1,1})
                Block(-16,.55f,24+side*.71f,4.46f,1.1f,.54f,steel).enabled=false;
            Physics.SyncTransforms();
        }

        private void Awake()'''),('void Block(float x','MeshRenderer Block(float x'),('if(mat) o.GetComponent<Renderer>().sharedMaterial=mat;', 'if(mat) o.GetComponent<Renderer>().sharedMaterial=mat;\n                return o.GetComponent<MeshRenderer>();'))
