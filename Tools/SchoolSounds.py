"""Synthesize short map-local spell cues from deterministic noise and partials."""
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import array
import subprocess

ROOT = Path(__file__).resolve().parents[1]
RATE = 44100
# Spatial mixing leaves room for simultaneous actions and signature spells.
SOUNDS = {'Gather': (.37, 13), 'Unravel': (.43, 20), 'Temper': (.76, 23),
          'Unfold': (.71, 23), 'Glimpse': (.87, 21), 'Undertone': (.85, 23),
          'Volley': (.55, 22), 'Rend': (.92, 26), 'Knell': (1.31, 22), 'Voltage': (.54, 22)}


def render(name, length):
    # Transient-heavy ray cues can overshoot full scale after Vorbis decoding.
    # Reserve headroom before encoding, independent of crowd attenuation.
    headroom = .72 if name in ('Volley', 'Rend', 'Knell', 'Voltage') else 1.
    rng = Random(name)
    low = high = 0.
    samples = array.array('f')
    for i in range(int(RATE*length)):
        t = i/RATE
        x = rng.uniform(-1,1)
        low += .029*(x-low)
        high += .22*(x-high)
        wind = 2.8*(high-low)
        rumble = 7*low

        def wave(f, bend=0, d=t):
            return sin(2*pi*(f+.5*bend*d)*d)

        def voice(f, decay, delay=0, bend=0):
            d = t-delay
            if d < 0:
                return 0.
            return min(1,100*d)*exp(-decay*d)*wave(f,bend,d)

        def breath(center, width):
            return exp(-((t-center)/width)**2)

        if name == 'Gather':
            value = (.17*wind+.31*rumble+.15*wave(217,288)+.12*wave(435,576))*breath(.171,.124)
            value += .098*voice(1193,8,.07,147)+.09*voice(1782,10,.14,-38)
        elif name == 'Unravel':
            value = (.21*wind+.41*rumble)*breath(.104,.129)+.21*voice(391,9,0,-647)+.22*voice(189,7,.015,-161)
        elif name == 'Temper':
            value = (.42*wind+rumble)*exp(-22*t)+.52*voice(167,6)+.27*voice(668,7,.016)+.11*voice(1351,11,.053)
            value += .15*voice(951,8,.113)+.14*voice(334,5,.071)
        elif name == 'Unfold':
            value = (.66*rumble+.46*wind)*breath(.094,.083)+.32*voice(106,6,.035,135)
            value += .34*voice(262,5,.03)+.21*voice(392,5,.078)+.15*voice(524,7,.134)
        elif name == 'Glimpse':
            value = .32*wind*breath(.11,.09)+.32*voice(523,5)+.19*voice(1055,7,.023)
            value += .3*voice(782,5,.07)+.14*voice(784,4,.08)+.27*voice(261,6,.055)
        elif name == 'Volley':
            # A fan of tuned glass strikes, with a single shared bass impulse.
            value = .48*voice(137,12,0,-274) + .5*rumble*breath(.04,.04)
            for n, pitch in enumerate((523, 784, 1047)):
                start = .043*n
                value += .26*voice(pitch,10,start,-365) + .19*voice(2.03*pitch,28,start)
                value += .36*wind*breath(start+.016,.019)
        elif name == 'Rend':
            # Short, tearing downward sweep, disintegrating into fine grit.
            value = .57*voice(146,6,0,-123) + .7*rumble*breath(.09,.12)
            value += .36*voice(713,11,0,-2005)+.21*voice(1197,12,.012,-3170)
            value += .79*wind*exp(-4.6*t)*(.65+.35*wave(37,-21)) + .32*x*exp(-12*t)
        elif name == 'Knell':
            # Inharmonic, beating partials keep the bell distinct from healing.
            value = .51*wind*exp(-47*t)+.79*rumble*exp(-21*t)
            value += .34*voice(131,3)+.19*voice(133,4)+.31*voice(261,2.8)
            value += .18*voice(309,3.2)+.24*voice(524,4)+.13*voice(713,5)+.13*voice(1102,8)
        elif name == 'Voltage':
            value = .5*voice(109,10,0,-165)+.29*voice(387,17,0,-1195)
            value += (.34*x+.59*wind)*(breath(.02,.023)+.65*breath(.086,.016)+.37*breath(.15,.023))
            value += .7*rumble*breath(.07,.13)
        else:
            value = (.63*rumble+.23*wind)*breath(.16,.14)+.38*voice(169,4,0,-89)
            value += .27*voice(153,4,.05,-68)+.32*voice(73,5,.029,8)+.21*voice(470,9,.18,-326)
        samples.append(headroom*tanh(value)*min(1,420*t,17*(length-t)))

    dest = ROOT/'Sounds'/'RimRealms'/(name+'.ogg')
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(RATE),'-ac','1',
                    '-i','pipe:0','-c:a','libvorbis','-q:a','5',str(dest)],input=samples.tobytes(),check=True)


if __name__ == '__main__':
    defs = ['<?xml version="1.0" encoding="utf-8"?>','<Defs>']
    for name, (length, volume) in SOUNDS.items():
        render(name, length)
        defs.append(f'''  <SoundDef>
    <defName>RimRealms_{name}</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>RimRealms/{name}</clipPath></li></grains>
        <volumeRange>{volume}~{volume}</volumeRange>
        <distRange>0~35</distRange>
      </li>
    </subSounds>
  </SoundDef>''')
    (ROOT/'Defs'/'RimRealms_SchoolSounds.xml').write_text('\n'.join(defs+['</Defs>', '']),encoding='utf8')
