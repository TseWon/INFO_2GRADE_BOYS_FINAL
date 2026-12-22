from shelf_mcp import *
import re,time
root=pathlib.Path('artifacts/DepotProps').resolve()
root.mkdir(exist_ok=True)
designs={"CargoRack":"One wide freestanding warehouse pallet rack, 3 tiers densely packed with stacked brown taped cardboard cartons on wooden pallets. Perforated dark petrol blue uprights, worn safety orange horizontal steel beams, black and yellow foot guards. Rectangular proportions width 4m height 3.5m depth 1.4m. Front elevation open shelves. Flat base.","LiftTruck":"Compact old yellow warehouse electric counterbalance forklift truck with twin short forks resting low in front, black vertical mast, square overhead steel safety cage, black seat, four worn black tires. Flaked ochre enamel on rounded counterweight. Facing forward. No operator.","TimberFreight":"One large closed wooden freight shipping crate made of rough vertical pine slats with diagonal cross bracing on front and sides, heavy dark steel corner plates and rusty metal strapping, on short skid feet. Squat rectangular proportions.","PalletPile":"A stack of seven empty worn wooden warehouse Euro pallets with forklift openings, slightly misaligned but stable, chipped dirty faded timber slats with scattered flecks of old blue paint, dark nail heads. Compact cubic pile."}
def submit(key,stage):
 out=root/(key+'.'+stage)
 if out.exists():return out.read_text().strip()
 prompt=designs[key]
 if stage=='preview':
  res=call('meshy_text_to_3d',prompt=prompt+' Photorealistic hard surface industrial survival horror game prop. Single standalone object, believable manufacture, aged neglected underground research storage, subtle oxidation. No lettering, no environment, no people, no ground plane.',ai_model='meshy-7.1',geometry_resolution='2k',should_remesh=True,target_polycount=22000 if key in list(designs)[:4] or key in ['PumpManifold','SwitchRack'] else 12000,target_formats=['glb'],response_format='json')
 else:
  res=call('meshy_text_to_3d_refine',preview_task_id=(root/(key+'.preview')).read_text().strip(),texture_prompt=prompt+' Worn realistic PBR, abandoned underground industrial laboratory. Desaturated steel, fine rust blooms near fasteners, deeply ingrained soot, damp edge wear. No logos, no words, no lights.',enable_pbr=True,remove_lighting=True,texture_resolution='4k',target_formats=['glb'],response_format='json')
 ids=re.findall(r'[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}',res)
 print(key,stage,res[:330],flush=True)
 if ids:out.write_text(ids[0]);return ids[0]

