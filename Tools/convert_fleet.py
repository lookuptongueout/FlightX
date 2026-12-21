"""Convert independently licensed source aircraft meshes to the FlightX runtime format.
Only visual data is imported; no original game/simulator code or flight systems.
Binary mesh format: FLX7, float bounds+eyes+wheel contacts, textures, part records.
"""
import math,struct,re,json,gzip,io,sys
from pathlib import Path
from collections import defaultdict
import numpy as np
from PIL import Image
from ac3d import read
from fleet_config import CAT
from authored_rig import Rig, norm, prop, controls
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1];src=root/'Models';out=root/'Source/Assets/Fleet';out.mkdir(parents=True,exist_ok=True)
def putstr(f,s):
 b=s.encode();f.write(struct.pack('<I',len(b)));f.write(b)
def putv(f,a): f.write(np.array(a,'<f4').tobytes())
def glb_read(p):
 b=p.read_bytes();n=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+n]);data=b[28+n:];mats=[]
 for m in j['materials']:
  c=m.get('pbrMetallicRoughness',{}).get('baseColorFactor',[.65,.67,.70,1]);mats.append((*c[:3],1-c[3]))
 def acc(idx):
  a=j['accessors'][idx];v=j['bufferViews'][a['bufferView']];dt={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
  count={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
  return np.frombuffer(data,dtype=dt,count=a['count']*count,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,count)
 parts=[]
 for node in j['nodes']:
  if 'mesh' not in node:continue
  assert 'matrix' not in node and 'rotation' not in node and 'scale' not in node
  for pr in j['meshes'][node['mesh']]['primitives']:
   v=acc(pr['attributes']['POSITION'])+node.get('translation',[0,0,0]);v=v[:,[2,1,0]]*np.array([1,1,-1])
   ix=acc(pr['indices']).reshape(-1,3);uv=np.zeros((len(v),2))
   if 'TEXCOORD_0' in pr['attributes']:uv=acc(pr['attributes']['TEXCOORD_0'])
   parts.append(dict(name=node['name'],parents=(),vertices=v,loc=np.array(node.get('translation',[0,0,0]))[[2,1,0]]*np.array([1,1,-1]),tex='',faces=[(pr.get('material',0),q,uv[q],0x10) for q in ix]))
 return mats,parts
def convert_coords(v):return v[:,[2,1,0]]*np.array([-1,1,-1])
def role_for(name,parents):
 n=name.lower();p=' '.join(parents).lower()
 if re.search(r'propeller|^helice|^prop\d',n):return 5
 if re.search(r'glazing|canopy.*(?:glass|inside|outside)|cockpit.*glass|^glass$|windscreen.*glass|^vitres$|^front-glass$|^canopy$|^canopy\d.*glass|windshield',n):return 6
 if re.search(r'canopy.*frame|windscreen.*frame',n):return 7
 if re.search(r'flaperon|aileron|eleron|elevon',n):return 1
 if re.search(r'flap|^volet',n):return 10
 if re.search(r'^slat|leading.edge',n):return 2
 if re.search(r'spoiler|speedbrake',n):return 11
 if re.search(r'rudder|^direction$|fin_control|vstab_[lr]|^rudder',n):return 3
 if re.search(r'elevator|elevon|profondeur|tailplane_control|hstab_[lr]|stabilator|horizontal.*stab',n):return 4
 return 0
def skip(name,parents,key):
 n=name.lower();p=' '.join(parents).lower();s=n+' '+p
 if re.search(r'propblur|propdisc|propeller\.fast|^shadow|shadowplane|collision|bounding|dummy|^chock|trajectory|^glide|^flame|^afterburner|^smoke|^exhaust\.effect',n):return True
 if re.search(r'(^|[ /_-])(aim-\d|gbu-\d|mk-\d|missile|rocket|parachutist|parachute|bombs?|extloads|ext-tanks|pilot\.?)($|[ /_.-])',s):return True
 if 'f15d-canopy' in p:return True
 if re.search(r'bomb\d|bomb.*cone|^ab[_-]|^burner|exhaust.*flame|afterburn|contrail|light.*cone|^cone',n):return True
 if key=='tu160' and n.startswith('refil-extend'):return True
 if key=='b1' and re.match(r'(flap|slat)',n) and '_up' not in n:return True
 if re.search(r'ladder|boarding.step|^aircraft-ladder|ground.power|^gpu',n):return True
 if key=='b1' and n.startswith(('gear_cover.001','gear_cover_front.001','landing_spot')):return True
 if key=='c172' and ('propblur' in p or 'propeller.fast' in p):return True
 if key=='spitfire' and (n.startswith('chocks') or 'rain' in n or n=='propellerdisk'):return True
 if key=='f16' and ('afetrburner' in p or 'lights' in p):return True
 if ('light-on' in n or 'light-cone' in n or 'landing_cone' in n):return True
 return False
def iswheel(name):
 n=name.lower()
 return bool(re.search(r'wheel|tyre|tire|^roue',n)) and not re.search(r'well|door|strut|shaft|porte|trim|hold|axle|axel|link|torque|housing|gearbox|cylinder|disc|disk|cover|brace|detail|whell',n)
def isgear(name,parents,key):
 n=name.lower();p=' '.join(parents).lower()
 if key=='c172' or key=='c208':return False
 if key=='spitfire' and re.match(r'^(leg-|tyre|hub|rim|drum|centre-nut|wheel-nuts|strut)',n):return True
 if key in ('tu160','tu95','tu22','il76','il78','an12','c130j') and re.match(r'^axe[adg]\d',n):return True
 if key=='b1' and n.startswith('axle'):return True
 if re.search(r'gearwell|gear_bay|wheelwell|gearbox|gear_bay|housing|sponson|whell-details|nosewell',n):return False
 if key=='a10' and n.startswith('uc-'):return not any(x in n for x in ['housing','sponson','ecm','well','whell-details'])
 if key in ('c130j','an12','il76','il78','tu22','tu95','tu160') and re.match(r'^(roue|porteroue|articule|rotationh|temp(a|d|g)|porte[a][12]|jambe|verin)',n):return True
 if key=='f22' and any(x in p.split() for x in ('nwheel','lwheel','rwheel','gear-door1')):return True
 if 'landinggear' in p or any(x in p.split() for x in ['nosegear','lhgear','rhgear']):return True
 if key=='su57' and re.search('^(front|left|right)-(post|strut|tyre|wheel)',n):return True
 if key=='su57' and n.endswith('gear-box'):return False
 if key=='spitfire' and n=='gear':return True
 return iswheel(n) or bool(re.search(r'\bgear\b|geardoor|gear[_ -]|nosegear|gear\d|^strut|strut|gearcover|^gear_cover|^gear_door|gear-door',n))
def mesh_from_tri(v,mi=0,name='custom',role=0):
 v=np.asarray(v,float).reshape(-1,3);return dict(name=name,parents=(),vertices=v,loc=np.zeros(3),tex='',faces=[(mi,np.arange(i,i+3),np.zeros((3,2)),0x10) for i in range(0,len(v),3)],force_role=role)
def revolution(rings,n=64):
 # rings (radius, height y), output Unity geometry in x/y/z
 tri=[]
 for (r,y),(s,h) in zip(rings,rings[1:]):
  for i in range(n):
   a=i*math.tau/n;b=(i+1)*math.tau/n
   A=(r*math.cos(a),y,r*math.sin(a));B=(r*math.cos(b),y,r*math.sin(b));C=(s*math.cos(b),h,s*math.sin(b));D=(s*math.cos(a),h,s*math.sin(a))
   tri.extend([A,C,B,A,D,C])
 return np.array(tri)
def ufo():
 # Original ominous sci-fi saucer: graphite hull, beveled concentric armor,
 # segmented rim emitters, dark observation dome and underbody reactor.
 mats=[(.075,.085,.102,0),(.13,.15,.18,0),(.035,.045,.055,0),(.10,.15,.19,0),
       (.12,.80,.92,0),(.94,.16,.075,0),(.70,.84,.90,0),(.23,.25,.27,0)]
 p=[]
 def add(name,v,mat,role=0):
  p.append(mesh_from_tri(np.asarray(v)[:,[2,1,0]]*[-1,1,-1],mat,name,role))
 def ring(name,profile,mat,role=0):
  add(name,revolution(profile,128),mat,role)
 def segment(name,profile,angle,half,mat,role=0,steps=10):
  tris=[]
  for (r,y),(s,h) in zip(profile,profile[1:]):
   for k in range(steps):
    a=angle-half+2*half*k/steps;b=angle-half+2*half*(k+1)/steps
    A=(r*math.cos(a),y,r*math.sin(a));B=(r*math.cos(b),y,r*math.sin(b));C=(s*math.cos(b),h,s*math.sin(b));D=(s*math.cos(a),h,s*math.sin(a))
    tris.extend([A,C,B,A,D,C])
  add(name,tris,mat,role)
 ring('graphite shell',[(0,-.72),(1.25,-.80),(2.3,-.76),(3.4,-.56),(4.56,-.32),(5.33,-.13),(5.50,.03),(5.34,.20),(4.4,.41),(3.35,.63),(2.28,.87),(1.70,.96),(0,.96)],0)
 ring('upper observation dome',[(1.79,.89),(1.74,1.03),(1.52,1.28),(1.13,1.50),(.63,1.62),(0,1.66)],3)
 ring('crown gasket',[(1.78,.90),(1.83,.98),(1.73,1.03)],2)
 ring('recessed emitter trough',[(5.34,-.13),(5.42,-.08),(5.43,.05),(5.34,.11)],2)
 ring('lower armor collar',[(3.12,-.65),(3.20,-.67),(3.37,-.60),(3.36,-.55)],1)
 ring('central reactor housing',[(0,-1.18),(1.02,-1.18),(1.30,-1.01),(1.54,-.83),(1.38,-.74)],2)
 ring('reactor aperture',[(.16,-1.195),(.64,-1.19),(1.0,-1.16)],4,16)
 ring('reactor ring',[(1.22,-1.05),(1.32,-1.03),(1.37,-.99)],6,16)
 for i in range(32):
  a=i*math.tau/32
  segment('upper armor plates',[(2.4,.879),(3.29,.661),(4.32,.444),(5.18,.234)],a,math.tau/64*.91,1 if i%4 else 7)
  segment('lower armor plates',[(1.65,-.809),(2.62,-.735),(3.35,-.58),(4.57,-.335),(5.18,-.175)],a,math.tau/64*.90,1 if i%4 else 7)
  segment('rim light housing',[(5.30,-.143),(5.48,-.094),(5.48,.08),(5.29,.18)],a,.068,2)
  segment('edge emitters',[(5.485,-.060),(5.493,.038)],a,.050,4,16)
  if i%4==0:
   segment('warning lamps',[(4.51,.401),(4.44,.423)],a,.043,5,16)
  if i%2==0:
   segment('underbody emitters',[(2.40,-.784),(2.53,-.757),(2.65,-.735)],a,.068,6,16)
 return mats,p
def pick_source(key):
 k='il76' if key=='il78' else key
 d=src/k
 if key=='ufo':return d,None
 meta=json.loads((d/'source.json').read_text());p=d/meta['path']
 if key=='su57':p=d/'Models/T-50.ac';meta['path']='Models/T-50.ac';(d/'source.json').write_text(json.dumps(meta,indent=2))
 return d,p
def source_texture(d,path,name):
 if not name:return None
 p=path.parent/name if path else d/name
 if p.exists():return p
 found=list(d.rglob(Path(name).name))
 return found[0] if found else None
def add_blades(parts,mats,pivots,radius,count=6):
 mats.extend([(.08,.085,.09,0),(.80,.83,.82,0)])
 for i,pivotU in enumerate(pivots):
  # Pivots and blade data in source-space (AC axes, forward=-x).
  rows=[]
  for j in range(count):
   a=j*math.tau/count
   radial=np.array([0,math.cos(a),math.sin(a)])
   tang=np.array([0,math.sin(a),-math.cos(a)])
   rings=[]
   for frac in [.15,.22,.36,.54,.72,.88,.97,1.0]:
    width=radius*np.interp(frac,[.15,.35,.7,.95,1],[.07,.15,.13,.085,.008])
    twist=np.deg2rad(np.interp(frac,[.15,1],[52,13]))
    center=pivotU+radial*radius*frac+tang*radius*(.06*frac**3)
    chord=tang*np.cos(twist)+np.array([1,0,0])*np.sin(twist)
    normal=np.cross(radial,chord)
    rings.append([center+chord*width*np.cos(t)+normal*width*.18*np.sin(t) for t in np.linspace(0,math.tau,12,endpoint=False)])
   for r0,r1 in zip(rings,rings[1:]):
    for k in range(12):
     l=(k+1)%12;rows.extend([r0[k],r0[l],r1[k],r0[l],r1[l],r1[k]])
  q=mesh_from_tri(rows,len(mats)-2,'propeller_'+str(i),5);q['loc']=np.array(pivotU);q['prop_pivot']=convert_coords(np.array([pivotU]))[0];parts.append(q)

def pod_parts(parts,mats):
 # Original simple external visual refueling pods, adapted from the Il-76 airframe.
 # Cosmetic only; no aerial-refueling system.
 mi=len(mats);mats.append((.70,.71,.73,0))
 for side in (-1,1):
  pv=np.array([-1.8,-2.5,side*17.5]);tr=[]
  for (z,r),(zz,rr) in zip([(-2.1,0),(-1.7,.46),(1.7,.46),(2.1,.20)], [(-1.7,.46),(1.7,.46),(2.1,.20),(2.25,0)]):
   for j in range(32):
    a=j*math.tau/32;b=(j+1)*math.tau/32
    A=pv+[z,r*math.cos(a),r*math.sin(a)];B=pv+[z,r*math.cos(b),r*math.sin(b)];C=pv+[zz,rr*math.cos(b),rr*math.sin(b)];D=pv+[zz,rr*math.cos(a),rr*math.sin(a)]
    tr.extend([A,B,C,A,C,D])
  parts.append(mesh_from_tri(tr,mi,'Il-78 refueling pod'))
# Source-space measurements: nose contact, main left contact, radii.
# Each imported wheel assembly uses its own authored mesh, rather than a common generic model.
CONTACT={
'f15':((0,-1.69,3.28),(-1.60,-1.60,-2),.27,.44),
'a10':((.31,.05,-1.23),(-2.68,-.49,-6.43),.33,.50),
'f16':((0,-1.69,3.02),(-1.25,-1.51,-.56),.23,.30),
'f22':((0,-2.35,3.67),(-1.55,-2.23,-2.4),.29,.415),
'c130j':((0,-5.61,11.1),(-2.13,-5.49,1.655),.35,.465),
'kc135':((0,-2.67,15.44),(-3,-2.5,-1.825),.455,.56),
'b1':((0,-3.82,15.99),(-1.88,-3.75,-.655),.40,.535),
'b2':((0,-2.21,8.75),(-5.85,-2.05,-1.925),.285,.345),
'su27':((0,-1.8,-6.9),(-1.91,-1.8,-12.82),.32,.47),
'mig29':((0,-1.42,-6.31),(-1.61,-1.3,-9.85),.315,.44),
'su25':((0,.32,2.87),(-1.25,.45,-.63),.32,.45),
'su57':((0,-2.07,-6.98),(-2.27,-1.85,-13.26),.31,.565),
'an12':((0,-4.85,11.51),(-2.48,-4.63,1.94),.41,.51),
'il76':((0,-6.7,14.71),(-3.19,-6.69,1.925),.57,.67),
'il78':((0,-6.7,14.71),(-3.19,-6.69,1.925),.57,.67),
'tu160':((.09,.48,19.53),(-2.59,.47,-3.1),.53,.50),
'tu22':((0,-4.55,9.34),(-4.42,-4.43,-5.63),.505,.53),
'tu95':((0,-6.55,18.03),(-6.41,-6.44,4.15),.53,.77),
'c172':((0,-1.19,1.11),(-1.14,-1.16,-.53),.155,.19),
'c208':((0,-1.09,5.23),(-1.78,-1.07,1.25),.265,.315),
'spitfire':((0,-.52,-8.49),(-.87,-1.67,-2.19),.14,.31),
}
EYES={'f15':(0,1.52,4.8),'a10':(0,1.50,-3.1),'f16':(0,.93,4.15),'f22':(0,.98,5.0),
'mig29':(0,1.1,-4.8),'su27':(0,1.46,-5.0),'su57':(0,.43,-4.8),'c172':(-.27,.19,.16),
'c208':(-.42,.88,3.0),'spitfire':(0,.40,-3.87),'b1':(-.50,1.34,18.9),'il76':(-.68,-2.45,20.4),'il78':(-.68,-2.45,20.4),
'tu160':(-.60,5.78,21.9)}
# Missing/retracted assemblies use a fallback, not an additional duplicate set.
FALLBACK={'ufo'}
def gear_door(n,parents):
 return bool(re.search(r'gear.?door|wheel.?door|^porte[adg]|nose.?door|door.*gear|gear.*cover',n,re.I))
def convert(cfg):
 ident,key,name,group,dim,*_=cfg
 if ident==0:return None
 d,p=pick_source(key)
 mats,parts=(ufo() if key=='ufo' else glb_read(p) if p.suffix=='.glb' else read(p))
 rig=Rig(d,key)
 if key=='su27' and (p.parent/'Gear.ac').exists():
  mm,pp=read(p.parent/'Gear.ac');off=len(mats);mats.extend(mm)
  for q in pp:q['faces']=[(mi+off,ix,uv,flag) for mi,ix,uv,flag in q['faces']]
  parts.extend(pp)
 if key=='c130j':
  add_blades(parts,mats,[np.array([-6.15,-1.91,s*x]) for s in [-1,1] for x in [4.9,9.8]],1.95)
 if key=='il78':pod_parts(parts,mats)
 if key=='su57':
  # Use the textured T-50 airframe and the matching separate authored undercarriage.
  mm,pp=read(p.parent/'Gear.ac');off=len(mats);mats.extend(mm)
  for q in pp:q['faces']=[(mi+off,ix,uv,flag) for mi,ix,uv,flag in q['faces']]
  parts.extend(pp)
  mm,pp=read(p.parent/'Engine.ac');off=len(mats);mats.extend(mm)
  for x in [-1.39,1.39]:
   for qq in pp:
    if qq['name']=='heat':continue
    q=dict(qq);q['name']='nozzle-'+str(x)+'-'+q['name'];q['vertices']=q['vertices']+np.array([19.3,-.26,-x]);q['faces']=[(mi+off,ix,uv,flag) for mi,ix,uv,flag in q['faces']];parts.append(q)

 if key=='c208':
  for extra in ('wheels.ac','Interior/interior.ac'):
   mm,pp=read(p.parent/extra);off=len(mats);mats.extend(mm)
   for q in pp:
    q['faces']=[(mi+off,ix,uv,flag) for mi,ix,uv,flag in q['faces']]
    if extra=='wheels.ac':q['fixed_gear']=True
   parts.extend(pp)
 if key=='spitfire':
  # One common center for all three blade meshes, not a blade rotating around its own centroid.
  for q in parts:
   if q['name']=='Propeller1':q['prop_pivot']=np.array([0.,0.,-.41])

 # Trim impossible airport/environment helpers, preserve all aircraft outer shapes.
 filtered=[];wheels=[];gearparts=[]
 for q in parts:
  v=convert_coords(q['vertices']);n=q['name'];par=q['parents']
  if iswheel(n) and np.max(np.ptp(v,axis=0))<4.5:wheels.append((v.min(0),v.max(0)))
  if re.search(r'(^|[/\\])(?:transparent|flare|halo|glow|lightcone)\.(png|rgb|jpg|dds)$',q['tex'],re.I):continue
  if key=='b2' and (n.startswith('la_light') or n.startswith('cockpit_ladder')):continue
  if skip(n,par,key) or np.max(np.ptp(v,axis=0))>max(90,dim*3.5) or np.max(np.abs(v))>max(80,dim*4):continue
  # Explicit source-authored gear motion takes precedence over heuristic names.
  g=rig.gear(q) if not cfg[11] else []
  b=rig.bomb(q)
  if key=='b1' and re.match(r'^bay_(aft|fwd|intmd)\.00[12]',n):b=[row for row in rig.get(q) if any('doors/bay_' in (x.text or '') for x in row[0].findall('property'))]
  if key=='kc135' and ('boom' in n.lower() or any('boom'==x.lower() for x in par)):
   # Source boom is linked to gear for a demonstration. Keep its retracted rest pose.
   if g:
    choices=[]
    for t in (0,1):
     pose=rig.pose(g,t,np.zeros(3),1);choices.append(v@pose[:3,:3].T+pose[:3,3])
    v=max(choices,key=lambda x:x[:,1].mean())
   g=[]
  if b and key in ('b1','b2','tu160','tu22','tu95'):
   filtered.append((dict(q,track_rows=b,track_type=2),v,12));continue
  if key=='b2' and n.startswith('inlet_r_out'):g=[]
  if key=='f15' and n=='Hook':g=[]
  door=gear_door(n,par) or bool(re.search(r'main.*door|ngdoor|mgdoor|doorouter|doorinner|^uc-nfd|^door-os|^door-is|^porte[bdg]|^wheel-blister',n,re.I)) or bool(re.search(r'(gear.*door|door.*gear|^porte[adg]|^porte[adg]\d|^gear_cover|^gearcover|^uc.*door)',n,re.I))
  if (g or isgear(n,par,key) or door) and not cfg[11] and not (key=='kc135' and 'boom' in (n+' '+' '.join(par)).lower()):
   if key not in FALLBACK:
    role=9 if door else 8
    gearparts.append((dict(q,track_rows=g,track_type=1 if g else 0),v,role))
   continue
  if key in ['f15','f16','f22','su25','su27','su57','mig29','a10'] and re.search(r'^aim|^bomb|^gbu|^mk-\d|^weapon',n,re.I):continue
  role=q.get('force_role',role_for(n,par))
  # Never move a full wing primary mesh as an aileron or flap. Whole-tail stabilators may legitimately move.
  if role in (1,2,10,11) and (re.match(r'^wing([_. -](left|right|l|r))?$',n,re.I) or np.ptp(v[:,0])>dim*.78 and role==1):role=0
  if key in ('il76','il78') and role==5:role=0
  if key=='f16' and 'horizontal' in n.lower():role=4
  if key=='f16' and 'horizontail' in n.lower():role=4
  if key=='su57' and 'vertical-stabilizer' in n:role=3
  if key=='su57' and 'horizontal-stabilizer' in n:role=4
  if key=='su57' and 'slat' in n:role=2
  if key=='mig29':
   role={'Cube.001':4,'Cube.004':4,'Cube.003':1,'Cube.008':1,'Cube.006':3,'Cube.010':3,'Cube.013':6}.get(n,role)
  if key=='spitfire' and n.startswith('Canopy-'):role=6
  if key=='su27' and n in ('Canopy_Front','Canopy_Rear'):role=7
  if key in ('c172','c208') and 'trim' in n.lower():role=0
  if key=='c208' and n.lower().startswith('vitres'):role=6
  if key=='c172' and re.search(r'window|windshield|windscreen|^glas',n,re.I):role=6
  if key=='tu160' and n in ('Mesh.009','Mesh.010'):role=4
  if key=='tu160' and n=='Mesh.011':role=3
  role,pv,ax,groupname=rig.control(q,v,role)
  if key=='b1' and n.startswith(('flap','slat')) and '_up' in n:
   # Stowed skin variant; hinge matches the authored flap/slat motion.
   if pv is None:
    alt=dict(q,name=n.replace('_up',''));role,pv,ax,groupname=rig.control(alt,v,role)
  if key=='f15' and re.search(r'speedbrake',n,re.I):role=0
  if key=='su27' and n.startswith('Speedbrake'):role=0
  if key=='su27' and n.startswith('HULL_Speedbrake'):role=0
  if key=='b1' and n.startswith('rudder'):
   role,pv,ax,groupname=3,np.array([0,5.62,-16.98]),np.array([0,2.2,-1])/np.sqrt(5.84),'b1_rudder'
  if role in (1,2,4,10,11,13,14,15) and np.ptp(v[:,0])>dim*.9:role=0
  q=dict(q,rig_pivot=pv,rig_axis=ax,rig_group=groupname)
  sweep=[row for row in rig.get(q) if 'rotors/main/blade' in prop(row[0]) or 'wing-sweep' in prop(row[0]) or key=='tu160' and 'float[14]' in prop(row[0])]
  if key in ('b1','tu160','tu22') and sweep and role!=12:q.update(track_rows=sweep,track_type=3)
  filtered.append((q,v,role))
 if not filtered: raise ValueError(key+' empty')
 allv=np.concatenate([v for q,v,r in filtered]);lo=allv.min(0);hi=allv.max(0)
 siz=hi-lo;scale=dim/max(siz[0],siz[2]);origin=(lo+hi)*.5;origin[1]-=siz[1]*.10
 # nose location may be off center for some unusual old assets; all model noses along +Z
 bounds=np.array([(lo-origin)*scale,(hi-origin)*scale]);bmin,bmax=bounds;size=bmax-bmin
 # Contact plane follows source tire bottoms. Use source-space measurements and normalize once.
 baseY=bmin[1]-max(.26,size[2]*.034)
 wheelr=np.clip(size[2]*.027,.14,.65);nr=wheelr*.70
 nose=np.array([0,baseY+nr,size[2]*.26]);ml=np.array([-size[0]*.15,baseY+wheelr,-size[2]*.12]);mr=ml*np.array([-1,1,1])
 rawcontacts=None
 if key in CONTACT:
  n,l,nr0,r0=CONTACT[key];n=np.array(n);l=np.array(l);r=l*[-1,1,1]
  rawcontacts=np.array([n,l,r]);nr=nr0*scale;wheelr=r0*scale
  nose,ml,mr=(rawcontacts-origin)*scale
  baseY=min(nose[1]-nr,ml[1]-wheelr,mr[1]-wheelr,bmin[1]-.10)
 elif wheels:
  good=[((a+b)*.5-origin)*scale for a,b in wheels]
  center=[x for x in good if abs(x[0])<max(.55,size[0]*.07)]
  sides=[x for x in good if abs(x[0])>=max(.55,size[0]*.07)]
  if center:nose=min(center,key=lambda x:x[2]) if key=='spitfire' else max(center,key=lambda x:x[2])
  if sides:
   sx=np.clip(np.median([abs(x[0]) for x in sides]),size[0]*.07,size[0]*.38)
   sz=np.median([x[2] for x in sides]);ml=np.array([-sx,baseY+wheelr,sz]);mr=ml*[-1,1,1]
  if key=='spitfire' and nose[2]>=ml[2]-.3:nose[2]=-size[2]*.41
  if key!='spitfire' and nose[2]<=ml[2]+.3:nose[2]=size[2]*.28
 if key in ('c172','c208') and rawcontacts is not None:baseY=min((rawcontacts[0][1]-origin[1])*scale-nr,(rawcontacts[1][1]-origin[1])*scale-wheelr,bmin[1])
 if key=='ufo':baseY=bmin[1]-.23;nose[2]=size[2]*.31;ml[0]=-size[0]*.28;mr[0]=size[0]*.28;ml[2]=mr[2]=-size[2]*.20
 groundPitch=0.
 if key=='spitfire':
  groundPitch=math.degrees(math.atan2((nose[1]-nr)-(ml[1]-wheelr),ml[2]-nose[2]))
 else:
  nose[1]=baseY+nr;ml[1]=mr[1]=baseY+wheelr
 contacts=np.array([nose,ml,mr])
 radii=[nr,wheelr,wheelr]
 # A static load bias toward the mains prevents unstable tail sitting.
 cg=np.array([0,baseY+max(.65,size[1]*.30),ml[2]+(nose[2]-ml[2])*.24])
 # No vertical translation of imported geometry relative to the fuselage.
 # Derive contact geometry from actual deployed tire geometry, including the source rig.
 gearunits=set();gearpoints=defaultdict(list);posedwheels=defaultdict(list)
 for q,v,role in gearparts:
  cv=(v-origin)*scale;center=(cv.min(0)+cv.max(0))*.5
  rows=q.get('track_rows',[])
  pose=rig.pose(rows,1,origin,scale) if rows else np.eye(4)
  cv=cv@pose[:3,:3].T+pose[:3,3]
  cen=(cv.min(0)+cv.max(0))*.5
  if role==8:
   u=int(np.argmin(np.linalg.norm((contacts-cen)*[1.,.12,1.],axis=1)))
   q=dict(q,gear_unit=u);gearunits.add(u);gearpoints[u].append(cv)
   if iswheel(q['name']) and np.ptp(cv[:,1])>.09 and np.ptp(cv[:,1])<max(2,dim*.12):posedwheels[u].append(cv)
  filtered.append((q,v,role))
 # Parts without their own source entry must follow the same assembly rather than
 # rotate about a separate guessed pivot. Choose the nearest authored rigid gear
 # track in the same unit and express it relative to the deployed mesh.
 candidates=defaultdict(list)
 for q,v,r in filtered:
  if r==8 and q.get('track_rows'):
   candidates[q['gear_unit']].append(((v.min(0)+v.max(0))*.5,q['track_rows']))
 for q,v,r in filtered:
  if r==8 and not q.get('track_rows') and candidates[q['gear_unit']]:
   center=(v.min(0)+v.max(0))*.5
   q['follow_rows']=min(candidates[q['gear_unit']],key=lambda x:np.linalg.norm(x[0]-center))[1]
   q['track_type']=1
 # Contact centers of each actual bogie, not nominal points from a different scale.
 for u,ws in posedwheels.items():
  if not ws:continue
  vv=np.concatenate(ws);lo2=vv.min(0);hi2=vv.max(0);cent=(lo2+hi2)*.5
  rad=float(np.median([np.ptp(w[:,1])*.5 for w in ws]))
  if rad<.07:continue
  contacts[u]=[cent[0],lo2[1]+rad,cent[2]];radii[u]=rad
 if key=='tu95':
  # Bogie meshes include wheel groups in multiple positions. Keep paired main
  # contact points symmetric with the measured source layout.
  _,left,_,r0=CONTACT[key];left=(np.array(left)-origin)*scale
  for u in (1,2):contacts[u]=left*np.array([1 if u==1 else -1,1,1]);radii[u]=r0*scale
 if key!='spitfire':
  floor=min(contacts[i][1]-radii[i] for i in range(3))
  # Small suspension/load differences are resolved by the wheel contact solver; use common
  # contact plane for stable spawn, without distorting a strut or its attachment.
  for i in range(3):contacts[i][1]=floor+radii[i]
  baseY=floor
 nose,ml,mr=contacts;nr,wheelr=radii[:2]
 if key!='ufo':
  cg=np.array([0,baseY+max(.65,size[1]*.30),ml[2]+(nose[2]-ml[2])*.24])
 # Aircraft geometry remains in one coordinate frame after conversion.
 # Eye points: actual source canopy bounds for jets; nose/over-nose view for closed transport hulls.
 canopy=[(v-origin)*scale for q,v,r in filtered if r==6 and len(v)>10]
 fighter=cfg[3] in ['USA','Russia / USSR'] and cfg[-1]
 eye=np.array([0,bmax[1]*.78,bmax[2]*.72])
 if canopy and fighter:
  cv=np.concatenate(canopy);eye=np.array([0,np.quantile(cv[:,1],.62),np.quantile(cv[:,2],.63)])
 elif key in ('spitfire','c172','c208') and canopy:
  cv=np.concatenate(canopy);eye=np.array([0,np.quantile(cv[:,1],.68),np.quantile(cv[:,2],.75)])
 else:
  eye=np.array([0,max(bmax[1]*.63, size[1]*.16),bmax[2]*.93])
 if key in EYES:eye=(np.array(EYES[key])-origin)*scale
 if key=='ufo':eye=np.array([0,bmax[1]*.7,bmax[2]*.63])
 # Source window geometry is more accurate than a tail-height-derived point.
 if key not in EYES and not canopy and key!='ufo':
  windows=[(v-origin)*scale for q,v,r in filtered if re.search(r'vitre|windshield|windscreen|front.?glass|cockpit.?window',q['name'],re.I)]
  if windows:
   w=np.concatenate(windows);eye=np.array([0,np.quantile(w[:,1],.65),np.quantile(w[:,2],.50)])
  else:
   # An exterior nose-view is explicitly not a modeled cockpit.
   front=allv[allv[:,2]>lo[2]+siz[2]*.80]
   eye=np.array([0,(np.quantile(front[:,1],.80)-origin[1])*scale+.10,bmax[2]*.88])
 # Measured nozzle centers: only use identifiable rear exhaust geometry, no arbitrary tail-center plume.
 nozzles=[]
 # Measurements from named source exhaust meshes; positions are rear opening, not engine center.
 nozzle_spec={
  'f15':[(-.71,.07,-7.46,.62),(.71,.07,-7.46,.62)],
  'a10':[(-1.46,1.12,-12.94,.36),(1.47,1.12,-12.94,.36)],
  'f16':[(0,0,-5.29,.41)],
  'f22':[(-.64,-.84,-7.39,.39),(.64,-.84,-7.39,.39)],
  'su27':[(-1.18,-.19,-18.84,.51),(1.18,-.19,-18.84,.51)],
  'su25':[(-.84,1.34,-4.03,.20),(.84,1.34,-4.03,.20)],
  'su57':[(-1.39,-.26,-20.06,.44),(1.39,-.26,-20.06,.44)],
  'b1':[(-4.28,-1.72,-8.05,.50),(-3.02,-1.72,-8.05,.50),(3.02,-1.72,-8.05,.50),(4.28,-1.72,-8.05,.50)],
  'il76':[(-10.75,-3.41,3.65,.67),(-6.4,-3.15,5.7,.67),(6.4,-3.15,5.7,.67),(10.75,-3.41,3.65,.67)],
  'il78':[(-10.75,-3.41,3.65,.67),(-6.4,-3.15,5.7,.67),(6.4,-3.15,5.7,.67),(10.75,-3.41,3.65,.67)],
  'mig29':[(-.96,-.10,-14.72,.43),(.96,-.10,-14.72,.43)],
  'tu22':[(-.86,.05,-18.15,.55),(.86,.05,-18.15,.55)],
  'kc135':[(-14.17,-1.06,-5.54,.45),(-8.85,-1.54,-1.07,.45),(8.86,-1.54,-1.07,.45),(14.14,-1.06,-5.54,.45)],
 }
 for x,y,z,r in nozzle_spec.get(key,[]):nozzles.append(((np.array([x,y,z])-origin)*scale,r*scale))
 for q,v,r in filtered:
  n=q['name'].lower()
  if re.search(r'^eng_.*_ex[.]|^turbine_\d',n) and key=='tu160':
   vv=(v-origin)*scale;cen=(vv.min(0)+vv.max(0))*.5;rad=max(.1,np.ptp(vv[:,0])*.47)
   if not any(np.linalg.norm(cen-c)<rad for c,_ in nozzles):nozzles.append((cen,rad))

 # Material+texture grouped static and individually named animated parts.
 textures=[];texids={}
 def texid(n):
  f=source_texture(d,p,n)
  if f is None:return -1
  s=str(f)
  if s in texids:return texids[s]
  try:
   im=Image.open(f).convert('RGB');im.thumbnail((2048,2048),Image.Resampling.LANCZOS)
   b=io.BytesIO();im.save(b,'JPEG',quality=92,optimize=True);texids[s]=len(textures);textures.append((f.name,b.getvalue()));return texids[s]
  except Exception as e:print(key,'texture decode',f.name,str(e)[:80]);return -1
 groups=defaultdict(list);pivots={};motions={};seen=set()
 # Shared fallback hinges for all material fragments of each physical part.
 bundles=defaultdict(list)
 for q,raw,role in filtered:
  if role in (1,2,3,4,10,11,13,14,15):
   bundles[(role,norm(q['name']))].append(raw)
 shared={k:np.concatenate(v) for k,v in bundles.items()}
 def fallback_hinge(v,role):
  cen=(v.min(0)+v.max(0))*.5
  # Fit the leading attachment edge across the full span, not individual material islands.
  dim=1 if role==3 else 0
  pts=[]
  for lo0,hi0 in zip(np.linspace(v[:,dim].min(),v[:,dim].max(),7)[:-1],np.linspace(v[:,dim].min(),v[:,dim].max(),7)[1:]):
   a=v[(v[:,dim]>=lo0-1e-5)&(v[:,dim]<=hi0+1e-5)]
   if len(a):pts.append(a[np.argmax(a[:,2])])
  if len(pts)>=2:
   a=np.array(pts);pv=a.mean(0);_,_,vs=np.linalg.svd(a-pv,full_matrices=False);ax=vs[0]
   if abs(ax[dim])>.4:
    if ax[dim]<0:ax=-ax
    return pv,ax
  axis=np.zeros(3);axis[dim]=1;cen[2]=v[:,2].max();return cen,axis
 matched=0;fallback=0;tracks=defaultdict(int)
 for q,raw,role in filtered:
  v=(raw-origin)*scale;n=q['name'];tid=texid(q['tex'])
  # No whole-wing animation. Split left/right paired control surfaces (GLB includes both).
  if role==1 and np.ptp(v[:,0])>size[0]*.75 and not re.search('control|flap|aileron',n,re.I):role=0
  center=(v.min(0)+v.max(0))*.5
  axis=np.array([1.,0.,0.]);pivot=center.copy()
  motion_type=q.get('track_type',0); rows=q.get('track_rows',[])
  motion=rig.samples(rows,origin,scale) if rows else None
  if q.get('follow_rows'):
   rows=q['follow_rows'];end=np.linalg.inv(rig.pose(rows,1,origin,scale))
   motion=np.asarray([np.r_[m[:3,3],Rotation.from_matrix(m[:3,:3]).as_quat()] for m in (rig.pose(rows,t,origin,scale)@end for t in np.linspace(0,1,25))],dtype='<f4')
  if role in (1,2,3,4,10,11,13,14,15):
   if q.get('rig_pivot') is not None:
    pivot=(q['rig_pivot']-origin)*scale;axis=q['rig_axis'];matched+=1
   else:
    pv,axis=fallback_hinge(shared[(role,norm(n))],role);pivot=(pv-origin)*scale;fallback+=1
  elif role==5:
   sp=[row for row in rig.get(q) if row[0].findtext('type')=='spin']
   axis=np.array([0.,0.,1.]);pivot=(q["prop_pivot"]-origin)*scale if "prop_pivot" in q else (sp[0][2]-origin)*scale if sp else center
  elif role==8:
   u=q['gear_unit'];points=np.concatenate(gearpoints[u]);top=points[points[:,1]>=np.quantile(points[:,1],.94)]
   pivot=np.median(top,axis=0);axis=np.array([1.,0.,0.]) if u==0 else np.array([0.,0.,1. if u==1 else -1.])
   if motion is None and not cfg[11]:
    motion_type=1
    # Complete missing rig as one coherent assembly, open doors then fold.
    motion=[]
    for t in np.linspace(0,1,25):
     f=1-np.clip((t-.27)/.73,0,1);f=f*f*(3-2*f)
     mat=Rotation.from_rotvec(np.deg2rad(90*f)*axis).as_matrix()
     motion.append(np.r_[pivot-mat@pivot,Rotation.from_matrix(mat).as_quat()])
    motion=np.asarray(motion,dtype='<f4')
  elif role==9:
   side=-1 if center[0]<0 else 1;pivot[0]=v.min(0)[0] if side<0 else v.max(0)[0];axis=np.array([0.,0.,side])
  else:pivot=np.zeros(3)
  if motion is not None:
   tracks[motion_type]+=1
   if motion_type in (1,2):pivot=np.zeros(3)
  # Triangulate source polygons, preserve UVs. Use smoothed source-vertex normals
  # within independently authored objects, not across different aircraft pieces.
  ts=[];miarr=[];uvs=[]
  for mi,ix,uv,flag in q['faces']:
   if len(ix)<3:continue
   for j in range(1,len(ix)-1):ts.append([ix[0],ix[j+1],ix[j]]);miarr.append(mi);uvs.append([uv[0],uv[j+1],uv[j]])
  if not ts:continue
  ix=np.array(ts,int);tri=v[ix];uvs=np.array(uvs)
  nn=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);mag=np.linalg.norm(nn,axis=1);keep=mag>1e-10
  if not keep.any():continue
  ix=ix[keep];tri=tri[keep];uvs=uvs[keep];miarr=np.asarray(miarr)[keep];nn=nn[keep];vn=np.zeros_like(v)
  for i in range(3):np.add.at(vn,ix[:,i],nn)
  vn/=np.maximum(np.linalg.norm(vn,axis=1)[:,None],1e-9)
  normals=vn[ix].copy();bad=np.linalg.norm(normals,axis=2)<.5;face=nn/np.linalg.norm(nn,axis=1)[:,None];normals=np.where(bad[:,:,None],face[:,None,:],normals)
  arr=np.concatenate([tri,normals,uvs],axis=2).astype('<f4')
  for mi in set(miarr):
   sub=arr[miarr==mi];c=mats[mi] if mi<len(mats) else (.65,.66,.68,0)
   tint=tuple(c[:3])
   if role==6:tint=(.08,.13,.17);tex=-1
   elif key=='b2' and tid<0 and role not in (8,9):tint=(.16,.17,.18);tex=-1
   elif tid>=0:tex=tid;tint=tuple(max(.45,min(1,k)) for k in tint)
   else:tex=-1;tint=tuple(max(.035,min(1,k)) for k in tint)
   side=q.get('gear_unit',-1 if center[0]<0 else 1) if role==8 else -1 if center[0]<0 else 1
   tag=n if role in (1,2,3,4,5,8,9,10,11,12,13,14,15) or motion_type else 'canopy' if role==6 else 'frame' if role==7 else 'ufo emissive' if role==16 else 'airframe'
   if role in (1,2,3,4,5,8,9,10,11,12,13,14,15) or motion_type:tag+=f'_{round(float(center[0]),2)}_{round(float(center[2]),2)}'
   k=(tag,role,side if role in (1,2,3,4,5,8,9,10,11,12,13,14,15) or motion_type else 0,tex,tuple(round(t,3) for t in tint))
   fp=(k,sub.shape,hash(sub.tobytes()))
   if fp in seen:continue
   seen.add(fp);groups[k].append(sub);pivots[k]=(pivot,axis);motions[k]=(motion_type,motion)
 # include original fixed gear, no generic visuals except for UFO or missing wheels; retractable use generic hinged visual gear
 records=[]
 for k,arrs in groups.items():
  a=np.concatenate(arrs);pv,axis=pivots[k]
  for i in range(0,len(a),19000):
   records.append((k,a[i:i+19000],pv,axis))
 data=io.BytesIO();data.write(b'FLX7');putv(data,bounds.reshape(-1));putv(data,eye)
 for w,r in list(zip(contacts,radii)):putv(data,w);putv(data,[r])
 putv(data,cg);putv(data,[groundPitch]);data.write(struct.pack('<I',len(nozzles)))
 for n,r in nozzles:putv(data,n);putv(data,[r])
 data.write(struct.pack('<I',len(textures)))
 for n,b in textures:putstr(data,n);data.write(struct.pack('<I',len(b)));data.write(b)
 data.write(struct.pack('<I',len(records)))
 num=0
 for (tag,role,side,tex,col),a,pv,ax in records:
  putstr(data,tag);data.write(struct.pack('<3i',role,side,tex));putv(data,col);putv(data,pv);putv(data,ax)
  mt,motion=motions[(tag,role,side,tex,col)];data.write(struct.pack("<i",mt if motion is not None else 0))
  if motion is not None:putv(data,motion)
  a=a.copy();a[:,:,:3]-=pv;data.write(struct.pack('<I',len(a)*3));data.write(a.tobytes());num+=len(a)
 asset=out/(key+'.flx');asset.write_bytes(gzip.compress(data.getvalue(),compresslevel=5))
 return dict(id=ident,key=key,name=name,triangles=num,parts=len(records),textures=len(textures),bounds=bounds.round(3).tolist(),eye=eye.round(3).tolist(),wheelCenters=[w.round(3).tolist() for w in (nose,ml,mr)],radii=radii,groundPitch=groundPitch,cg=cg.round(3).tolist(),gearUnits=sorted(gearunits),roles={str(r):sum(k[1]==r for k,*_ in records) for r in range(17)},nozzles=[(x.round(3).tolist(),float(r)) for x,r in nozzles],scale=float(scale),compressed=asset.stat().st_size,authoredControlParts=matched,fallbackControlParts=fallback,tracks=dict(tracks),rigSources=rig.sources)
if __name__=='__main__':
 report=[]
 for cfg in CAT[1:]:
  if len(sys.argv)>1 and cfg[1] not in sys.argv[1:]:continue
  try:
   r=convert(cfg);report.append(r);print(r['key'],r['triangles'],'tris',r['parts'],'parts',r['textures'],'textures',r['compressed'],'bytes',flush=True)
  except Exception:
   import traceback;traceback.print_exc()
 (root/'FleetGeometry.json').write_text(json.dumps(report,indent=2))
