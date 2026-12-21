"""Plot exactly the v1.4 layout definitions at a reference 115 m scale."""
from pathlib import Path
import math,re
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
root=Path(__file__).resolve().parents[1]
s=(root/'Source/CourseRules.cs').read_text()
def array(name):
    block=re.search(r'float\[\] '+name+r'=\{(.*?)\};',s,re.S)[1]
    return np.array([float(x.strip().rstrip('f')) for x in block.split(',')])
head,length,height=map(array,['layoutHeadings','oldLengths','elevations'])
assert len(head)==49 and len(height)==50
fig,axes=plt.subplots(2,3,figsize=(16,9),facecolor='#101b2b',layout='constrained',height_ratios=[3,1])
for v,n in enumerate(['Canyon Weave','Climb and Dive','Technical Switchbacks']):
    i=np.arange(49)
    a=head if v==0 else -head if v==1 else head+8*np.sin(i*.63)
    dist=length[(i+v*3)%len(length)]*115*.65
    x=np.r_[0,np.cumsum(np.sin(np.deg2rad(a))*dist)]
    z=np.r_[110,110+np.cumsum(np.cos(np.deg2rad(a))*dist)]
    h=height.copy()
    if v: h+= (7 if v==1 else 6)*np.sin(np.arange(50)*(.57 if v==1 else .91))
    h*=115/120
    coords=np.stack((x,z,h),axis=1)
    sep=np.linalg.norm(coords[:,None,:]-coords[None,:,:],axis=2)
    sep[np.abs(np.arange(50)[:,None]-np.arange(50)[None,:])<=1]=np.inf
    print(n, 'minimum nonadjacent 3D spacing:',round(sep.min(),1),'m; min/max horizontal leg:',round(dist.min(),1),round(dist.max(),1))
    for ax in axes[:,v]:
        ax.set_facecolor('#17293a');ax.tick_params(colors='#afc2d3',labelsize=8);ax.grid(alpha=.15);ax.spines[:].set_color('#3c556b')
    ax=axes[0,v];ax.set_title(n,color='white',fontsize=13,pad=12);ax.plot(x,z,'-',color='#62dbea',lw=1.5);ax.scatter(x,z,c=np.arange(50),cmap='viridis',s=24,zorder=3)
    for idx,(a,b) in enumerate(zip(x,z)):
        if idx==0 or idx==49 or (idx+1)%5==0:ax.annotate(str(idx+1),(a,b),xytext=(4,3),textcoords='offset points',color='white',fontsize=7)
    ax.set_aspect('equal',adjustable='datalim');ax.set_xlabel('Lateral position (m)',color='#afc2d3');ax.set_ylabel('Forward position (m)',color='#afc2d3')
    ax=axes[1,v];ax.plot(range(1,51),h,'.-',lw=1.5,color='#62dbea',ms=4);ax.set_xticks([1,10,20,30,40,50]);ax.set_xlabel('Gate number',color='#afc2d3');ax.set_ylabel('Relative height (m)',color='#afc2d3')
fig.suptitle('FLIGHTX  /  50-gate course layouts',color='white',fontsize=18,fontweight='bold')
fig.savefig(root/'Previews'/'Course_Routes.png',dpi=135,facecolor=fig.get_facecolor())
