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


def babble(male, success, rhythm=None, seed=None):
    rng = random.Random(600 + 31 * male + success if seed is None else seed)
    # Uneven syllables grouped like a short spoken phrase, with a held final vowel.
    if rhythm is None:
        rhythm = [.10, .075, .13, .085, .115, .08, .105, .19] if success else [.11, .075, .145, .09, .13, .21]
    result = [0.] * int(.03 * RATE)
    vowels = [(700, 1220), (420, 1760), (330, 870), (520, 1040), (470, 2050)]
    phase = 0.
    breath = jitter = 0.
    for n, beat in enumerate(rhythm):
        vowel = vowels[(n * 3 + male) % len(vowels)]
        next_vowel = vowels[(n * 3 + male + 1) % len(vowels)]
        base = (175 if male else 265) * rng.uniform(.94, 1.06)
        contour = (1 + .20 * n / len(rhythm)) if success else (1.16 - .23 * n / len(rhythm))
        duration = beat * (1.08 if male else 1.) * rng.uniform(.94, 1.06)
        emphasis = rng.uniform(.76, 1.)
        nasal = n % 3 == 1
        for i in range(int(duration * RATE)):
            t = i / RATE
            u = t / duration
            # Slow pitch inflection and tiny irregularities replace the old 22 Hz robotic warble.
            jitter = .985 * jitter + .015 * rng.uniform(-1, 1)
            glide = .10 * math.sin(math.pi*u) + ((.09 if success else -.17) * u if n==len(rhythm)-1 else -.035*u)
            frequency = base * contour * (1 + glide + .012*math.sin(2*math.pi*4.7*t) + .035*jitter)
            phase += frequency / RATE
            # Moving vowel resonances and soft m/b/d-like onsets keep the syllables connected.
            shift = (1.08 if not male else .96)
            f1 = (vowel[0] + (next_vowel[0]-vowel[0]) * u*.24) * shift
            f2 = (vowel[1] + (next_vowel[1]-vowel[1]) * u*.24) * shift
            voiced = 0.
            for h in range(1, 20):
                hz = h * frequency
                weight = (.38 / h + math.exp(-((hz-f1)/190)**2)
                          + .42 * math.exp(-((hz-f2)/290)**2)) / h**.85
                if nasal: weight *= .55 + .45*min(1., t/.035)
                voiced += weight * math.sin(2*math.pi*h*phase + .12*h)
            envelope = math.sin(math.pi*.5*min(1., t/.016)) * math.sin(math.pi*.5*min(1., (duration-t)/.028))
            breath = .65 * breath + .35 * rng.uniform(-1, 1)
            aspiration = breath * (.025 + .10*math.exp(-t*110))
            result.append((voiced * .26 + aspiration) * envelope * emphasis * (1-.14*u))
        gap = rng.uniform(.008, .024) + (.095 if n==2 else 0)
        result += [0.] * int(gap * RATE)
    result += [0.] * int(.04*RATE)
    return result


def order_chime():
    """Reuse KitchenOpening's original two-note arrival chime for all orders."""
    samples = []
    for i in range(RATE):
        t = i / RATE
        local = t if t < .38 else t - .38
        frequency = 880 if t < .38 else 659.25
        samples.append(math.sin(2*math.pi*frequency*local) * math.exp(-local*7) * min(1,local*100) * .18)
    return samples


def knock(double=False):
    """Dry wooden taps; the animation uses one tap per contact, other callers use a pair."""
    rng = random.Random(1407)
    starts = (0., .24) if double else (0.,)
    duration = starts[-1] + .15
    samples = []
    body = 0.
    for i in range(int(duration*RATE)):
        t=i/RATE
        body=.45*body+.55*rng.uniform(-1,1)
        value=0.
        for start in starts:
            dt=t-start
            if 0 <= dt < .15:
                attack=min(1.,dt/.0015)
                value += attack*(.65*math.sin(2*math.pi*320*dt)*math.exp(-dt*62)
                    + .22*math.sin(2*math.pi*770*dt)*math.exp(-dt*100)
                    + body*.55*math.exp(-dt*145)) * min(1.,(.15-dt)/.02)
        samples.append(value)
    return samples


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
    import sys
    if '--stage3' in sys.argv:
        write('stage3-question', babble(True, True, [.16, .12, .21, .24], 301), .45)
        write('stage3-resistance', babble(True, False, [.13, .19, .11, .16, .18, .24], 302), .45)
        write('stage3-reveal', babble(True, False, [.13, .10, .16, .15, .12, .20, .13, .18, .12, .11, .17, .12, .21, .25], 303), .45)
        print('Generated 3 stage 3 character dialogue clips (no playback).')
        sys.exit(0)
    for male in (False, True):
        for success in (False, True):
            write(('male-' if male else 'female-') + ('success' if success else 'failure'),
                  babble(male, success), .45)
    definitions = {
        '15-bell': (.85, [(0, 784, 7), (.27, 622, 7)], .02),
        '16-handoff': (.32, [(0, 160, 17), (.07, 240, 22)], 3.8),
        '17-door-close': (.25, [(0, 95, 24), (.06, 320, 55)], 1.4),
        '18-drink-pickup': (.22, [(0, 620, 24), (.055, 940, 30)], .4),
        '19-food-pickup': (.18, [(0, 330, 30), (.035, 510, 35)], .8),
        '20-discard': (.24, [(0, 115, 24), (.06, 160, 40)], 2.8),
    }
    for name, (duration, events, noise) in definitions.items():
        write(name, foley(duration, events, noise), .35)
    write('14-knock', knock(double=True), .65)
    write('21-knock-tap', knock(), .65)
    chime = order_chime()
    write('22-order-arrived', chime, max(abs(x) for x in chime))
    print('Generated 4 NPC babble clips and 9 interaction effects (no playback).')
