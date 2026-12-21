"""Build original arcade game sound layers from public-domain source recordings.
Inputs: mono 32 kHz WAV conversion of the recordings credited in AudioCredits.md."""
import numpy as np
from scipy.io import wavfile
from scipy import signal
from pathlib import Path
import sys
out=Path(__file__).resolve().parents[1]/'Source/Assets/Audio'
out.mkdir(exist_ok=True)
r,x=wavfile.read(sys.argv[1]); rr,b=wavfile.read(sys.argv[2]); assert r==rr==32000
x=x.astype(float)/32768;b=b.astype(float)/32768
rng=np.random.default_rng(31809)
def filt(a,lo,hi):
    return signal.sosfiltfilt(signal.butter(3,[lo,hi],fs=r,btype='bandpass',output='sos'),a)
def norm(a,peak):
    return np.clip(a/max(.00001,np.max(np.abs(a)))*peak,-.98,.98)
def write(name,a,peak=.9):
    wavfile.write(out/(name+'.wav'),r,(norm(a,peak)*32767).astype(np.int16))
def loop(a,start,duration,lo,hi):
    n=int(duration*r); k=int(.45*r); a=filt(a[int(start*r):int(start*r)+n+k],lo,hi)
    w=np.sin(np.linspace(0,np.pi/2,k))**2
    a[:k]=a[-k:]*(1-w)+a[:k]*w
    return a[:n]
idle=loop(x,13,5,85,11000); roar=loop(x,18,5,35,6700); ab=loop(x,35,5,32,10000)
write('idle',idle,.78);write('roar',roar,.82);write('burner',ab,.83)
# Engine-state transitions cut from recording, shaped to the five/four-second arcade timing.
t=np.arange(5*r)/r
start=filt(x[int(4.8*r):int(9.8*r)],100,11500)*(np.minimum(1,t/2.2)**1.5)*np.minimum(1,(5-t)*2.3)
write('start',start,.70)
t=np.arange(4*r)/r
stop=filt(x[int(60*r):int(64*r)],100,10000)*np.minimum(1,t*8)*np.maximum(0,(4-t)/4)**1.45
write('stop',stop,.63)
# Wind bed from an original filtered-noise recording-like design, seamless crossfade.
wind=filt(rng.normal(size=r*6),110,5600);write('wind',loop(wind,0,5,130,5300),.65)
# Edited recorded explosion + low-frequency rumble with natural decay.
start=max(0,np.argmax(np.abs(b))-int(.025*r));blast=b[start:];t=np.arange(r*3)/r
blast=np.pad(blast,(0,max(0,len(t)-len(blast))))[:len(t)]
rum=filt(rng.normal(size=len(t)),30,230)*np.exp(-2.7*t)
crash=norm(filt(blast,65,12000),.68)+norm(rum,.32)
write('crash',crash,.95)
write('impact',crash[:int(r*1.45)]*.8,.88)
# Game shots from edited impulse recordings, not actual weapons recordings.
g=signal.resample_poly(blast[:int(r*.30)],2,3);tg=np.arange(len(g))/r
g=filt(g,150,12000)*np.exp(-14*tg);write('gun',g,.90)
t=np.arange(int(r*.65))/r
launch=filt(rng.normal(size=len(t)),100,9000)*np.exp(-6*t)*(1-np.exp(-t*140))
launch=norm(launch,.75)+.25*np.pad(g,(0,len(t)-len(g)))
write('missile',launch,.85)
tf=np.arange(int(r*.42))/r
ff=filt(rng.normal(size=len(tf)),400,11000)*np.exp(-9*tf)*(1-np.exp(-tf*230))
write('flare',ff,.75)
# Cockpit tone: original UI feedback, not a real aircraft warning sound.
t=np.arange(int(r*.23))/r; env=np.minimum(1,t*90)*np.minimum(1,(t[-1]-t)*60)
write('lock',env*np.sin(2*np.pi*740*t),.65)
write('warning',env*np.sin(2*np.pi*460*t)*(0.55+0.45*np.sin(2*np.pi*11*t)),.72)
