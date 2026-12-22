"""Original synthesized cockpit alert and countermeasure discharge, mono PCM."""
from pathlib import Path
import math, random, wave, struct
rng=random.Random(184)
rate=44100
for name,duration in [('warning',.49),('flare',.64)]:
    samples=[]; low=0
    for i in range(int(rate*duration)):
        t=i/rate
        if name=='warning':
            p=t%.17
            hz=1130 if t<.17 or t>.34 else 1460
            phase=math.tau*(hz*p+690*p*p)
            env=min(1,p/.004,max(0,(.126-p)/.012))
            value=env*(math.sin(phase)+.28*math.sin(2*phase)+.17*math.sin(3*phase))
        else:
            n=rng.uniform(-1,1);low=.91*low+.09*n
            pop=math.sin(math.tau*(87*t+8*(1-math.exp(-35*t))))
            value=min(1,t/.018)*((.72*pop+low)*math.exp(-19*t)+2.4*low*math.exp(-6*t))
        samples.append(math.tanh(value*1.65)*min(1,(duration-t)/.035))
    gain=(30200 if name=="warning" else 21500)/max(map(abs,samples))
    with wave.open(str(Path('Source/Assets/Audio')/(name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE','NONE'))
        w.writeframes(struct.pack('<%dh'%len(samples),*(round(v*gain) for v in samples)))
