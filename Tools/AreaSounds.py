"""Rebuild the six original mono spell cues with Python 3 and FFmpeg."""
from pathlib import Path
from random import Random
from math import sin, exp, pi, tanh
import subprocess, array

RATE=44100
def cue(name, length):
    rng=Random(name)
    samples=array.array('f')
    lo=mid=high=crackle=0.
    for i in range(int(length*RATE)):
        t=i/RATE
        u=t/length
        x=rng.uniform(-1,1)
        lo+=(x-lo)*.022
        mid+=(x-mid)*.11
        high+=(x-high)*.48
        bass=lo*8
        air=(mid-lo)*3
        hiss=high-mid
        def tone(f):return sin(2*pi*t*f)
        def sweep(f,g):return tone(f+(g-f)*u*.5)
        if name=='Gale':
            s=(bass*.8+air*.24+sweep(45,130)*.3+sweep(87,210)*.1)*u**1.4
        elif name=='FireStorm':
            if rng.random()<.0018:crackle=rng.uniform(.25,1)
            crackle*=.986
            roll=.73+.16*tone(2.7)+.11*tone(4.25)
            s=(.81*bass+.44*air+.09*hiss)*roll+crackle*hiss+.17*sweep(71,36)
            s=s*(1-u**1.5)+1.5*exp(-t*8)*(tone(50+70*exp(-t*10))+.52*air)
        elif name=='Descent':
            s=(.26*sweep(1330,118)+.18*sweep(730,80)+.38*air+.6*bass)*u**1.6
        elif name=='FlameStrike':
            s=(tone(52+114*exp(-t*17))*1.7+.46*tone(97)+.7*bass)*exp(-t*3.6)
            s+=(1.1*hiss+1.2*air)*exp(-t*16)+(.91*bass+.3*air)*exp(-t*2)
            for delay in (.083,.173,.26):
                if t>delay:s+=(.45*air+.7*bass)*exp(-9*(t-delay))
            s+=.11*(tone(330)+tone(660.8)+tone(997))*exp(-t*2.6)
        elif name=='Dawn':
            s=(.28*tone(196)+.19*tone(392)+.13*tone(588.7)+.1*tone(784)+.13*sweep(145,392)+.11*air)*u**1.1
        else:
            s=(.86*hiss+air+.87*bass)*exp(-14*t)+1.4*tone(65+90*exp(-12*t))*exp(-5*t)
            s+=(.4*air+.3*bass)*exp(-2*t)
            for j,f in enumerate((196,392,394,588,786,985,1176,1574,2371)):
                s+=tone(f)*(.32/(1+j*.28))*exp(-t*(1.65+j*.12))
        samples.append(tanh(s*1.16)*min(1,t*420,(length-t)*13))
    dest=Path(__file__).resolve().parents[1]/'Sounds'/'RimRealms'/(name+'.ogg')
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(RATE),'-ac','1','-i','pipe:0',
                    '-c:a','libvorbis','-q:a','5',str(dest)],input=samples.tobytes(),check=True)
if __name__=='__main__':
    # At normal speed the 60/120-tick casts finish inside the last 77 ms of fade.
    for n,d in [('Gale',1.04),('FireStorm',2.15),('Descent',2.04),('FlameStrike',1.86),('Dawn',2.04),('Sunburst',2.24)]:
        cue(n,d)
