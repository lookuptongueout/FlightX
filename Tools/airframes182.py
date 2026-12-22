"""Blender batch modeller. Coordinates in metres: right, forward, up.
Run blender -b --factory-startup -P Tools/airframes182.py -- rotor or deck [preview].
All geometry generated here is original FlightX artwork.
"""
import bpy, bmesh, math, struct, gzip, sys, json
from math import sin,cos,pi,tau
from mathutils import Vector as V, Matrix as M
from pathlib import Path
base=Path(__file__).resolve().parents[1]
args=sys.argv[sys.argv.index('--')+1:]
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.43,.51,.62,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.7
D='171c20';R='b73623';Y='ffc855';S='68737a';T='a0a8a4';W='edeede';G='163846';B='0a0f15';L='98ffba'
def rgb(h):return tuple(int(h[i:i+2],16)/255 for i in (0,2,4))
def reset():
 global batches,pivots,group
 for o in list(scene.objects):bpy.data.objects.remove(o,do_unlink=True)
 batches={};pivots={'shell':V((0,0,0))};group='shell'
def part(name,pos=(0,0,0)):
 global group
 group=name;pivots[name]=V(pos)
def emit(c,v,f,soft=False):
 points,faces,smooth=batches.setdefault((group,c),([],[],[]))
 n=len(points);points.extend(map(V,v));faces.extend(tuple(n+x for x in a) for a in f);smooth.extend([soft]*len(f))
def loft(c,rings,soft=True):
 n=len(rings[0]);k=(len(rings)-1)*n
 f=[tuple(reversed(range(n))),tuple(range(k,k+n))]
 for j in range(0,k,n):
  for i in range(n):
   a=j+i;b=j+(i+1)%n;f.append((a,b,b+n,a+n))
 emit(c,sum(rings,[]),f,soft)
def body(c,stations,n=28,x=0,p=1):
 def q(t):return math.copysign(abs(t)**p,t)
 loft(c,[[(x+w*q(cos(t*tau/n)),y,z+h*q(sin(t*tau/n))) for t in range(n)] for y,z,w,h in stations],n>10)
def egg(c,at,r,n=18):
 x,y,z=at;w,d,h=r
 body(c,[(y+d*sin(a),z,w*cos(a),h*cos(a)) for a in [-1.569+3.138*i/12 for i in range(13)]],n,x)
def rod(c,a,b,r,t=None,n=12,soft=True):
 u=(V(b)-V(a)).normalized();v=u.orthogonal().normalized();w=u.cross(v)
 loft(c,[[V(pt)+rad*(v*cos(i*tau/n)+w*sin(i*tau/n)) for i in range(n)] for pt,rad in [(a,r),(b,r if t==None else t)]],soft)
def line(c,path,r,n=10):
 for a,b in zip(path,path[1:]):rod(c,a,b,r,n=n)
def box(c,p,size,bevel=.12,rot=None):
 x,y,z=[a*.5 for a in size];b=min(x,y,z)*bevel
 if rot is None:rot=M.Identity(3)
 rings=[]
 for h,d in [(-z,b),(-z+b,0),(z-b,0),(z,b)]:
  a=x-d;e=y-d
  rings.append([V(p)+rot@V((i,j,h)) for i,j in [(a-b,e),(-a+b,e),(-a,e-b),(-a,-e+b),(-a+b,-e),(a-b,-e),(a,-e+b),(a,e-b)]])
 loft(c,rings,False)
def fin(c,pts,width):
 loft(c,[[(x,y,z) for y,z in pts] for x in [-width,width]],False)
