"""Original deterministic NPC babble and foley; no recordings, TTS or game samples.
Run from repository root. Does not play audio or modify BGM, C4 or I4.
"""
import math
import random
import struct
import uuid
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / 'Assets/Resources/Audio/CookAndRun'
RATE = 32000


def write(name, samples, peak=.48):
    scale = peak / max(.001, max(abs(x) for x in samples))
    with wave.open(str(ROOT / (name + '.wav')), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        out.writeframes(struct.pack('<' + 'h' * len(samples),
                                    *(round(x * scale * 32767) for x in samples)))
    meta = ROOT / (name + '.wav.meta')
    if not meta.exists():
        template = (ROOT / '01-click.wav.meta').read_text()
        import re
        content = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, template)
        meta.write_text('\n'.join(line.rstrip() for line in content.splitlines()) + '\n')


def babble(male, success):
    rng = random.Random(600 + 31 * male + success)
    syllables = 10 if success else 8
    syllable = .112 if male else .103
    gap = .028 if success else .018
    result = [0.] * int(.03 * RATE)
    vowels = [(750, 1200), (440, 1800), (320, 850), (520, 1050)]
    for n in range(syllables):
        f1, f2 = vowels[(n * 3 + male) % len(vowels)]
        base = (190 if male else 295) * rng.uniform(.90, 1.12)
        contour = (1 + .28 * n / syllables) if success else (1.22 - .32 * n / syllables)
        phase = 0.
        duration = syllable * (1.5 if n == syllables-1 else 1.)
        for i in range(int(duration * RATE)):
            t = i / RATE
            u = t / duration
            frequency = base * contour * (1 + .055 * math.sin(2*math.pi*22*t))
            phase += frequency / RATE
            # Short voiced ba/bo/be-like bursts with changing formants, not pitched TTS.
            voiced = 0.
            for h in range(1, 15):
                hz = h * frequency
                weight = (.12 / h + math.exp(-((hz-f1)/240)**2)
                          + .48 * math.exp(-((hz-f2)/350)**2)) / h**.4
                voiced += weight * math.sin(2*math.pi*h*phase)
            envelope = min(1., t/.009) * min(1., (duration-t)/.017)
            pop = rng.uniform(-1, 1) * math.exp(-t*350) * .20
            result.append((voiced * .23 + pop) * envelope * (1-.17*u))
        result += [0.] * int((gap + (.06 if n == syllables//2 else 0)) * RATE)
    result += [0.] * int(.04*RATE)
    return result


def foley(duration, events, noise=.0, frequency=180):
    rng = random.Random(79)
    samples = []
    filtered = 0.
    for i in range(int(duration*RATE)):
        t=i/RATE
        filtered=.72*filtered+.28*rng.uniform(-1,1)
        value=0.
        for start, pitch, decay in events:
            dt=t-start
            if dt>=0:
                value += (math.sin(2*math.pi*pitch*dt)*.65
                          + math.sin(2*math.pi*pitch*1.47*dt)*.2
                          + filtered*noise) * math.exp(-dt*decay)*min(1,dt/.002)
        samples.append(value * min(1., (duration-t)/.02))
    return samples


if __name__ == '__main__':
    for male in (False, True):
        for success in (False, True):
            write(('male-' if male else 'female-') + ('success' if success else 'failure'),
                  babble(male, success), .45)
    definitions = {
        '14-knock': (.14, [(0, 155, 38)], 1.2),
        '15-bell': (.85, [(0, 784, 7), (.27, 622, 7)], .02),
        '16-handoff': (.32, [(0, 160, 17), (.07, 240, 22)], 3.8),
        '17-door-close': (.25, [(0, 95, 24), (.06, 320, 55)], 1.4),
        '18-drink-pickup': (.22, [(0, 620, 24), (.055, 940, 30)], .4),
        '19-food-pickup': (.18, [(0, 330, 30), (.035, 510, 35)], .8),
        '20-discard': (.24, [(0, 115, 24), (.06, 160, 40)], 2.8),
    }
    for name, (duration, events, noise) in definitions.items():
        write(name, foley(duration, events, noise), .35)
    print('Generated 4 NPC babble clips and 7 interaction effects (no playback).')
