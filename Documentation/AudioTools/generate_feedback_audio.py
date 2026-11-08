"""Original small gameplay foley. Run from repo root; never plays audio.
Leaves chosen C4/I4, NPC voices and BGM unchanged.
"""
from generate_character_audio import write, foley, RATE
import math

DEFINITIONS = {
    '23-cooking-ready': (.30, [(0, 660, 22), (.105, 880, 24)], .03, .23),
    '24-tray-place': (.16, [(0, 180, 45), (.025, 280, 55)], 1.6, .26),
    '25-food-deposit': (.17, [(0, 210, 36), (.04, 145, 45)], 2.2, .24),
    '26-bag-open': (.32, [(0, 160, 19), (.08, 240, 30), (.16, 180, 30)], 8., .26),
    '27-time-warning': (.35, [(0, 930, 30), (.16, 740, 30)], .05, .26),
    '28-tutorial-step': (.22, [(0, 630, 35), (.07, 840, 32)], .02, .19),
    '29-door-open': (.32, [(0, 540, 50), (.075, 120, 19)], 2.4, .25),
    '30-step-kitchen': (.12, [(0, 155, 48)], 2.5, .12),
    '31-step-outdoor': (.14, [(0, 90, 40), (.03, 160, 55)], 5., .13),
    '32-npc-step': (.12, [(0, 115, 45)], 2., .10),
    '34-menu-open': (.14, [(0, 250, 38)], 1.6, .20),
}

if __name__ == '__main__':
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
    print('Generated 12 gameplay cues without playback.')