def bake():
 out=[]
 for (name,c),(pts,faces,smooth) in batches.items():
  mesh=bpy.data.meshes.new(name);mesh.from_pydata(pts,[],faces)
  for f,s in zip(mesh.polygons,smooth):f.use_smooth=s
  bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
  mesh.update();mesh.calc_loop_triangles()
  o=bpy.data.objects.new(name,mesh);scene.collection.objects.link(o)
  mat=bpy.data.materials.new(c);mat.use_nodes=True
  node=mat.node_tree.nodes.get("Principled BSDF")
  node.inputs["Base Color"].default_value=tuple(x**2.2 for x in rgb(c))+(1,)
  node.inputs["Metallic"].default_value=.45 if c in (T,S,G) else .12
  node.inputs["Roughness"].default_value=.12 if c==G else .45
  if c in (L,Y,R):node.inputs['Emission Color'].default_value=(*rgb(c),1);node.inputs['Emission Strength'].default_value=.45
  mesh.materials.append(mat)
  data=bytearray()
  for tri in mesh.loop_triangles:
   for i in reversed(tri.loops):
    a=mesh.vertices[mesh.loops[i].vertex_index].co-pivots[name];v=mesh.corner_normals[i].vector
    data+=struct.pack('<8f',a.x,a.z,a.y,v.x,v.z,v.y,0,0)
  for j in range(0,len(data),60000*32):out.append((name,c,data[j:j+60000*32]))
 return out
def render(name,pos,target,angle,w=960,h=600):
 for xyz,energy,size in [((4,6,10),2400,6),((-6,-5,5),1700,4)]:
  bpy.ops.object.light_add(type='AREA',location=xyz)
  ob=bpy.context.object;ob.data.energy=energy;ob.data.shape='DISK';ob.data.size=size;ob.rotation_euler=(V(target)-V(xyz)).to_track_quat('-Z','Y').to_euler()
 bpy.ops.object.camera_add(location=pos)
 cam=bpy.context.object;cam.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler();cam.data.angle=math.radians(angle);cam.data.clip_start=.01
 scene.camera=cam;scene.render.resolution_x=w;scene.render.resolution_y=h
 scene.render.filepath=str(base/'Previews'/(name+'.png'));bpy.ops.render.render(write_still=True)
def xyz(p):return struct.pack('<fff',p[0],p[2],p[1])
def bounds():
 v=[p for a,_,_ in batches.values() for p in a]
 return [[fn(p[i] for p in v) for i in (0,2,1)] for fn in (min,max)]
