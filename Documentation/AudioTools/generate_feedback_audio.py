"""Original small gameplay foley. Run from repo root; never plays audio.
Leaves chosen C4/I4, NPC voices and BGM unchanged.
"""
from generate_character_audio import write, foley, RATE, ROOT
import math
import random

DEFINITIONS = {
    '23-cooking-ready': (.30, [(0, 660, 22), (.105, 880, 24)], .03, .23),
    '24-tray-place': (.16, [(0, 180, 45), (.025, 280, 55)], 1.6, .26),
    '25-food-deposit': (.17, [(0, 210, 36), (.04, 145, 45)], 2.2, .24),
    '26-bag-open': (.32, [(0, 160, 19), (.08, 240, 30), (.16, 180, 30)], 8., .26),
    '27-time-warning': (.35, [(0, 930, 30), (.16, 740, 30)], .05, .26),
    '28-tutorial-step': (.22, [(0, 630, 35), (.07, 840, 32)], .02, .19),
    '29-door-open': (.32, [(0, 540, 50), (.075, 120, 19)], 2.4, .25),
    '34-menu-open': (.14, [(0, 250, 38)], 1.6, .20),
}

def shoe_step(outdoor=False, seed=180):
    """Rubber sole heel/toe contact and a short scuff; noise, without pitched oscillators."""
    rng = random.Random(seed)
    low = mid = previous = 0.
    samples = []
    for i in range(int(.24 * RATE)):
        t = i / RATE
        noise = rng.uniform(-1, 1)
        low += .025 * (noise - low)
        mid += .26 * (noise - mid)
        high = noise - mid
        value = 0.
        for start, weight, decay in [(0., 1., 49), (.061, .56, 64)]:
            dt = t - start
            if dt >= 0:
                envelope = min(1., dt / .002) * math.exp(-dt * decay)
                value += (low * 6.5 + mid * (1.1 if outdoor else 1.6) + high * .12) * envelope * weight
        scuff = max(0., 1. - abs(t - .105) / .065)
        value += (mid - low) * scuff * (.24 if outdoor else .10)
        # Light smoothing removes a sharp synthetic edge without a resonant ringing tail.
        previous += .65 * (value - previous)
        samples.append(previous * min(1., (.24 - t) / .025))
    return samples

def write_steps():
    write('30-step-kitchen', shoe_step(False, 180), .14)
    write('31-step-outdoor', shoe_step(True, 181), .14)
    write('32-npc-step', shoe_step(False, 182), .11)

def warning_pulses(notes):
    """Band-limited chiptune pulses with smooth attacks and releases."""
    samples = [0.] * round(max(start + duration for start, duration, *_ in notes) * RATE)
    for start, duration, frequency, bend, duty, volume in notes:
        phase = 0.
        for i in range(round(duration * RATE)):
            t = i / RATE
            phase += (frequency + bend * (t / duration)**2) / RATE
            pulse = sum(
                math.sin(math.pi * harmonic * duty) / harmonic *
                math.cos(2 * math.pi * harmonic * (phase - duty / 2))
                for harmonic in range(1, 6)
            )
            envelope = min(1., t / .003, (duration - t) / .022)**1.4
            samples[round(start * RATE) + i] = (.68 * pulse + .32 * math.sin(2 * math.pi * phase)) * envelope * volume
    return samples


def write_time_warning():
    directory = ROOT.parents[2] / 'Audio/Resources/Audio/CookAndRun'
    # Note onset, length, pitch (Hz), pitch bend (Hz), pulse duty, relative volume.
    notes = [(0., .10, 965, -30, .48, 1.), (.13, .16, 645, -42, .46, .9)]
    write('40-time-warning-30s', warning_pulses(notes), .32, directory=directory, preserve_gain=True)


if __name__ == '__main__':
    write_steps()
    for name, (duration, events, noise, peak) in DEFINITIONS.items():
        write(name, foley(duration, events, noise), peak)
    # A soft, short engine rev, not a loop or a music track.
    samples = []
    phase = 0.
    for i in range(int(.65 * RATE)):
        t = i / RATE
        phase += (55 + 85 * t) / RATE
        envelope = min(1, t / .035) * max(0, 1 - t / .65)**1.4
        samples.append((math.sin(2*math.pi*phase) + .3*math.sin(6*math.pi*phase)) * envelope)
    write('33-departure', samples, .19)
    write_time_warning()
    print('Generated 13 gameplay cues without playback.')
