from pathlib import Path
from scipy.io import wavfile
from scipy import signal
import numpy as np
out=Path(__file__).resolve().parents[1]/'Source/Assets/Audio'
r=32000
def read(name):
 ri,x=wavfile.read(out/(name+'.wav'));assert ri==r
 return x.astype(float)/32768
def band(a,lo,hi):return signal.sosfiltfilt(signal.butter(3,[lo,hi],fs=r,btype='bandpass',output='sos'),a)
def norm(x,peak):return x*peak/max(np.max(np.abs(x)),1e-8)
def smoothloop(x):
 n=int(.20*r);w=np.sin(np.linspace(0,np.pi/2,n))**2
 # crossfade across loop seam without introducing a discontinuity
 tail=x[-n:].copy();head=x[:n].copy();mix=tail*(1-w)+head*w
 x=np.concatenate([mix,x[n:-n]])
 return x
def save(name,x,peak):
 wavfile.write(out/(name+'.wav'),r,np.int16(np.clip(norm(x,peak),-.98,.98)*32767))
idle=read('idle');roar=read('roar');burner=read('burner')
# cut piercing tonal components, retain the real recording's low/mid broadband turbine texture
save('idle',smoothloop(.65*band(idle,95,1650)+.32*band(roar,65,950)+.06*band(idle,1650,4200)),.72)
save('roar',smoothloop(.86*band(roar,55,4700)+.14*band(roar,95,450)),.78)
save('burner',smoothloop(.85*band(burner,45,5500)+.15*band(burner,70,330)),.82)
# Distinct sustained fictional rocket launch, edited recorded roar with shaped ignition and recession.
rng=np.random.default_rng(812);t=np.arange(int(r*1.65))/r
ignition=band(rng.normal(size=len(t)),90,4300)*np.exp(-t*19)*(1-np.exp(-t*115))
jet=band(roar[:len(t)],65,5100)
env=(1-np.exp(-t*20))*np.exp(-t*1.9)*np.minimum(1,(1.65-t)*7)
rumble=band(rng.normal(size=len(t)),45,290)*env
save('missile',norm(ignition,.32)+norm(jet*env,.60)+norm(rumble,.20),.90)
# Seamless, low-volume sustained original game lock feedback (not a real warning recording).
t=np.arange(r)/r
save('lock',np.sin(2*np.pi*620*t)*(.80+.20*np.cos(2*np.pi*6*t))+.14*np.sin(2*np.pi*1240*t),.40)
