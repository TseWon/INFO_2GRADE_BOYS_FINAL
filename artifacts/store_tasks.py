from shelf_mcp import *
import re,time
root=pathlib.Path('artifacts/StoreProps').resolve()
root.mkdir(exist_ok=True)
designs={"PalletWrap":"A tall rectangular pallet of assorted equipment cartons strapped to a wooden skid, loosely shrouded in heavy wrinkled ripped dark olive waterproof tarpaulin, two vertical ratchet straps and buckles, lower corners exposed. Width to height 3:4.","FilterSkid":"Tall bulky industrial HEPA air scrubber unit on steel skid, rectangular sealed housing, large recessed circular fan behind fine steel grille, twin pleated filters and pressure dial, chunky corner guards. height twice width.","DrumCradle":"Compact shipping pallet with four tall capped rusty chemical drums, braced with two horizontal metal bands, peeling ochre paint and one dark grey lid.","WireCart":"Tall enclosed rolling steel laundry cage with open square mesh sides packed tightly with dirty folded canvas sacks and fabric rolls, orange handles, four small castors.","ToolChest":"Wide heavy rugged olive grey transit case, reinforced metal corners, recessed folding handles, dark rubber seals, silver latches, recessed ribbed lid. Width twice height.","ArchiveStack":"Uneven compact stack of five worn brown cardboard archive boxes with cutout handles, peeling paper tape, one torn corner, damp stains, old paper folders poking out.","PumpManifold":"Wall mounted heavy industrial pipe valve manifold segment. Three large red hand wheels, elbow pipe bends, bolted flanges, brass gauge faces on a dark rectangular backing plate. Front-facing. Wide and shallow.","CableDrum":"A single large wooden industrial cable reel standing upright on one round end, tightly wound black ribbed power cable around core, corroded bolts and cracked wood grain.","CanvasBundle":"Horizontal sagging pile of four weathered khaki canvas sandbags tied at ends, frayed seams, dark damp patches. Compact rectangular silhouette.","PartsBin":"Single low blue-grey steel open-front parts bin packed with greasy steel pipe fittings, shiny pipe flanges and old brass valves. Wider than tall.","SwitchRack":"Tall freestanding electrical distribution cabinet, heavy black braided cable loops, analog meters, Bakelite rotary controls, rows of ceramic fuses, aged ivory panels on grey steel frame. Closed side panels.","SpillKit":"Squat rectangular metal spill containment tray holding three mismatched old dented red and tan steel jerry cans with large handles and metal screw caps, oil streaks."}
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
if __name__=='__main__':
 submit('PalletWrap','preview')
 p.terminate()
