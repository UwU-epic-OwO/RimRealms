"""Generate the approach, main impact and secondary meteor sounds with Python 3 and FFmpeg."""
from array import array
from math import exp, sin, tanh, tau
from pathlib import Path
from random import Random
from subprocess import run

RATE = 44100
SOUNDS = Path(__file__).resolve().parents[1] / 'Sounds' / 'RimRealms'


def render(name, seconds):
    rng = Random(name)
    samples = array('f')
    slow = low = mid = high = crack = 0.
    for i in range(int(seconds * RATE)):
        t = i / RATE
        roll = rng.uniform(-1, 1)
        slow += .008 * (roll - slow)
        low += .025 * (roll - low)
        mid += .126 * (roll - mid)
        high += .52 * (roll - high)
        earth, air, grit = 15 * slow, 4 * (mid - low), 2 * (high - mid)
        if name == 'Infall':
            # Doppler sweeps in from several angles. No false hit if interrupted.
            u = t / seconds
            wind = .62 * earth + .53 * air + .13 * grit
            bend = 1 - exp(-3 * u)
            wind += .24 * sin(tau * (54 * t + 58 * bend))
            wind += .13 * sin(tau * (120 * t + 121 * bend))
            wind += .08 * sin(tau * (257 * t + 106 * bend))
            sample = wind * u ** 1.45
        else:
            # The scheduler plays each hit at the actual landing tick, even
            # after loading mid-swarm or when a blocked site is skipped.
            lead = name == 'Bombardment'
            pitch = (51 if lead else 79) * t + 7 * (1 - exp(-24 * t))
            thump = .93 * sin(tau * pitch) + .58 * earth
            snap = .78 * air + .93 * grit
            sample = (1.6 if lead else 1.18) * (thump * exp(-7.2 * t) + snap * exp(-34 * t))
            if lead:
                sample += (.54 * earth + .21 * air) * exp(-1.72 * t)
            else:
                sample += .33 * earth * exp(-5.4 * t)
            if t > .08 and rng.random() < .0012:
                crack = rng.uniform(.24, .85)
            crack *= .985
            if lead:
                sample += (crack * grit + .46 * earth + .23 * air) * exp(-1.9 * abs(t - .72))
            else:
                sample += .6 * crack * grit * exp(-5*t)
        scale = .89 if name == 'Infall' else .67
        samples.append(scale * tanh(.84 * sample) * min(1, t * 720, (seconds - t) * 7))
    run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '1',
         '-i', 'pipe:0', '-c:a', 'libvorbis', '-q:a', '5', str(SOUNDS / (name + '.ogg'))],
        input=samples.tobytes(), check=True)


if __name__ == '__main__':
    render('Infall', .94)
    render('Bombardment', 2.53)
    render('MeteorShard', .47)
