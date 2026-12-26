"""Original short cues for reactions and conditions. Run with Python and FFmpeg."""
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import array
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
RATE = 44100
# Duration, mix level. Keep repeated hits shorter and quieter than shield failure.
CUES = {
    'Aegis': (.72, 19), 'Repel': (.32, 16), 'Fracture': (.69, 22),
    'Mend': (.7, 18), 'Benediction': (.97, 20), 'Rush': (.64, 20),
    'Blight': (.69, 20), 'Drag': (.92, 20), 'Shackle': (.62, 21),
    'Sever': (.55, 22), 'Inspire': (1.18, 24), 'Discord': (.59, 19),
    'Flare': (.62, 20), 'Recover': (.81, 21),
    'Rebirth': (2.35, 28), 'Sprout': (1.17, 26), 'RaiseWall': (1.46, 29), 'Oracle': (1.44, 23)
}


def render(name, length):
    rng = Random(name)
    samples = array.array('f')
    low = band = 0.
    for i in range(round(RATE*length)):
        t = i / RATE
        x = rng.uniform(-1, 1)
        low += .016 * (x-low)
        band += .13 * (x-band)
        body, wind, grit = 8*low, 3*(band-low), x-band

        def voice(hz, decay, delay=0, bend=0):
            u = t-delay
            if u < 0:
                return 0
            return exp(-decay*u)*sin(2*pi*u*(hz + .5*bend*u))

        def attack(at, decay):
            return 0 if t < at else exp(-decay*(t-at))

        def pluck(hz, start):
            return (voice(hz, 4.6, start) + .49*voice(hz*2.002, 8, start) +
                    .23*voice(hz*3.004, 12, start) + .44*attack(start, 83)*wind)

        if name == 'Rebirth':
            breath = exp(-10*abs(t-.31))
            s = (.29*wind+.14*body)*breath + .13*breath*sin(2*pi*t*(150+126*t))
            for at, gain in ((.38, .84), (.56, .46)):
                s += gain*(voice(91, 14, at, -203)+.33*voice(55, 10, at)+.23*wind*attack(at, 66))
            for j,hz in enumerate((146.83, 220, 293.66, 369.99, 554.37, 880)):
                at = .4+.056*j
                s += (.32-.027*j)*(1-attack(at, 10))*(voice(hz, 1.8, at)+.67*voice(hz*1.005, 2.4, at))
        elif name == 'Sprout':
            # A rustle opens out into glassy overtones, with no repeated
            # transients that could be mistaken for nearby gunfire.
            rustle = (.22*wind+.042*grit)*(.7+.17*sin(33*t)+.13*sin(47*t))
            s = (.21*body+rustle)*exp(-5*abs(t-.29))*(1-exp(-17*t))
            for hz,at in ((440,.04), (659,.16), (1108,.33), (1318,.39)):
                s += .29*(1-attack(at, 21))*voice(hz, 5, at, 78)
        elif name == 'RaiseWall':
            s = .61*voice(130, 10, 0, -355)+(.45*wind+.14*grit)*exp(-37*t)
            s += (.43*body+.12*wind)*exp(-3.8*abs(t-.43))
            for j,at in enumerate((.029,.102,.28,.317,.54,.72,.83,.94)):
                s += exp(-1.4*at)*((.27*wind+.14*grit)*attack(at, 57)+.42*voice(82+j*21, 30, at, -478))
            s += .3*exp(-4*abs(t-.48))*sin(2*pi*(44+22*t)*t)
            s += .85*voice(89, 8, .68, -121)+.24*voice(174, 10, .69)+.36*wind*attack(.68, 32)
        elif name == 'Oracle':
            s = .18*wind*exp(-8*abs(t-.18))+.25*voice(230, 3, 0, 348)
            for hz in (329.63,493.88,698.46):
                s += .26*voice(hz, 3.1, .18)+.13*voice(hz*2.01, 4.6, .23)
            s += .19*pluck(1318.51,.36)+.16*pluck(987.77,.59)
        elif name == 'Inspire':
            s = .45*pluck(293.66, 0)+.41*pluck(440, .11)+.43*pluck(587.33, .205)+.3*pluck(739.99, .375)
        elif name == 'Discord':
            s = .52*pluck(391, 0)-.41*pluck(415, .04)+.42*voice(276, 7, .075, -583)+wind*.57*attack(.12, 19)
        elif name == 'Aegis':
            s = .38*voice(159, 5, 0, 520)+.32*voice(317, 5, .03, 394)+.28*voice(783, 5, .12)
            s += .24*voice(1175, 6, .13)+.5*wind*exp(-17*abs(t-.12))
        elif name == 'Repel':
            s = (.97*body+.86*wind)*exp(-t*33)+.98*voice(142, 18, 0, -471)+.37*voice(775, 16)+.21*voice(1173, 14)
        elif name == 'Fracture':
            s = (.83*wind+.56*grit)*exp(-t*11)+voice(155, 8, 0, -280)
            for j,f in enumerate((1872, 1083, 1373, 2032, 765, 897)):
                s += .17*voice(f, 11, .009*j*j, -210)
        elif name == 'Shackle':
            s = .59*voice(92, 10)+.29*wind*exp(-10*t)
            for start in (0, .05, .157):
                s += (.8*grit+.7*wind)*attack(start, 48)+.26*voice(711, 19, start)+.22*voice(1723, 15, start)+.14*voice(3037, 14, start)
            s += .5*voice(188, 16, .157, -352)
        elif name == 'Drag':
            s = .4*voice(247, 3, 0, -213)+.22*voice(163, 3, 0, -149)
            for j,at in enumerate((0, .09, .22, .42, .73)):
                s += (body+.56*wind)*attack(at, 46)+.24*voice(913-154*j, 43, at)+.22*voice(1773-90*j, 39, at)
        elif name == 'Sever':
            s = .54*voice(520, 8, 0, -1200)+.27*voice(736, 6, .02, -1130)
            s += (.9*grit+.85*body)*attack(.094, 35)+.73*voice(136, 11, .094, -227)
        elif name == 'Blight':
            s = .37*voice(124, 5, 0, -96)+.31*voice(131, 4, .03, -86)+.25*voice(308, 5, .12, -341)
            s += (.7*body+.3*wind)*exp(-10*abs(t-.13))
        elif name == 'Rush':
            s = (wind*.46+body*.72)*exp(-10*abs(t-.145))+.32*voice(155, 5, 0, 384)
            s += .26*voice(587, 8, .15, 521)+.43*voice(88, 7, .152)
        elif name == 'Recover':
            s = .81*voice(83, 14, 0, -130)+.53*voice(62, 13, .15)+(.63*wind+.49*body)*exp(-8*abs(t-.26))
            s += .21*voice(220, 6, .21, 143)
        elif name == 'Flare':
            s = (.72*wind+.78*body)*exp(-17*t)+.52*voice(146, 8)+.28*voice(588, 6)+.21*voice(1176, 8, .022)
        else:
            s = .32*voice(294, 4)+.24*voice(440, 5, .045)+.26*voice(587, 4, .086)
            s += .18*wind*exp(-11*abs(t-.12))
            if name == 'Benediction':
                s += .22*voice(740, 4, .165)+.13*voice(1176, 5, .215)+.22*voice(147, 4)
            else:
                s += .29*voice(196, 6, .03, 171)
        # Diffuse early reflections soften the attack. Derive them only from
        # this sound's own waveform and leave headroom for simultaneous spells.
        damped = .79*tanh(s)*min(1, t*690, (length-t)*24)
        for delay, weight in ((941,.18),(1327,-.16),(2039,.14),(3517,.1)):
            if i>=delay:
                damped += samples[i-delay]*weight
        samples.append(damped*min(1,(length-t)*25))
    dest = ROOT/'Sounds'/'RimRealms'/(name+'.ogg')
    if name in ('Rebirth', 'Sprout', 'RaiseWall', 'Oracle'):
        gain = .72/max(map(abs,samples))
        samples = array.array('f',(x*gain for x in samples))
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(RATE),'-ac','1',
                    '-i','pipe:0','-c:a','libvorbis','-q:a','5',str(dest)],input=samples.tobytes(),check=True)


if __name__ == '__main__':
    defs = ['<?xml version="1.0" encoding="utf-8"?>','<Defs>']
    for key, (duration, volume) in CUES.items():
        if len(sys.argv)==1 or key in sys.argv[1:]:
            render(key, duration)
        defs.append(f'''  <SoundDef>
    <defName>RimRealms_{key}</defName>
    <context>MapOnly</context>
    <maxSimultaneous>3</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>RimRealms/{key}</clipPath></li></grains>
        <volumeRange>{volume}~{volume}</volumeRange>
        <distRange>0~32</distRange>
      </li>
    </subSounds>
  </SoundDef>''')
    (ROOT/'Defs'/'RimRealms_StatusSounds.xml').write_text('\n'.join(defs+['</Defs>', '']),encoding='utf8')