def helicopter(key):
 reset()
 small=key in ('ah6','mh6');hind=key=='mi24';ka=key=='ka52';cobra=key=='ah1s'
 coat={'ah6':'353939','mh6':'3c4340','ah1s':'53604a','mi24':'8b875f','ka52':'465661'}[key]
 trim='4b563b' if hind else '283432' if not ka else '2d393f'
 radius,count,top,tail,w,h,nose,eye={
 'ah6':(4.18,6,1.58,-4.81,.74,1.19,1.98,(-.31,.76,.55)),
 'mh6':(4.18,6,1.58,-4.81,.74,1.19,1.98,(-.31,.76,.55)),
 'mi24':(8.62,5,2.82,-10.72,1.08,2.03,6.35,(0,3.14,1.02)),
 'ka52':(7.25,3,2.25,-8.12,1.04,1.89,5.12,(-.38,2.03,.87)),
 'ah1s':(6.7,2,2.05,-8.02,.53,1.61,4.91,(0,1.95,.87))}[key]
 if small:
  egg(coat,(0,.24,0),(.755,1.61,.96),32)
  part('glass');egg(G,(0,.98,.04),(.756,1.01,.89),38);part('shell')
  line(trim,[(0,.98+.997*cos(i*pi/24),.04+.90*sin(i*pi/24)) for i in range(-10,13)],.032)
  for s in (-1,1):
   box(G,(s*.725,.04,.22),(.06,.77,.84),.65)
   line(coat,[(s*.67,.5,-.6),(s*.768,.61,.37),(s*.45,.6,.87),(0,.6,.96)],.055)
   rod(S,(s*.35,-1,.44),(s*.39,-1.51,.49),.23,.18);rod(B,(s*.39,-1.52,.49),(s*.39,-1.55,.49),.152)
 else:
  body(coat,[(-3.6,.31,.38,.4),(-2.5,.08,.74*w,.77),(-1,.05,w,1),(1.45,.03,w,1.05),(nose*.68,-.34,w*.86,.68),(nose-.5,-.48,w*.61,.42),(nose,-.49,.14,.15)],32,p=.8)
  if hind:
   for s in (-1,1):
    for j in range(4):box(G,(s*1.064,-1.06+j*.743,.08),(.071,.56,.51),.64)
   part('glass')
   for y,z,r in [(3.05,.61,1.27),(4.68,.06,1.22)]:egg(G,(0,y,z),(.77,r,.83),32)
   part('shell')
   for y,z,r in [(3.05,.61,1.27),(4.68,.06,1.22)]:
    for d in [-.48,.33]:line(coat,[(.78*cos(t),y+d,z+.83*sin(t)*math.sqrt(1-(d/r)**2)) for t in [i*pi/18 for i in range(19)]],.048)
    line(trim,[(0,y+r*cos(t),z+.84*sin(t)) for t in [i*pi/18 for i in range(19)]],.032)
  else:
   glass=[(1.16,.58,.49,.67),(2.28,.58,.5,.67),(2.91,.28,.49,.45),(3.55,.24,.445,.445),(4.48,-.21,.325,.15)] if cobra else [(1,.51,1.02,.65),(2.46,.52,1.02,.68),(3.72,-.18,.76,.18)]
   part('glass');body(G,glass,8,p=.43);part('shell')
   for y,z,a,b in glass:
    line(coat,[(a*math.copysign(abs(cos(i*pi/4))**.43,cos(i*pi/4)),y,z+b*sin(i*pi/4)**.43) for i in range(5)],.054)
   for s in (-1,1):
    for k in (0,.75):line(trim,[(s*(a if k==0 else a*.86),y,z+b*k*1.14) for y,z,a,b in glass],.038)
   if ka:
    line(coat,[(0,y,z+b) for y,z,a,b in glass],.05);egg(trim,(0,4.44,-.35),(.69,.82,.49))
  egg(trim,(0,nose-.61,-.91),(.36,.45,.36));egg(G,(0,nose-.28,-.94),(.19,.16,.21))
  for s in ((0,) if cobra else (-1,1)):
   x=s*w*.76;z=1.17 if hind else .98
   body(coat,[(-3,.79,.22,.22),(-2,z,.41,.4),(-.6,z,.56,.54),(1.32,z,.46,.46),(1.63,z,.39,.39)],24,x)
   rod(B,(x,1.62,z),(x,1.67,z),.34);rod(S,(x,1.66,z),(x,1.87,z),.24,.12)
   rod(S,(x,-2.38,z),(x+s*.39,-3.11,.9),.36,.29);rod(B,(x+s*.39,-3.11,.9),(x+s*.4,-3.14,.9),.249)
   for j in range(11):box(trim,(x+s*.551,.08-j*.085,z),(.025,.048,.34))
  for j in range(3):
   x=(j-1)*.069+(1.07 if ka else 0);z=-.52 if ka else -1.08;y=2 if ka else nose-.55
   rod(D,(x,y,z),(x,y+1.38,z),.033);rod(S,(x,y+1.21,z),(x,y+1.29,z),.043)
 # tapered tail, spine and tailplane
 body(coat,[(tail,.79,.12,.13),(tail+.62,.74,.17,.19),(-2.19,.36,.23 if small else .54,.23 if small else .53),(-.9,.25,.34 if small else w*.8,.4 if small else .73)],24)
 fin(coat,[(tail+.71,.68),(tail-.23,1.64 if small else 2.3),(tail-.73,1.6 if small else 2.25),(tail,.45),(tail+.27,.13)],.084)
 box(coat,(0,tail+1.13,.655),(1.5 if small else 3.26,.59,.09))
 box(R,(0,tail-.431,1.57 if small else 2.24),(.17,.51,.08))
 if not small:
  box(trim,(0,0,1.18),(w*1.41,2.79,.74),.52)
 for side in (-1,1):
  if key=='mh6':
   box(D,(side*1.01,.03,-.48),(.57,1.95,.12));line(S,[(side*1.18,-.82,-.5),(side*1.36,-.82,-.93),(side*1.36,.89,-.93),(side*1.18,.89,-.5)],.036)
  else:
   span=1.68 if small else 2.12 if cobra else 3.49
   box(coat,(side*span*.5,.16,-.21),(span,.58 if small else 1.13,.145),.39,M.Rotation(side*(.15 if hind else .02),3,'Y'))
   for k in ([.83] if small else [.60,.91]):
    x=span*k*side;z=-.59-(abs(x)*.15 if hind else 0);r=.175 if small else .248
    box(trim,(x,.12,z+.24),(.126,.71,.35))
    rod(trim,(x,-.67,z),(x,1.12,z),r,n=24);rod(S,(x,1.09,z),(x,1.19,z),r,n=24)
    for ring in [0,1,2]:
     for i in range(max(1,ring*6)):
      a=i*pi/3/max(1,ring);xx=x+r*.362*ring*cos(a);zz=z+r*.362*ring*sin(a)
      rod(B,(xx,1.19,zz),(xx,1.196,zz),r*.124,n=8)
   box(R if side<0 else L,(side*span,.34,-.2-span*(.15 if hind else .02)),(.07,.23,.07))
  if small or cobra:
   a=.95 if small else 1.19
   for j in (-1,1):rod(trim,(side*w*.55,j*a,-.42),(side*.93,j*a,-h),.057)
   line(D,[(side*.93,-1.57,-h),(side*.93,1.72,-h),(side*.93,2,-h+.16)],.061)
  for j in range(25):
   t=j/24;xx=(.17+t*(.21 if small else .56*w))
   rod(T,(side*xx,tail+.63+(-tail-2)*t,.67-.28*t),(side*(xx+.012),tail+.63+(-tail-2)*t,.67-.28*t),.012,n=6)
 # Reinforced access doors, antennae, recessed louvres and rescue markings.
 for s in (-1,1):
  def skin(y,z):
   if small:return .755*math.sqrt(max(.01,1-((y-.24)/1.61)**2-(z/.96)**2))
   return w*(1-abs((z-.04)/1.02)**2.5)**.4
  def on(y,z,p=.009):return (s*(skin(y,z)+p),y,z)
  for j in range(3):
   a=(-.74+j*.48 if small else -.95+j*.76);b=a+(.43 if small else .704)
   u,v=(-.44,-.13) if small else (-.54,-.19) if hind else (-.43,.39)
   for t in [a,b]:
    line(trim,[on(t,u+(v-u)*k/10) for k in range(11)],.008,6)
   for z in [u,v]:
    line(trim,[on(a+(b-a)*k/10,z) for k in range(11)],.008,6)
    for t in range(6):
     yy=a+.037+(b-a-.074)*t/5
     rod(S,on(yy,z),on(yy,z,.023),.011,n=6)
   rod(T,on(a+.078,v-.092,.023),on(a+.204,v-.092,.023),.017)
  if not small and not hind:
   for k in range(9):box(trim,on(-.77+k*.053,.0,.015),(.028,.026,.25),.23,M.Rotation(-.27,3,'X'))
   box(Y,on(1.03,.16,.026),(.024,.21,.063))
   for k in range(3):box(W,on(1.03,.06-.034*k,.032),(.03,.19-k*.027,.013))
  if not small:
   line(trim,[(s*.27,tail+.41,.78),(s*.39,tail+1.16,.72),(s*.57,-2.56,.46)],.016)
   for k in range(3):
    y=tail+1.55+k*.165
    rod(Y,(s*.265,y,.76),(s*.274,y,.75),.065,n=10)
   line(D,[(s*.25,-1.64,-.65),(s*.39,-1.97,-1.39)],.022)
   egg(trim,(s*w*.71,nose*.639,-.61),(.15,.43,.2))
   rod(T,(s*w*.71,nose*.655,-.61),(s*w*.71,nose*.655+1.21,-.61),.018,.009)
  if small:
   line(D,[(s*.63,1.35,-.31),(s*.53,1.77,.16),(s*.36,1.61,.63),(s*.27,1.36,.84)],.022)
   box(Y,on(-.46,.06),(.034,.184,.042))
 rod(D,(0,-.87,.51),(0,-1.11,1.39),.022,.01)
 # hubs, pitch links and rotating assemblies
 for idx in range(2 if ka else 1):
  z=top+idx*.84
  rod(S,(0,0,.58),(0,0,z+.14),.103);rod(D,(0,0,z-.19),(0,0,z+.06),.26)
  part('counter' if idx else 'main',(0,0,z))
  for j in range(count):
   a=tau*j/count+.24+idx*.54;d=V((cos(a),sin(a),0));up=V((0,0,z));rot=M.Rotation(a,3,'Z')
   rod(T,up,up+d*.83,.098,.068)
   rod(S,up-V((0,0,.35))+d*.19,up+d*.53,.038)
   box(D,up+d*(radius+.67)*.5,(radius-.67,radius*.052,.062),.48,rot)
   box(Y,up+d*(radius-.108),(.116,radius*.053,.067),.23,rot)
  part('shell')
 if not ka:
  z=1.22 if small else 1.65;cs=V((-.23,tail-.28,z));rod(S,cs,(.15,cs.y,z),.112)
  part('tail',cs)
  for j in range(3 if hind else 4 if small else 2):
   a=tau*j/(3 if hind else 4 if small else 2)+.42;d=V((0,cos(a),sin(a)));r=.71 if small else 1.33
   box(D,cs+d*r*.5,(.043,r,.144),.24,M.Rotation(a,3,'X'));box(Y,cs+d*r*.92,(.051,.073,.153),.23,M.Rotation(a,3,'X'))
  part('shell')
 r=.10 if small or cobra else .32
 wheels=[(0,1.48 if small or cobra else 3.2,-h+r-.06),(-.93 if small or cobra else -1.34,-1.1,-h+r-.06),(.93 if small or cobra else 1.34,-1.1,-h+r-.06)]
 parts=bake();lo,hi=bounds()
 out=b'FLX7'+struct.pack('<6f',*lo,*hi)+xyz(eye)+b''.join(xyz(q)+struct.pack('<f',r) for q in wheels)+struct.pack('<4fiii',0,-.2,0,0,0,0,len(parts))
 for name,c,data in parts:
  role=5 if name in ('tail','main','counter') else 6 if name=='glass' else 0
  out+=struct.pack('<i',len(name))+name.encode()+struct.pack('<iii3f',role,0,-1,*rgb(c))+xyz(pivots[name])+struct.pack('<3fii',0,1,0,0,len(data)//32)+data
 (base/'Source/Assets/Fleet'/(key+'.flx')).write_bytes(gzip.compress(out,mtime=0))
 print(key,len(out)//96,lo,hi,flush=True)
 if 'preview' in args:render(key,(-radius*1.65,radius*1.16,radius*.56),(0,tail*.14,.37),62)
 return dict(key=key,bounds=[lo,hi],eye=[eye[0],eye[2],eye[1]])
# Eye-relative 3D instrument pods. Each letter drives an independent instrument.
# a airspeed, b bank, c altimeter, d compass, e vertical speed, f engine,
# g throttle, h clock, X glass attitude, N navigation scope, P power stack.
layouts={
'f15':('404b51','NabX/Ncde/fgh',.151),'a10':('474846','NabcN/defgh/ff',.149),
'f16':('475158','abc/XdeN/fgh',.146),'f22':('3d4649','X/NXP/Nab',.169),
'c130j':('495257','XXPNXX/acegghfd',.202),'kc135':('65665f','abcPPabc/defggdef/hhccee',.153),
'b1':('394346','aXNPNa/cdefgh/cddc',.166),'b2':('353940','XNPNX/NPXPN',.195),
'su27':('486b76','abcde/fgabN/cefd',.132),'mig29':('467681','abcN/defg/ahc',.149),
'su25':('527d83','cabef/gdbhc/fgad',.141),'su57':('405764','XNP/acb',.228),
'an12':('4f8582','abcffffabc/deghhhhdeg/cfade',.134),'il76':('477a76','cabffffbac/degghhhged/abceef',.146),
'il78':('507774','abcffffabc/ghdeffedhg/efgNefg',.142),'tu160':('435e63','abNPPNba/cdeffedc/hagfh',.169),
'tu22':('436865','cabdf/efghc/dab',.142),'tu95':('507372','abcghhhhacb/edfgggggfde/hacdegh',.126),
'c172':('857e70','abcNh/defNg/gfh',.162),'c208':('665f54','XNPX/abcdef',.212),
'spitfire':('35483b','hfacg/ebdca/fhg',.128),
'ah1s':('414637','abc/defN/ghf',.143),'mi24':('338984','abcde/dfgh/fac',.139),
'ah6':('343a3b','aXc/Nef',.147),'mh6':('394145','XNa/efc',.161),'ka52':('3f565c','XNXN/afPPca',.179)}
yokes='c172 c208 c130j kc135 an12 il76 il78 tu95 tu22'.split()
def deck(k):
 reset()
 paint,pattern,step=layouts[k];rows=pattern.split('/')
 wide=k in 'c172 c208 c130j kc135 an12 il76 il78 tu95 tu160 b1 b2 ka52'.split()
 centre=.32 if wide else 0
 width=max(len(s) for s in rows)*step+.084
 if wide:width=max(1.3,width)
 bottom=-.235-step*len(rows)
 # angled fascia, overhanging coaming, sill rails, plinth and side consoles
 if k in ("c172","c208","ah6","mh6"):paint="89847b" if k.startswith("c") else "333738"
 box(paint,(centre,.799,-.568),(1.52 if wide else .955,.094,.699))
 if k in ("c172","c208"):
  for j in range(3):
   box(D,(.555,.609,-.29-j*.095),(.312,.119,.088))
   for h in range(9):box(Y,(.55+.019*(h-4),.545,-.289-j*.095),(.011,.004,.023))
   for a in [.427,.68]:rod(B,(a,.55,-.29-j*.095),(a,.511,-.29-j*.095),.023)
 elif k in ("ah1s","f16","f15","a10","su25","mig29","su27","su57","f22"):
  box(B,(0,.568,-.179),(.265,.131,.078),.53)
  for j in range(7):
   box(L,(.021*(j-3),.499,-.166),(.013,.005,.008))
   for q in [0,1]:box(S,(.021*(j-3),.493,-.186-q*.018),(.017,.018,.014))
  for s in [-1,1]:rod(D,(s*.096,.579,-.164),(s*.113,.612,-.081),.011)
 elif k in ("mi24","ka52","ah6","mh6"):
  for s in [-1,1]:
   line(paint,[(s*.36,.33,-.42),(s*.364,.43,-.21),(s*.292,.55,-.159),(s*.25,.6,-.26)],.016)
   for q in range(5):rod(D,(s*.357,.632,-.285-q*.048),(s*.357,.584,-.285-q*.048),.013)
 box(paint,(centre,.726,(bottom-.22)*.5),(width,.165,-bottom-.203),.34)
 box(D,(centre,.645,-.206),(max(.91,width+.044),.258,.042),.78)
 line(B,[(centre-width*.5,.542,-.404),(centre-width*.5,.501,-.227),(centre-width*.45,.496,-.201),(centre+width*.45,.496,-.201),(centre+width*.5,.501,-.227),(centre+width*.5,.542,-.404)],.014)
 box(D,(centre,.763,-.71),(width,.183,.46))
 box(D,(centre,.12,-.937),(width,.019,1.45))
 box('393933',(0,-.1,-.644),(.451,.57,.112),.69)
 for sign in [-1,1]:
  x=.354*sign
  if not wide or sign<0:
   box(paint,(x+.088*sign,.166,-.51),(.045,.91,.635))
   box(D,(x+.088*sign,.166,-.181),(.062,.97,.042),.62)
   part('post')
   line(D,[(x+.088*sign,.615,-.217),(x+.077*sign,.463,.091),(x*.79,.28,.32)],.019)
   part('shell')
  box(D,(x,.16,-.592),(.188,.864,.328),.29)
  for i in range(4):
   y=.004+i*.149
   box(paint,(x,y,-.422),(.17,.134,.018))
   for j in range(4):
    xx=x+(j-1.5)*.036
    rod(B,(xx,y,-.42),(xx,y,-.404),.011)
    rod(T,(xx,y,-.404),(xx,y+(.014 if i%2 else -.013),-.38),.0045,n=7)
    box(Y if i==1 and j==0 else W,(xx,y-.036,-.41),(.024,.005,.003))
   rod(R if i==2 else B,(x,y+.046,-.42),(x,y+.046,-.389),.018)
  part('pedal'+str(sign),(sign*.154,.449,-.84))
  box(S,(sign*.154,.449,-.84),(.126,.045,.161))
  for j in range(4):box(D,(sign*.154,.423,-.89+j*.029),(.103,.014,.011))
  part('shell')
 for row,letters in enumerate(rows):
  for col,typ in enumerate(letters):
   x=centre+(col-.5*(len(letters)-1))*step
   z=-.235-step*(row+.5);r=step*.452
   if wide and len(letters)*step<.91:x-=.245
   if typ.isupper():
    box(B,(x,.625,z),(step*.985,.051,step*.986),.51)
    box('102127',(x,.597,z),(r*1.64,.011,r*1.63))
    for s in [-1,1]:
     for j in range(-2,3):
      for a,b in [(s*.94,j*.29),(j*.29,s*.94)]:
       box(S,(x+r*a,.592,z+r*b),(r*.155,.015,r*.132),.55)
    if typ=='P':
     for j in range(-2,3):
      for q in range(-4,5):
       box(L if q<3 else Y,(x+j*.263*r,.586,z+q*r*.126),(r*.123,.002,r*.067))
    elif typ=='N':
     for rr in [.31,.64]:
      line('53947e',[(x+r*rr*cos(j*tau/30),.586,z+r*rr*sin(j*tau/30)) for j in range(31)],.0011,5)
     line(Y,[(x-r*.35,.58,z-r*.48),(x+r*.15,.58,z-.09*r),(x,.58,z+r*.61)],.0019,5)
    else:
     box('266a8e',(x,.588,z+r*.355),(r*1.51,.003,r*.71))
     box('745335',(x,.588,z-r*.355),(r*1.51,.003,r*.71))
     for i in range(-4,5):box(W,(x,.584,z+i*r*.136),(r*(.53 if i%2 else .29),.003,.0016))
     for s in [-1,1]:
      for i in range(-6,7):box(L,(x+s*.59*r,.583,z+i*r*.098),(.011,.003,.0016))
   else:
    box('23292c',(x,.626,z),(step*.964,.045,step*.964),.53)
    for rr,depth,c in [(1,.591,S),(.936,.582,D),(.818,.578,B)]:
     rod(c,(x,depth+.014,z),(x,depth,z),rr*r,n=32,soft=False)
    for i in range(36):
     t=i*tau/36
     a=.55 if i%3==0 else .66
     rod(Y if i in (28,29) else W,(x+sin(t)*r*a,.575,z+cos(t)*r*a),(x+sin(t)*r*.753,.575,z+cos(t)*r*.753),.0015,n=5)
    for s in [-1,1]:
     for d in [-1,1]:
      xx=x+s*r*.84;zz=z+d*r*.84
      rod(T,(xx,.605,zz),(xx,.599,zz),.0035,n=7)
    box(T,(x,.572,z-.355*r),(.023,.003,.004))
   pivot=(x,.567,z)
   part(typ+str(row)+'_'+str(col),pivot)
   if typ in 'bX':
    line(Y,[(x+r*u,.567,z+r*v) for u,v in [(-.55,0),(-.13,0),(0,-.1),(.13,0),(.55,0)]],.0021)
   elif typ=='P':
    box(W,pivot,(r*1.38,.005,.003))
   else:
    rod(L if typ=='N' else W,(x,.567,z-r*.16),(x,.567,z+r*.604),.003,.00135,n=7)
    rod(S,(x,.566,z),(x,.56,z),.006)
   part('shell')
 for i in range(12):
  x=(i-5.5)*.027
  box(B,(x,.493,-.212),(.026,.025,.021))
  box(R if i==1 else L if i<6 else Y,(x,.479,-.212),(.018,.003,.007))
 part('stick')
 if k in yokes:
  rod(S,(0,0,-.037),(0,.341,-.037),.024)
  for s in [-1,1]:
   line(D,[(0,0,-.046),(s*.123,0,-.087),(s*.154,0,-.068),(s*.154,0,.048)],.019)
   rod(B,(s*.154,0,-.047),(s*.154,0,.059),.023)
  box(D,(0,0,-.045),(.113,.08,.092),.62)
 elif k=='spitfire':
  rod(S,(0,0,-.39),(0,0,-.054),.018)
  line(B,[(.068*sin(i*tau/32),0,.068*cos(i*tau/32)) for i in range(33)],.012)
 else:
  line(S,[(0,.054,-.342),(0,.054,-.146),(0,0,-.084)],.016)
  rod(B,(0,0,-.093),(0,0,.058),.024,.03)
  box(D,(0,0,.065),(.084,.073,.061),.68)
  rod(R,(.018,-.035,.071),(.018,-.045,.071),.011)
  rod(T,(-.014,-.035,.056),(-.014,-.045,.056),.009)
  for i in range(6):rod(D,(0,0,-.064+i*.014),(0,0,-.056+i*.014),.029)
 part('lever')
 rod(S,(0,.024,-.19),(0,0,0),.015)
 rod(D,(-.059,0,0),(.059,0,0),.026)
 rod(R,(-.035,0,0),(-.024,0,0),.027)
 parts=bake()
 data=bytearray(struct.pack('<4si',b'FXD1',len(parts)))
 for name,c,b in parts:
  data+=struct.pack('<B',len(name))+name.encode()+xyz(pivots[name])+bytes.fromhex(c)+struct.pack('<i',len(b)//32)
  for j in range(0,len(b),32):data+=struct.pack('<6e',*struct.unpack_from('<6f',b,j))
 dest=base/'Source/Assets/Decks';dest.mkdir(exist_ok=True)
 (dest/(k+'.bin')).write_bytes(gzip.compress(data,mtime=0))
 print(k,len(data)//36,len(parts),flush=True)
 if 'preview' in args and k in ('f16','mi24','c172','b2','su27','ah6'):
  for o in scene.objects:
   if o.name.startswith('stick'):o.location=(.232 if k=='f16' else 0,.305,-.311)
   elif o.name.startswith('lever'):o.location=(-.246,.16,-.355)
   elif o.name.startswith('post'):o.hide_render=True
  render('deck-'+k,(.011,0,.01),(.08 if wide else 0,.695,-.249),96)
if 'deck' in args:
 for key in layouts:deck(key)

if 'rotor' in args:
 keys=['ah1s','mi24','ah6','mh6','ka52']
 path=base/'FleetGeometry.json'
 rows=[row for row in json.loads(path.read_text()) if row['key'] not in keys]
 rows.extend(helicopter(k) for k in keys)
 path.write_text(json.dumps(rows,indent=2)+'\n')
