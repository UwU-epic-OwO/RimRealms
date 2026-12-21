"""Generate RimRealms' original one-shot effects with Python 3 and FFmpeg."""
from pathlib import Path
from math import sin, exp, pi, tanh
from array import array
import random
import subprocess
import sys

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
    if '--ultimate' in sys.argv and name not in ('Reap','Vision','Exhale','Forge'):
        return
    if '--clock' in sys.argv and name not in ('Still','Tick','Unwind','Pendulum'):
        return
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
for i in range(5):
    at = [0,.042,.088,.155,.315][i]
    air(at,2.3/(i+1),.085+i*.044,310,11000)
    air(at,5.8/(i+1),.35,47,500)
    note(at,48+i*7,.44/(i+1),.27,100)
for i in range(11):
    air(.11+i*.095,rng.uniform(.9,2.9),.21,32,170,.055)
finish('Thunder')

# Time Stop. An iron escapement hitting the wooden case in a long stone hall.
rng.seed(4718)
def hall():
    for ms,gain in [(71,.35),(103,-.26),(154,.24),(229,.19),(293,-.16)]:
        d=int(RATE*ms/1000)
        tail=0
        for i in range(d,len(mix)):
            tail+=.24*(mix[i-d]-tail)
            mix[i]+=gain*tail

def clock(at):
    air(at,1.6,.007,900,8200)
    air(at,2.2,.016,280,2200)
    air(at+.062,2.2,.009,640,6100)
    air(at+.065,3.8,.055,40,420)
    air(at+.076,1.2,.015,450,3200)
    for f,amp,tail in [(81,1.1,.12),(172,.94,.085),(258,.8,.047),(514,.46,.024),(1240,.34,.013)]:
        note(at+.064,f,amp,tail,12)
    for f in (316,644,918,2210):
        note(at,f,.42,.021)
    # The low sympathetic vibration hangs across the next beat.
    for f in (48,72,74,109,115):
        note(at+.03,f,.18,.72,0,.047)
    air(at+.04,1.4,.42,36,200,.06)

# Overlapping low swells under the first half of Time Stop.
begin(2.45)
for f in (41,61.6,82,86,122,129,164):
    note(0,f,.11,1.85,0,.52)
air(0,1.2,1.6,35,175,.43)
for i in range(len(mix)):
    mix[i]*=min(1,(len(mix)-i)/(.65*RATE))
finish('Pendulum')
rng.seed(4718)
begin(1.65)
clock(0)
hall()
finish('Tick')

begin(2.75)
# A tape motor winding backwards. The ratchet accelerates into the first lock.
length=int(.49*RATE)
air(0,2.5,.23,220,4600)
air(0,9,.38,40,390)
for i in range(14):
    air(.47*(i/14)**1.7,2.5,.009,400,5300)
mix[:length]=mix[:length][::-1]
for i in range(length):
    t=i/RATE
    u=i/length
    mix[i]*=min(1,t*24)
    phase=TAU*(265*t-200*t*t+1.4*sin(19*t))
    mix[i]+=(.45*sin(phase)+.26*sin(phase*1.037)+.18*sin(phase*2))*sin(pi*u)
clock(.48)
note(.48,39,1.48,.59,136)
air(.48,7,.33,25,280)
hall()
finish('Still')

begin(2.8)
air(0,4,.05,80,4200)
air(.03,9,.41,30,420)
note(0,41,1.4,.58,160)
for f in (55,82,109,116,163):
    note(.04,f,.32,.77,24,.12)
for i in range(8):
    air(.055+.008*i*i,1.7/(1+i*.4),.033,170,3500)
hall()
finish('Unwind')

# The blade hits at the end of the 54-tick sentence.
rng.seed(719)
begin(2.8)
for hz in (49,52,98,146,317,630):
    note(0,hz,.23,.65,12,.06)
air(0,3,.5,35,340,.09)
for i in range(7):
    air(.6+i*.042,.18+i*.39,.07,250,8400,.038)
note(.89,46,1.25,.45,180)
air(.9,6,.24,37,580)
for hz in (149,415,967,2262):
    note(.9,hz,.31,.34,-30)
hall()
finish('Reap')

begin(4.2)
for hz in (110,165,220,330,415):
    note(0,hz,.19,1.9,8,.36)
for i,hz in enumerate((880,1244,1318,1760,1244,880,660)):
    note(.14+i*.14,hz,.15,.74,-47,.033)
air(0,1,.8,350,3900,.44)
hall()
finish('Vision')

begin(2.3)
air(0,7,.43,45,410,.08)
air(.06,2.8,.31,170,3600,.105)
for i in range(9):
    note(i*.044,46+i*6,.37,.31,112,.023)
    air(.06*i,1.5,.06,150,7000)
hall()
finish('Exhale')

begin(2.1)
for i,at in enumerate((0,.24,.46,.67)):
    air(at,2.7,.032,380,7500)
    air(at,3,.071,65,820)
    note(at,97,1,.092,95)
    for f in (414,998,1506,2163):
        note(at,f*(1+.04*i),.21,.14 if i<3 else .47,8)
hall()
finish('Forge')
