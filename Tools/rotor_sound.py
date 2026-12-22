"""Original looping rotor sound for FlightX. Standard library only."""
import math,struct,random,wave
from pathlib import Path
rng=random.Random(182)
rate=32000
samples=[]
low=mid=0.
s=math.sin
for i in range(rate*4):
    t=i/rate
    n=rng.uniform(-1,1)
    low+=(n-low)*.028
    mid+=(n-mid)*.215
    a=t*math.tau
    phase=17*a+.22*s(a)+.05*s(4.5*a)
    blade=(.5+.5*math.cos(phase))**6
    pulse=.43*s(4*phase)+.31*s(5*phase)+.23*s(8*phase)+.15*s(16*phase)
    sample=(pulse+low*2.7+mid*.45)*(.23+.67*blade)+low*.64+mid*.155+.036*s(a*439+.2*s(a*19))
    samples.append(math.tanh(sample)*.84)
# overlap one second so the noise floor is continuous at the loop boundary
for i in range(rate):
    a=.5-.5*math.cos(math.pi*i/rate)
    samples[i]=samples[i]*a+samples[i+3*rate]*(1-a)
with wave.open(str(Path(__file__).resolve().parents[1]/"Source/Assets/Audio/rotor.wav"),"wb") as out:
    out.setparams((1,2,rate,0,"NONE",""))
    out.writeframes(b''.join(struct.pack("<h",round(x*32767)) for x in samples[:rate*3]))
