"""Generate the two original Meteor Swarm sounds with Python 3 and FFmpeg."""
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
            sample = (.54 * earth + .21 * air) * exp(-1.72 * t)
            # Match MeteorPattern.Sites at regular simulation speed.
            for tick, gain, base in ((0, 1.6, 51), (8, .95, 76), (12, .82, 104),
                                     (21, 1.19, 63), (26, .93, 86),
                                     (37, 1.23, 50), (43, 1.05, 72)):
                dt = t - tick / 60
                if dt < 0 or dt > 1.3:
                    continue
                pitch = base * dt + 7 * (1 - exp(-24 * dt))
                thump = .93 * sin(tau * pitch) + .58 * earth
                snap = .78 * air + .93 * grit
                sample += gain * (thump * exp(-7.2 * dt) + snap * exp(-34 * dt))
            if t > .3 and rng.random() < .0012:
                crack = rng.uniform(.24, .85)
            crack *= .985
            sample += (crack * grit + .46 * earth + .23 * air) * exp(-1.9 * abs(t - .72))
        scale = .89 if name == 'Infall' else .67
        samples.append(scale * tanh(.84 * sample) * min(1, t * 720, (seconds - t) * 7))
    run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '1',
         '-i', 'pipe:0', '-c:a', 'libvorbis', '-q:a', '5', str(SOUNDS / (name + '.ogg'))],
        input=samples.tobytes(), check=True)


if __name__ == '__main__':
    render('Infall', .94)
    render('Bombardment', 2.53)
