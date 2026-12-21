"""Minimal AC3D reader for freely licensed visual mesh assets. Does not load simulator code."""
import re, numpy as np
from pathlib import Path
def read(path):
    lines=iter(Path(path).read_text(errors='replace').splitlines()); header=next(lines);assert header.startswith('AC3D'),header
    mats=[];parts=[];line=next(lines)
    while not line.startswith('OBJECT'):
        if line.startswith('MATERIAL'):
            m=re.search(r'rgb\s+(\S+)\s+(\S+)\s+(\S+).*?trans\s+(\S+)',line)
            mats.append(tuple(map(float,m.groups())) if m else (.7,.7,.7,0))
        line=next(lines)
    def obj(line,mat=np.eye(3),pos=np.zeros(3),parents=()):
        name='';tex='';rep=np.ones(2);off=np.zeros(2);loc=np.zeros(3);rot=np.eye(3);verts=np.empty((0,3));faces=[];kids=0
        while True:
            line=next(lines);w=line.split()
            if not w:continue
            k=w[0]
            if k=='name':name=line[5:].strip().strip('"')
            elif k=='texture':tex=line[8:].strip().strip('"')
            elif k=='loc':loc=np.array(list(map(float,w[1:])))
            elif k=='rot':rot=np.array(list(map(float,w[1:]))).reshape(3,3)
            elif k=='texrep':rep=np.array(list(map(float,w[1:])))
            elif k=='texoff':off=np.array(list(map(float,w[1:])))
            elif k=='data':
                # standard AC3D data is one literal line for these sources
                left=int(w[1]);nxt=next(lines,'');left-=len(nxt.encode())
                while left>0:nxt=next(lines,'');left-=len(nxt.encode())+1
            elif k=='numvert':
                verts=np.array([list(map(float,next(lines).split()[:3])) for _ in range(int(w[1]))]).reshape(-1,3)
            elif k=='numsurf':
                for _ in range(int(w[1])):
                    line=next(lines);flag=int(line.split()[1],16)
                    mi=int(next(lines).split()[1]);n=int(next(lines).split()[1])
                    refs=[next(lines).split() for __ in range(n)]
                    if n>=3 and flag&0xf==0:faces.append((mi,np.array([int(q[0]) for q in refs]),np.array([list(map(float,q[1:3])) for q in refs])*rep+off,flag))
            elif k=='kids':kids=int(w[1]);break
        p=mat@loc+pos;r=mat@rot
        if len(verts) and faces:parts.append(dict(name=name or 'mesh',parents=parents,vertices=verts@r.T+p,loc=p,tex=tex,faces=faces))
        for _ in range(kids):obj(next(lines),r,p,parents+(name,))
    obj(line)
    return mats,parts
if __name__=='__main__':
    import sys
    for f in map(Path,sys.argv[1:]):
        try:
            mats,p=read(f);v=np.concatenate([q['vertices'] for q in p]);print('\n',f, len(p),'parts',len(mats),'materials',v.min(0).round(1),v.max(0).round(1))
            for q in p:
                n=q['name'];v=q['vertices']; 
                if len(v)>100 or re.search('gear|wheel|tire|tyre|canop|glass|prop|nose|aileron|elevator|rudder|flap|wing|fusel|body|cockpit|hull|strut|tire|train|roue|vitr|stab',n,re.I):print(n,len(v),np.round(v.mean(0),2),np.round(np.ptp(v,axis=0),2))
        except Exception as e:print('ERROR',f,e)
