"""Import only the geometry, pivot and interpolation metadata of licensed AC3D assets.
No source aircraft scripts, systems or flight dynamics are executed."""
import re, xml.etree.ElementTree as E
import numpy as np
from scipy.spatial.transform import Rotation
from pathlib import Path

MAIN={'a10':'A-10-model.xml','an12':'AN-12BK.xml','b1':'B-1B.xml','b2':'b2-spirit.xml','c130j':'main.xml','c172':'c172p.xml','c208':'main.xml','f15':'f15c.xml','f16':'F-16.xml','f22':'F-22-Raptor-yasim.xml','il76':'il76.xml','il78':'il76.xml','kc135':'KC135.xml','mig29':'Mig-29.xml','spitfire':'spitfireV_model.xml','su25':'Su-25.xml','su27':'Su-27-Model-Common.xml','su57':'T-50-model.xml','tu160':'Tu-160-Blackjack.xml','tu22':'tu22.xml','tu95':'Tu-95MR.xml'}
def v(x):return np.array([x[1],x[2],-x[0]],float)
def num(n,tag,default=0.):
 try:return float(n.findtext(tag,default))
 except:return default
def parse_axis(a):
 ax=a.find('axis');c=a.find('center')
 if ax is None:return None,None
 if ax.find('x1-m') is not None:
  p=v([num(ax,k+'1-m') for k in 'xyz']);d=v([num(ax,k+'2-m') for k in 'xyz'])-p
 else:
  p=v([num(c,k+'-m') for k in 'xyz']) if c is not None else np.zeros(3)
  d=v([num(ax,k) for k in 'xyz'])
 if np.linalg.norm(d)<1e-6:return None,None
 return p,d/np.linalg.norm(d)
def val(a,t):
 interp=a.find('interpolation')
 if interp is not None:
  pts=sorted([(num(e,'ind'),num(e,'dep')) for e in interp.findall('entry')])
  if pts:return float(np.interp(t,[i for i,j in pts],[j for i,j in pts]))
 typ=a.findtext('type')
 suf='-deg' if typ=='rotate' else '-m'
 value=t*num(a,'factor',1)+num(a,'offset'+suf,num(a,'offset',0))
 return np.clip(value,num(a,'min'+suf,-1e5),num(a,'max'+suf,1e5))
def norm(n):return re.sub(r'_\d+$','',n).lower().strip()
def matches(q,names):
 return any(norm(x) in names for x in (q['name'],*q['parents']))
def direct(q,names):return norm(q['name']) in names
def prop(a):return a.findtext('property','').lower()
def controls(a):
 p=prop(a)
 if 'gear/' in p or 'gear-' in p or 'steering' in p or 'trim' in p:return 0
 if 'bombbay' in p or 'bomb-bay' in p:return 12
 if 'aileron' in p or 'flaperon' in p:return 1
 if 'dht-' in p or 'elev' in p or 'stabilator' in p or p.endswith('/pitch'):return 4
 if 'rudder' in p or p.endswith('/yaw'):return 3
 if 'spoiler' in p or 'speedbrake' in p or 'speed-brake' in p:return 11
 if 'slat' in p or 'leading-edge' in p:return 2
 if 'flap' in p:return 10
 return 0
def matrix(a,t,origin,scale):
 p,ax=parse_axis(a)
 if p is None:return np.eye(4)
 val0=val(a,t);m=np.eye(4)
 if a.findtext('type')=='translate':m[:3,3]=ax*val0*scale
 else:
  mat=Rotation.from_rotvec(-np.deg2rad(val0)*ax).as_matrix()
  c=(p-origin)*scale;m[:3,:3]=mat;m[:3,3]=c-mat@c
 return m
