"""Generate RimRealms' original one-shot effects with Python 3 and FFmpeg."""
from pathlib import Path
from math import sin, exp, pi, tanh
from array import array
import random
import subprocess

RATE = 44100
TAU = 2*pi
rng = random.Random(61431)
dest = Path(__file__).resolve().parents[1]/'Sounds'/'RimRealms'
dest.mkdir(parents=True, exist_ok=True)

def begin(seconds):
    global mix
    mix = [0.0]*int(RATE*seconds)

def note(start,hz,amplitude,decay,glide=0,attack=.002):
    first = int(start*RATE)
    phase = rng.random()*TAU
    for i in range(first,len(mix)):
        t = (i-first)/RATE
        phase += TAU*(hz+glide*exp(-t*12))/RATE
        mix[i] += sin(phase)*amplitude*min(t/attack,1)*exp(-t/decay)

def air(start,amplitude,decay,low,high,attack=.001):
    # Subtract two low-pass bands to keep the crack and low rumble distinct.
    a,b = 0.,0.
    fast,slow = (1-exp(-TAU*f/RATE) for f in (high,low))
    first = int(start*RATE)
    for i in range(first,len(mix)):
        t = (i-first)/RATE
        v = rng.uniform(-1,1)
        a += fast*(v-a)
        b += slow*(v-b)
        mix[i] += (a-b)*amplitude*min(t/attack,1)*exp(-t/decay)

def glass(at,f,gain,tail):
    for ratio,volume in [(1,1),(2.003,.42),(2.72,.22),(4.12,.085)]:
        note(at,f*ratio,gain*volume,tail/ratio,6*ratio)

def finish(name):
    data = array('h',(int(29500*tanh(v)*min(1,(len(mix)-i)/2300)) for i,v in enumerate(mix)))
    subprocess.run(['ffmpeg','-v','error','-y','-f','s16le','-ar',str(RATE),'-ac','1','-i','pipe:0',
                    '-c:a','libvorbis','-q:a','6',str(dest/(name+'.ogg'))], input=data.tobytes(),check=True)

begin(1.6)
air(0,.66,.2,470,5400,.05)
for i,hz in enumerate([587.33,880,1174.66,1760,2349.32]):
    glass(.045+i*.052,hz,.29-i*.036,.38)
    note(.04+i*.052,hz*.992,.08,.34,-75)
finish('Refraction')

begin(2.2)
air(0,1.4,.37,200,2800,.085)
note(0,147,.43,.37,145)
for i in range(15):
    glass(rng.uniform(.08,.52),rng.choice([440,659,880,1318,1760])*(1+rng.random()*.02),.105,.36)
glass(.32,293.66,.36,.61)
finish('IceDouble')

begin(2.25)
air(0,1,.24,80,5500)
note(0,49,.98,.4,140)
for f in [220,329.63,440.8,660.3]:
    glass(.028,f,.23,.83)
    note(.08,f*.99,.2,.48,110,.12)
finish('Still')

begin(.35)
air(0,1.1,.017,900,8600)
note(0,1330,.33,.024,320)
note(.008,620,.4,.057,-60)
finish('Tick')

begin(2.25)
for i in range(5):
    at = [0,.042,.088,.155,.315][i]
    air(at,2.3/(i+1),.085+i*.044,310,11000)
    air(at,5.8/(i+1),.35,47,500)
    note(at,48+i*7,.44/(i+1),.27,100)
for i in range(11):
    air(.11+i*.095,rng.uniform(.9,2.9),.21,32,170,.055)
finish('Thunder')
