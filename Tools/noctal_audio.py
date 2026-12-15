"""Original Noctal score & effects. Run from project root with numpy, scipy, soundfile."""
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt, fftconvolve

out = Path("Assets/Resources/NoctalAudio")
out.mkdir(exist_ok=True, parents=True)
R = 44100
rng = np.random.default_rng(734)
sin, exp, pi = np.sin, np.exp, np.pi

def time(d):
    return np.arange(round(R*d))/R

def noise(t, low, high):
    x = sosfilt(butter(2, [low,high], 'band', fs=R, output='sos'), rng.normal(size=len(t)))
    return x / x.std()

def env(t, a, decay):
    return (1-exp(-t/a))*exp(-t/decay)*np.minimum(1,(t[-1]-t)/.025)

def tone(t, f, end=None, a=.002, decay=.2, color=.2):
    p = 2*pi*(f*t if end is None else end*t+(f-end)*.055*(1-exp(-t/.055)))
    return (sin(p)+color*sin(2.01*p)+color*.45*sin(4.13*p))*env(t,a,decay)

def freq(n):
    return 440*2**((n-69)/12)

def save(name, x, music=False):
    assert np.isfinite(x).all() and np.max(abs(x)) > 0
    x = x / np.max(abs(x)) * (.72 if music else .64)
    if music:
        with sf.SoundFile(out/(name+'.ogg'),'w',R,2) as stream:
            for i in range(0,len(x),4096):
                stream.write(x[i:i+4096])
    else:
        sf.write(out/(name+'.wav'),x,R)

def fx(name,d,f,end,low,high,air,attack=.002,color=.25):
    t=time(d)
    save(name,tone(t,f,end,attack,d/5,color)+air*noise(t,low,high)*env(t,attack,d/7))

# Transients: initial and resting pitch, noise band, air level, attack and overtone mix
fx('Step',.15,175,77,600,4100,.55)
fx('Land',.32,155,51,160,2600,.54)
fx('Jump',.26,144,535,850,4200,.28,.017)
fx('Dash',.36,470,78,400,2400,1.9,.045)
fx('Blade',.31,1200,184,1400,7200,2.2,.035)
fx('Claw',.25,480,94,400,4100,.77,.012,.85)
fx('Morph',.88,64,183,120,1350,.72,.105,1)
fx('Charge',.27,212,880,2300,4800,.16,.08)
fx('Hit',.24,290,65,190,4900,.52,.001,.72)
fx('Hurt',.59,300,69,90,860,.35,.005,.93)
fx('Fallen',.73,329,48,120,1800,.79,.014,.64)
fx('Guard',.45,1260,1130,3300,8100,.39,.001,1)
fx('Warning',.41,105,316,800,1700,.25,.052,.8)
fx('Lunge',.33,323,60,230,1500,1,.032)
fx('Shot',.44,1024,121,790,3900,.36)
fx('Quake',1.1,160,43,60,560,.8,.002,.68)
fx('Unseal',1.34,62,94,150,1600,1.15,.1)
fx('Mist',.85,726,146,1100,6000,1.7,.12)
t=time(2)
save('Beam',sum(sin(2*pi*f*t) for f in (220,222,330,440,661))*(.76+.18*sin(8*pi*t)))

def chime(name,notes,delay,length):
    x=time(length+len(notes)*delay)*0
    for i,n in enumerate(notes):
        start=round(i*delay*R)
        t=time(length)
        x[start:start+len(t)]+=tone(t,freq(n),a=.006,decay=length/5,color=.38)
    save(name,x)

chime('Energy',[81,88],.07,.55)
chime('Health',[69,74,78],.105,.88)
chime('Anima',[62,69,74,77,81],.135,1.7)
chime('Weak',[74,69,81],.11,.94)
chime('Select',[74,81],.048,.24)
chime('Pause',[69,62],.084,.42)
chime('Death',[57,53,50,38],.29,2.35)
chime('Victory',[50,57,62,65,69,76,74],.215,3.1)