class Rig:
 def __init__(self,d,key):
  self.key=key;self.rows=[];self.sources=[]
  names=[MAIN.get(key,'')]+(['Gear.xml'] if key in ('su27','su57') else [])
  for n in names:
   files=list(d.glob('RigXML/**/'+n)) if n else []
   for f in files[:1]:
    try:r=E.parse(f).getroot()
    except Exception:continue
    self.sources.append(str(f.relative_to(d)))
    aliases={}
    for a in r.findall('animation'):
     name=a.findtext('name')
     if name:aliases[norm(name)]={norm(x.text or '') for x in a.findall('object-name')}
    def expanded(names):
     ret=set(names)
     for _ in range(12):
      nex=ret|{child for name in ret for child in aliases.get(name,())}
      if nex==ret:break
      ret=nex
     return ret
    for a in r.findall('animation'):
     names=expanded({norm(x.text or '') for x in a.findall('object-name')});p,ax=parse_axis(a)
     if names and p is not None and a.findtext('type') in ('rotate','translate','spin'):
      self.rows.append((a,names,p,ax))
 def get(self,q):
  aliases={'Cube.001':'StabilizerR','Cube.004':'StabilizerL','Cube.003':'AileronL','Cube.008':'AileronR','Cube.006':'RudderL','Cube.010':'RudderR'}
  if self.key=='mig29' and q['name'] in aliases:q=dict(q,name=aliases[q['name']])
  return [row for row in self.rows if matches(q,row[1])]
 def gear(self,q):
  return [row for row in self.get(q) if 'gear/' in prop(row[0]) and 'canopy' not in prop(row[0]) and ('position-norm' in prop(row[0]) or 'position' in prop(row[0])) and row[0].findtext('type') in ('rotate','translate') and 'compression' not in prop(row[0])]
 def bomb(self,q):
  return [row for row in self.get(q) if controls(row[0])==12]
 def control(self,q,raw,old):
  # Limit control rig use to moving aerodynamic pieces. Source animations for cockpit
  # controls and landing gear must never be interpreted as flight surfaces.
  n=q['name'].lower();center=(raw.min(0)+raw.max(0))*.5
  if self.key=='su27' and ('speedbrake' in n):return (0,None,None,None) # center airbrake parked, not roll
  if self.key=='b2' and ('rudder_up' in n or 'rudder_down' in n):
   target=13 if 'up' in n else 14
  elif self.key=='b2' and 'aileron' in n:target=15
  elif self.key=='b1' and n.startswith('rudder'):target=3
  elif self.key=='f16' and n.startswith('vstabband') and 'aft' in n:target=3
  elif self.key=='kc135' and n in ('lhibail','lhobail','rhibail','rhobail'):target=1
  elif self.key=='su27' and 'elv_elevon' in n:target=4
  else:target=old
  opts=[]
  for a,ns,p,ax in self.get(q):
   role=controls(a)
   if self.key=='f15' and 'float[' in prop(a) and target in (1,3,4):role=target
   if role not in (1,2,3,4,10,11) or a.findtext('type')!='rotate':continue
   if not direct(q,ns) and target not in (1,2,3,4,10,11,13,14,15):continue
   if re.search('pedal|stick|wheel|lever|gauge|indicator|trim|light|strut|gear|rod|ram|actuator|servo|cable|arm_',n):continue
   # geometric sanity: pivot line must pass close to the mesh, not just have a matching name
   delta=center-p;dist=np.linalg.norm(delta-ax*np.dot(ax,delta))
   span=max(np.ptp(raw,axis=0))
   if dist>max(.65,span*.85):continue
   if target==0 and not re.search('aileron|flap|rudder|elev|spoiler|slat|volet|profondeur|direction|stabil|^cube\.|^mesh\.',n):continue
   priority=0 if role==target or target in (13,14,15) else 1
   opts.append((priority,dist,a,ns,p,ax,role))
  if opts:
   _,_,a,ns,p,ax,role=min(opts,key=lambda x:x[:2])
   # Keep a consistent rightward horizontal axis or upward vertical rudder axis,
   # irrespective of mirror sign conventions in the source.
   if target in (13,14,15):role=target
   elif target in (1,2,3,4,10,11):role=target
   if role==3:
    if ax[1]<0:ax=-ax
   else:
    if ax[0]<0:ax=-ax
   return role,p,ax,'|'.join(sorted(ns))
  # Explicit per-model fixes for source metadata gaps and split meshes.
  if self.key=='b1' and n.startswith('rudder'):return 3,np.array([0,5.62,-16.98]),np.array([0,2.2,-1])/np.sqrt(5.84),'b1_rudder'
  if target in (1,2,3,4,10,11,13,14,15):
   return target,None,None,None
  return target,None,None,None
 def pose(self,rows,t,origin,scale):
  # Source transform definitions are outermost first. Compose rigid transforms;
  # material-split fragments therefore follow exactly the same line of motion.
  m=np.eye(4)
  for a,*_ in rows:m=m@matrix(a,t,origin,scale)
  return m
 def samples(self,rows,origin,scale):
  ret=[]
  for t in np.linspace(0,1,25):
   m=self.pose(rows,t,origin,scale);ret.append(np.r_[m[:3,3],Rotation.from_matrix(m[:3,:3]).as_quat()])
  return np.asarray(ret,dtype='<f4')
