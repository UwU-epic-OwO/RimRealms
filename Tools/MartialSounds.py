"""Generate original positional combat sounds. Requires Python 3 and FFmpeg."""
from pathlib import Path
import array
from math import exp, sin, pi, tanh
from random import Random
import subprocess

ROOT = Path(__file__).resolve().parents[1]
RATE = 44100
# Length and mix level. Repeated contacts stay quieter than deliberate reactions.
CUES = dict(Slip=(.44, 27), Bind=(.72, 30), Turn=(.47, 28), Ambush=(.49, 24),
            Hammer=(.59, 29), Roar=(1.21, 30), Flurry=(.32, 20))


def sound(name, length):
    samples = array.array('f')
    random = Random(name)
    low = middle = upper = 0.
    for i in range(int(length * RATE)):
        x = random.uniform(-1, 1)
        low += (x - low) * .023
        middle += (x - middle) * .12
        upper += (x - upper) * .57
        air, fizz, body = 3 * (middle-low), upper-middle, 8 * low
        t = i / RATE
        def note(f): return sin(2*pi*f*t)
        def gust(peak, width): return exp(-((t-peak)/width)**2)
        def knock(delay, size):
            d = t-delay
            if d <= 0: return 0
            return (sin(2*pi*(size+145*exp(-50*d))*d)+.73*body+.25*fizz)*exp(-23*d)*min(1,900*d)
        if name == 'Slip':
            # Cutting air followed by a breath in the opposite direction.
            s = (air+.36*body+.11*note(870-895*t))*gust(.054,.032)
            s += (.49*air+.75*body+.16*note(314-391*t))*gust(.151,.085)
        elif name == 'Bind':
            s = 1.4*knock(.009,155)+(.93*air+fizz)*exp(-66*t)
            for f, decay, gain in [(931,9,.24),(1347,6,.19),(2013,11,.18),(3458,19,.14),(4611,26,.13)]:
                s += gain*note(f)*exp(-decay*t)
        elif name == 'Turn':
            s = .64*knock(.006,229)+.44*air*exp(-18*t)
            s += (air+.18*note(570+2300*t)+.16*note(1340+860*t))*gust(.09,.066)
            s += .13*note(1937)*exp(-9*t)
        elif name == 'Ambush':
            s = .83*knock(.056,105)+(.6*air+.57*fizz)*gust(.05,.044)
            s += .16*note(1750-1920*t)*gust(.081,.048)+.7*body*exp(-9*t)
        elif name == 'Hammer':
            s = 1.05*knock(.018,71)+.64*knock(.082,84)+.86*(body+.59*air)*exp(-8*t)
            s += .9*note(48+68*exp(-11*t))*exp(-6*t)
        elif name == 'Roar':
            s = knock(.05,76)+knock(.18,64)*.61
            pulse = 1+.12*note(13)+.05*note(33)
            s += (body+.37*air+.54*note(77-19*t)+.19*note(148-32*t))*pulse*gust(.28,.39)
        else:
            s = .71*knock(.012,165)+.72*knock(.076,192)+knock(.149,113)+air*.35*gust(.1,.09)
        samples.append(tanh(s)*min(1,t*870,(length-t)*18))
    dest = ROOT/'Sounds'/'RimRealms'/(name+'.ogg')
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(RATE),'-ac','1','-i','pipe:0',
                    '-c:a','libvorbis','-q:a','5',str(dest)],input=samples.tobytes(),check=True)


if __name__ == '__main__':
    defs = ['<?xml version="1.0" encoding="utf-8"?>','<Defs>']
    for name, (length, volume) in CUES.items():
        sound(name, length)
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
    (ROOT/'Defs'/'RimRealms_MartialSounds.xml').write_text('\n'.join(defs+['</Defs>', '']),encoding='utf8')