# A circular stereo mix carries instrument releases and the room across the loop.
def score(name,bpm,roots,melody,drive):
    beat=60/bpm
    mix=np.zeros((round(64*beat*R),2))
    def put(b,x,gain,pan=0):
        k=round(b*beat*R)%len(mix)
        y=x[:,None]*gain*np.sqrt([1-pan,1+pan])
        n=min(len(y),len(mix)-k)
        mix[k:k+n]+=y[:n]
        mix[:len(y)-n]+=y[n:]
    for bar in range(16):
        b=bar*4
        root=roots[bar%len(roots)]
        t=time(beat*5)
        for i,n in enumerate([root,root+12,root+19]):
            p=2*pi*freq(n)*t
            put(b,(sin(p)+.43*sin(p*1.005)+.19*sin(3*p))*abs(np.sin(pi*t/t[-1]))**1.3,
                [.42,.24,.18][i],(i-1)*.35)
        for j in ([0,1.5,2.5,3.5] if drive>=2 else [0,1.5,3]):
            t=time(1.7)
            n=root+([12,19,24,19] if drive>=2 else [24,31,31,36])[int(j)]
            put(b+j,tone(t,freq(n),decay=.36,color=.43),.32 if j==0 else .2,rng.uniform(-.5,.5))
        if drive:
            for j in ([0,1.5,2,3.25,3.5] if drive==3 else [0,1.5,2.75] if drive==2 else [0,2.5]):
                t=time(.68)
                f=56 if j in (0,2) else 98
                put(b+j,tone(t,2.9*f,f,decay=.145,color=.44)+noise(t,200,1400)*env(t,.001,.03)*.33,
                    (.75 if j==0 else .42)*drive**.4)
            for j in range(8):
                t=time(.13)
                put(b+j*.5+.014,noise(t,4200,9600)*env(t,.006,.023),(.073 if j%2 else .029)*drive,.44)
        if bar%4!=3:
            for j,n in enumerate(melody[bar%len(melody)]):
                if not n: continue
                d=[1.32,.48,1.72][j]*beat
                t=time(d)
                p=2*pi*freq(n)*t+.097*sin(31*t)+.94*exp(-t/.042)
                flute=(sin(p)+.14*sin(2*p)+.08*sin(3*p)+.055*noise(t,920,4400))*abs(np.sin(pi*t/t[-1]))**.65
                put(b+[.25,1.62,2.19][j],flute,.31 if bar<8 else .37,-.17)
        if bar%4 in (2,3):
            for j,n in enumerate([74,81,86,88] if bar<8 else [89,86,81,76]):
                put(b+1+j*.75,tone(time(2),freq(n),decay=.41,color=.31),.13,(-1)**j*.6)
    for channel in range(2):
        t=time(2.8)
        ir=noise(t,240,4800)*env(t,.055,.49)
        wet=fftconvolve(mix[:,channel],ir/np.linalg.norm(ir))
        mix[:,channel]+=.12*wet[:len(mix)]
        mix[:len(wet)-len(mix),channel]+=.12*wet[len(mix):]
    save(name,np.tanh(mix*.76),True)

score('Moon',72,[38,34,41,36,38,41,36,33],[[69,72,74],[77,76,74],[72,0,69],[],[65,69,76],[77,81,79],[76,72,67],[]],0)
score('Temple',84,[38,36,34,33,38,41,43,36],[[62,65,69],[67,69,72],[74,0,65],[],[74,72,69],[65,67,69],[70,69,67],[]],1)
score('Light',80,[41,36,38,34,41,43,38,36],[[77,79,81],[79,76,72],[74,77,76],[],[69,72,77],[79,81,82],[81,76,74],[]],0)
score('Hunt',112,[38,38,36,34,38,41,39,33],[[62,0,69],[74,72,69],[67,63,60],[],[69,70,69],[65,69,72],[70,67,63],[]],2)
score('Eclipse',132,[38,39,38,33,34,36,39,33],[[62,63,69],[70,67,63],[62,0,50],[],[74,77,70],[72,67,63],[75,74,70],[]],3)



