"""Original ambience, effects and music, synthesised from scratch (numpy). No samples, no existing melodies."""
import numpy as np, wave, os, sys
from concurrent.futures import ProcessPoolExecutor
SR=32000; O="Assets/Resources/Audio/"; os.makedirs(O,exist_ok=True)
def save(n,x,peak=.7,loop=0):
    if loop: # crossfade the tail into the head, so the loop has no seam
        k=int(loop*SR); f=np.linspace(0,1,k)[:,None] if x.ndim>1 else np.linspace(0,1,k); x=x.copy(); x[:k]=x[:k]*np.sqrt(f)+x[-k:]*np.sqrt(1-f); x=x[:-k]
    x=x/max(1e-9,np.abs(x).max())*peak; d=(x*32767).astype('<i2')
    with wave.open(O+n+".wav","wb") as w: w.setnchannels(1 if x.ndim==1 else 2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
def noise(n,lo,hi,rng):
    f=np.fft.rfftfreq(n,1/SR); s=np.fft.rfft(rng.standard_normal(n)); m=1/(1+(lo/np.maximum(f,1))**4)/(1+(f/hi)**4); return np.fft.irfft(s*m,n)
def slow(n,rng,p=.12): 
    k=int(n/SR*p*4)+4; return np.interp(np.arange(n),np.linspace(0,n,k),rng.uniform(.35,1,k))
def birds(n,rng,rate,lo=2600,hi=4600):
    x=np.zeros(n)
    for _ in range(int(n/SR*rate)):
        t0=rng.integers(0,n-SR); base=rng.uniform(lo,hi); a=rng.uniform(.2,1)
        for k in range(rng.integers(2,6)):
            L=int(rng.uniform(.05,.13)*SR); t=np.arange(L)/SR; f=base*(1+rng.uniform(-.12,.2))*(1+rng.uniform(-.5,.5)*t/.13)
            s=np.sin(2*np.pi*np.cumsum(np.full(L,1)*f)/SR)*np.sin(np.pi*np.arange(L)/L)**2*a; i=t0+int(k*rng.uniform(.11,.17)*SR)
            if i+L<n: x[i:i+L]+=s
    return x
def amb(name):
    rng=np.random.default_rng(abs(hash(name))%99 if False else sum(map(ord,name))); n=SR*26
    if name=="amb_forest": x=noise(n,150,900,rng)*slow(n,rng)*1.4/3+birds(n,rng,1.0)*.10
    if name=="amb_village": x=noise(n,120,600,rng)*slow(n,rng)*.35+birds(n,rng,.55)*.07
    if name=="amb_river": x=noise(n,300,2600,rng)*(.6+.4*slow(n,rng,.8))*.3+noise(n,100,500,rng)*slow(n,rng)*.25+birds(n,rng,.25,1700,2600)*.05
    if name=="amb_room": x=noise(n,60,260,rng)*.25; tick=np.zeros(n); 
    if name=="amb_room":
        for i in range(0,n-3000,SR): L=700; tick[i:i+L]+=np.sin(2*np.pi*(1900 if (i//SR)%2 else 1650)*np.arange(L)/SR)*np.exp(-np.arange(L)/90)
        x=x+tick*.035
    if name=="amb_hall": x=noise(n,50,200,rng)*.3+noise(n,300,900,rng)*slow(n,rng)*.05
    if name=="amb_market":
        x=noise(n,120,500,rng)*slow(n,rng)*.25+birds(n,rng,.3)*.05
        for _ in range(60): # soft far voices: formant noise murmurs
            L=int(rng.uniform(.25,.8)*SR); i=rng.integers(0,n-L); t=np.arange(L)/SR; f0=rng.uniform(110,230); s=sum(np.sin(2*np.pi*f0*h*t+rng.uniform(0,6))/h for h in range(1,7))*np.abs(np.sin(np.pi*t*rng.uniform(2,5)))*np.sin(np.pi*np.arange(L)/L)
            x[i:i+L]+=s*.018
    save(name,x,.5,loop=2)
def pluck(f,dur,rng,bright=.5,decay=.996):
    n=int(dur*SR); p=max(2,int(SR/f)); b=rng.uniform(-1,1,p); 
    for _ in range(int((1-bright)*6)): b=(b+np.roll(b,1))/2
    out=np.empty(n); i=0
    while i<n:
        k=min(p,n-i); out[i:i+k]=b[:k]; b=decay*(.5*b+.5*np.roll(b,1)); i+=p
    return out
def tone(f,dur,kind,rng):
    n=int(dur*SR); t=np.arange(n)/SR; vib=1+.005*np.sin(2*np.pi*5.2*t)*np.minimum(1,t/.35); ph=2*np.pi*np.cumsum(f*vib)/SR
    if kind=="clar": s=sum(np.sin(ph*h)*a for h,a in ((1,1),(3,.38),(5,.16),(7,.07),(2,.05)))
    elif kind=="viol": s=sum(np.sin(ph*h)/h**1.15 for h in range(1,11))
    else: s=np.sin(ph)+.35*np.sin(2*ph)+.12*np.sin(3*ph)
    a=np.minimum(1,t/(.05 if kind!="pad" else .5))*np.minimum(1,(dur-t)/(.09 if kind!="pad" else .7)); return s*a
def rev(x,rng,sec=1.6,mix=.28):
    L=int(sec*SR); ir=rng.standard_normal(L)*np.exp(-np.arange(L)/(SR*sec/5)); n=len(x)+L; y=np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(ir,n),n)[:len(x)]; return x*(1-mix)+y/np.abs(y).max()*np.abs(x).max()*mix
FREYG=[0,1,4,5,7,8,10]
def deg(d,root): o,k=divmod(d,7); return root*2**(o+FREYG[k]/12)
def song(name):
    rng=np.random.default_rng(7); R=146.83
    if name=="mus_memory":   # slow, tsimbl-like plucks over a soft drone
        beat=.62; mel=[(4,2),(5,1),(4,1),(2,2),(1,1),(2,1),(0,4),(None,2),(2,1),(4,1),(7,2),(6,1),(5,1),(4,3),(5,1),(4,1),(2,1),(1,1),(2,1),(0,4),(None,2),(-3,1),(0,1),(1,2),(2,1),(1,1),(0,2),(4,2),(5,1),(4,1),(2,1),(1,1),(2,2),(1,2),(0,6),(None,2)]
        tot=int(sum(b for _,b in mel)*beat*SR)+3*SR; x=np.zeros(tot); i=0
        for d,b in mel:
            if d is not None:
                for k,(g,off) in enumerate(((.8,0),(.35,.09))): s=pluck(deg(d+7,R)*(1 if k==0 else 1),min(3,b*beat+1.6),rng,.55,.9985); j=int(i+off*SR); x[j:j+len(s)]+=s[:max(0,tot-j)]*g
            i+=int(b*beat*SR)
        bar=4*beat; ch=[(0,4,7),(0,4,7),(-1,2,4),(0,4,7),(3,5,7),(0,4,7),(-1,1,4),(0,4,7)]; j=0;k=0
        while j<tot-int(bar*SR)-SR:
            for d in ch[k%8]: s=tone(deg(d,R)/1,bar+.8,"pad",rng); x[j:j+len(s)]+=s[:tot-j]*.06
            j+=int(bar*SR); k+=1
    if name=="mus_klezmer":
        beat=.255; R=146.83*1.0
        A=[(4,2),(4,1),(5,1),(4,1),(2,1),(1,1),(2,1),(4,2),(2,2),(0,4),(7,2),(7,1),(8,1),(7,1),(6,1),(5,1),(4,1),(5,2),(4,1),(2,1),(4,4)]
        B=[(9,1),(8,1),(7,2),(8,1),(7,1),(6,2),(7,1),(6,1),(5,1),(4,1),(5,1),(4,1),(2,2),(1,1),(2,1),(4,1),(5,1),(4,1),(2,1),(1,1),(2,1),(0,2),(-1,2),(0,4)]
        mel=A+A+B+B+A; tot=int(sum(b for _,b in mel)*beat*SR)+SR; x=np.zeros(tot); i=0
        for r,(d,b) in enumerate(mel):
            v="clar" if r<len(A)*2 or r>=len(A)*2+len(B)*2 else "viol"; f=deg(d+7,R); s=tone(f,b*beat*.96,v,rng)
            if b>=2: g=int(.05*SR); s[:g]+=tone(f*1.06,.05,v,rng)[:g]*.6
            x[i:i+len(s)]+=s*(.30 if v=="clar" else .2); i+=int(b*beat*SR)
        q=0; j=0
        while j<tot-SR:
            f=deg((0,0,3,0,-1,0)[(q//8)%6],R)/2
            s=pluck(f if q%2==0 else f*2,.5,rng,.3,.99); x[j:j+len(s)]+=s*(.75 if q%2==0 else .0)
            if q%2: 
                for h in (0,2,4): s=pluck(deg(h+(0,0,3,0,-1,0)[(q//8)%6],R),.22,rng,.6,.97); x[j:j+len(s)]+=s*.22
            j+=int(beat*SR); q+=1
    save(name,rev(x,rng),.62,loop=0)
def sfx():
    rng=np.random.default_rng(3); E=lambda n,d:np.exp(-np.arange(n)/(d*SR))
    n=int(.42*SR); p=noise(n,1500,9000,rng)*np.abs(np.sin(np.pi*np.linspace(0,1,n)**.6))*(1+.6*np.sin(np.arange(n)/SR*2*np.pi*31)); save("sfx_page",p,.32)
    n=int(1.0*SR); t=np.arange(n)/SR; c=np.zeros(n)
    for k in range(34): i=int((.08+.5*(k/34)**1.1)*SR); L=400; c[i:i+L]+=np.sin(2*np.pi*(330+k*7)*np.arange(L)/SR)*np.exp(-np.arange(L)/60)*rng.uniform(.3,1)
    th=noise(n,50,240,rng)*np.where(t>.72,np.exp(-(t-.72)/.05),0); save("sfx_door",c*.5+th*3/np.abs(th).max()*.4,.45)
    n=int(.5*SR); s=noise(n,120,1400,rng)*E(n,.03); s[int(.09*SR):]+=(noise(n,200,1800,rng)*E(n,.02))[:n-int(.09*SR)]*.5; save("sfx_stone",s,.5)
    x=np.zeros(int(1.9*SR))
    for k,d in enumerate((0,4,7,9)): s=pluck(deg(d+7,146.83),1.4,rng,.6,.998); j=int(k*.13*SR); x[j:j+len(s)]+=s[:len(x)-j]
    save("sfx_understand",rev(x,rng,1.2,.3),.5)
    x=np.zeros(int(.9*SR)); 
    for k,d in enumerate((0,2)): s=pluck(deg(d+7,146.83),.7,rng,.5,.997); j=int(k*.09*SR); x[j:j+len(s)]+=s[:len(x)-j]
    save("sfx_find",x,.4)
    s=pluck(98,.5,rng,.2,.985); save("sfx_no",s,.32)
    n=int(1.3*SR); f=noise(n,600,5000,rng)*E(n,.09)+noise(n,200,900,rng)*np.linspace(0,1,n)*E(n,.5)*.8; save("sfx_match",f,.4)
    n=int(.09*SR); save("sfx_click",np.sin(2*np.pi*620*np.arange(n)/SR)*E(n,.012)+noise(n,800,3000,rng)*E(n,.006)*.3,.25)
    n=int(1.6*SR); w=noise(n,300,2500,rng)*np.sin(np.pi*np.linspace(0,1,n))**2; save("sfx_paper_open",w*(1+.5*np.sin(np.arange(n)/SR*2*np.pi*17)),.3)
def go(j): (amb if j.startswith("amb") else song if j.startswith("mus") else lambda _:sfx())(j); return j
if __name__=="__main__":
    J=["amb_forest","amb_village","amb_river","amb_room","amb_hall","amb_market","mus_memory","mus_klezmer","sfx"]
    with ProcessPoolExecutor(6) as ex: print(list(ex.map(go,[j for j in J if len(sys.argv)<2 or sys.argv[1] in j])))
