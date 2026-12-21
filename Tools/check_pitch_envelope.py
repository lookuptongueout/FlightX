"""Planar approximation of FlightSession's airborne force/rate law, not Unity runtime."""
import math
def clamp(v,a,b):return max(a,min(b,v))
def inv(a,b,v):return clamp((v-a)/(b-a),0,1)
def sim(velocity,afterburner,pitch):
    vx,vy=velocity/3.6,0.;heading=rate=0.; maxaoa=0;minfwd=1;vmin=1e9
    dt=.02
    for i in range(400):
        v=math.hypot(vx,vy);kph=v*3.6;f=(math.cos(heading),math.sin(heading));up=(-f[1],f[0])
        x=vx*f[0]+vy*f[1];y=vx*up[0]+vy*up[1];fs=max(0,x)
        aoa=math.degrees(math.atan2(-y,x)) if v>1 else 0
        if kph>=140:maxaoa=max(maxaoa,abs(aoa));minfwd=min(minfwd,x/v)
        vmin=min(kph,vmin)
        t=inv(330 if afterburner else 235,365 if afterburner else 250,kph);gov=1-t*t*(3-2*t)
        thrust=(7.2+8*afterburner)*gov
        q=(fs/(100/3.6))**2;bank=clamp(1/max(.55,up[1]),1,1.65) if up[1]>.2 else 1
        trim=min(1.25,bank/max(q,.1))
        low=inv(28,60,fs*3.6);stall=(1-.78*inv(18,42,abs(aoa)))*(.32+.68*low*low*(3-2*low))
        load=clamp(q*clamp(trim+.075*clamp(aoa,-36,36),-1.1,2.3)*stall,-2.4,3.2+1.9*inv(125,245,kph))
        ux,uy=vx/v,vy/v;dot=up[0]*ux+up[1]*uy;lx,ly=up[0]-dot*ux,up[1]-dot*uy;ln=math.hypot(lx,ly)
        if ln>1e-7:lx/=ln;ly/=ln
        drag=.002*v*v+.08*load*load
        cross=clamp(y*1.15,-22,22)*inv(70,155,kph)
        rev=min(23,-x*1.4) if x<0 else 0
        ax=f[0]*(thrust+rev)+lx*9.81*load-ux*drag-up[0]*cross
        ay=f[1]*(thrust+rev)+ly*9.81*load-uy*drag-up[1]*cross-9.81
        pr=min(45,57.29578*37/max(1,v));authority=.44+.56*inv(25,95,kph)
        limiter=1-inv(75,150,kph)*inv(12,34,abs(aoa)) if aoa*pitch>0 else 1
        cmd=clamp(pitch*pr*limiter-clamp(aoa*1.25,-pr,pr)*inv(65,145,kph)*.67,-pr,pr)
        omega=math.radians(cmd*authority)
        rate+=clamp((omega-rate)*4.5,-8,8)*dt;heading+=rate*dt;vx+=ax*dt;vy+=ay*dt
    print(f'{velocity} km/h {"AB" if afterburner else "dry"}, pitch {pitch:+}: max high-speed AoA {maxaoa:.1f}°, min forward fraction {minfwd:.2f}, min speed {vmin:.0f} km/h')
    assert maxaoa<65 and minfwd>0.25
for v,b in [(180,False),(235,False),(300,True),(330,True)]:
    for p in [1,-1]:sim(v,b,p)
print("PASS: Eight planar high-speed pitch tests retain forward flow above 140 km/h.")
