"""Render original JumpDash electronic loops. Requires Python and NumPy."""
from argparse import ArgumentParser
from pathlib import Path
import wave

import numpy as np

RATE = 44100
BEAT = 60 / 138
BARS = 32
CHORDS = [(42, (54, 57, 61, 68)), (38, (54, 57, 61, 66)),
          (45, (55, 57, 61, 64)), (40, (54, 56, 59, 64)),
          (42, (54, 57, 61, 68)), (38, (54, 57, 62, 69)),
          (47, (54, 57, 62, 66)), (41, (53, 56, 59, 61))]
MOTIF = [(0, 73, 1.4), (1.5, 76, .4), (2, 78, 1.2), (3.5, 69, .36)]
ANSWER = [(0, 71, .6), (.75, 73, .5), (2, 68, 1.2), (3.5, 66, .34)]


def render(output, role):
    title = role == "title"
    lift = role == "lift"
    beat = BEAT * (2 if title else 1)
    frames = round(BARS * 4 * BEAT * RATE)
    mix = np.zeros((frames, 2), dtype=np.float32)
    rng = np.random.default_rng(20261124)

    def add(signal, where, pan=0):
        start = round(where * beat * RATE)
        first = min(len(signal), frames - start)
        levels = np.array([np.sqrt(1-pan), np.sqrt(1+pan)])
        mix[start:start+first] += signal[:first, None] * levels
        if first < len(signal):
            mix[:len(signal)-first] += signal[first:, None] * levels

    def tone(note, where, length, gain, color, pan=0):
        t = np.arange(round(length * beat * RATE)) / RATE
        hz = 440 * 2 ** ((note - 69) / 12)
        phase = 2 * np.pi * hz * t
        if color == "pad":
            sound = (.47*np.sin(phase) + .24*np.sin(phase*1.003)
                     + .20*np.sin(phase*.997) + .08*np.sin(2*phase))
            attack, release = .26, .3
        elif color == "bass":
            sound = np.sin(phase) + .26*np.sin(2*phase) + .10*np.sin(3*phase)*np.exp(-9*t)
            attack, release = .008, .043
        else:
            sound = (.68*np.sin(phase + .5*np.exp(-6*t)*np.sin(2*phase))
                     + .22*np.sin(2*phase)*np.exp(-5*t)
                     + .10*np.sin(phase*1.005))
            attack, release = .018, .13
        env = np.minimum(1, t/attack) * np.minimum(1, (t[-1]-t)/release)
        add(sound * env * gain, where, pan)

    def drum(kind, where, volume):
        t = np.arange(round(.24 * RATE)) / RATE
        if kind == "kick":
            signal = np.sin(2*np.pi*(43*t + 2.9*(1-np.exp(-34*t)))) * np.exp(-21*t)
        else:
            noise = np.diff(rng.uniform(-1, 1, len(t)+1))
            signal = noise * np.exp((-30 if kind == "snare" else -75)*t) * .55
            if kind == "snare":
                signal += .36*np.sin(2*np.pi*175*t)*np.exp(-36*t)
        signal *= np.minimum(1,t/.003) * np.minimum(1,(t[-1]-t)/.02)
        add(signal * volume, where, .18 if kind == "hat" else 0)

    for bar in range(BARS // 2 if title else BARS):
        start = bar * 4
        bass, chord = CHORDS[bar % len(CHORDS)]
        if not lift:
            for voice, note in enumerate(chord):
                tone(note, start, 4.18, .055 if title else .039, "pad", (voice-1.5)*.32)
            if title:
                tone(chord[-1]+12, start+1.5, 1.7, .16, "lead", -.24)
                if bar % 2 == 0:
                    tone(chord[-2]+12, start+3, 1.0, .09, "lead", .28)
                continue
            for onset in (0, .75, 1.5, 2, 3, 3.5):
                tone(bass-12 if onset != 3.5 else bass, start+onset, .46, .13, "bass")
            for onset in (0, 1.5, 2, 3.5):
                drum("kick", start+onset, .26 if onset in (0,2) else .19)
            for onset in (1,3):
                drum("snare", start+onset, .14)
            for index in range(8):
                drum("hat", start+.5*index, .040 if index%2 else .023)
            if bar % 4 in (0, 2):
                for onset, note, duration in MOTIF if bar%4 == 0 else ANSWER:
                    tone(note, start+onset, duration, .095, "lead", -.15)
        else:
            for index in range(8):
                note = chord[(index + index//3) % len(chord)] + (24 if index in (5,7) else 12)
                tone(note, start + index*.5 + .25, .29, .069, "lead", .16*(-1)**index)
            for onset in (1.25, 2.75, 3.75):
                drum("hat", start+onset, .063)
            for onset, note, duration in ANSWER if bar%4 == 1 else MOTIF if bar%4 == 3 else ():
                tone(note + 12, start+onset, duration, .075, "lead", .18)
            tone(chord[-1]+12, start+2, 1.95, .048, "pad", .2)
    dry = mix.copy()
    for seconds, amount in ((.089,.14),(.173,.09),(.271,.06)):
        mix += np.roll(dry[:, ::-1], round(RATE*seconds), axis=0) * amount
    mix -= np.mean(mix, axis=0)
    limit = {"title": .55, "ride": .75, "lift": .58}[role]
    mix *= limit / np.max(np.abs(mix))
    assert .01 < np.sqrt(np.mean(mix * mix)) and np.max(np.abs(mix)) < .9
    bridge = round(RATE * .005)
    mix[-bridge:] -= np.linspace(0,1,bridge)[:,None] * (mix[-1] - mix[0])
    with wave.open(str(output / f"music_ridgeline_{role}.wav"), "wb") as wav:
        wav.setparams((2, 2, RATE, 0, "NONE", ""))
        wav.writeframes(np.round(mix * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    parser = ArgumentParser()
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for track in ("title", "ride", "lift"):
        render(args.output, track)
