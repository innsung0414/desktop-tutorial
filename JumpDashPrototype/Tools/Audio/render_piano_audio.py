"""Render the JumpDash ride etude and coin sound, or the quiet title prelude.

Requires numpy/scipy/soundfile. Piano samples: Alexander Holm, Salamander Grand
Piano V3, CC BY 3.0, https://github.com/sfzinstruments/SalamanderGrandPiano.
Only individual v8 samples are used; no third-party melody or SFZ code is used.
"""
from pathlib import Path
import argparse
import concurrent.futures
import hashlib
import json
import urllib.parse
import urllib.request
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

SR = 44100
BPM = 150
BARS = 32
UPSTREAM = "https://raw.githubusercontent.com/sfzinstruments/SalamanderGrandPiano/master/"


def render(samples_dir: Path, output_dir: Path, title=False):
    bpm = 75 if title else BPM
    bars = 16 if title else BARS
    beat_seconds = 60 / bpm
    samples_dir.mkdir(parents=True, exist_ok=True)
    output_dir.mkdir(parents=True, exist_ok=True)
    # Sampled in minor thirds; every note is transposed at most two semitones.
    names = [(f"{name}{octave}v8.flac", 12 * (octave + 1) + pc)
             for octave in range(2, 6)
             for name, pc in [("C", 0), ("D#", 3), ("F#", 6), ("A", 9)]]
    names += [("C6v8.flac", 84)]

    def fetch(item):
        name, midi = item
        path = samples_dir / name
        if not path.exists():
            url = UPSTREAM + "Samples/" + urllib.parse.quote(name)
            with urllib.request.urlopen(url, timeout=60) as response:
                path.write_bytes(response.read())
        audio, rate = sf.read(path, dtype="float32", always_2d=True)
        if rate != SR:
            audio = resample_poly(audio, SR, rate).astype(np.float32)
        onset = np.flatnonzero(np.max(np.abs(audio), axis=1) > .0015)
        if len(onset):
            audio = audio[max(0, int(onset[0]) - 40):]
        return midi, audio[:, :2]

    with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:
        bank = dict(pool.map(fetch, names))
    license_url = UPSTREAM + "LICENSE"
    if not (samples_dir / "LICENSE.txt").exists():
        with urllib.request.urlopen(license_url, timeout=30) as response:
            (samples_dir / "LICENSE.txt").write_bytes(response.read())
    (samples_dir / "SOURCE.txt").write_text(
        "Salamander Grand Piano V3 by Alexander Holm\n"
        "https://github.com/sfzinstruments/SalamanderGrandPiano\n"
        "Samples licensed CC BY 3.0: https://creativecommons.org/licenses/by/3.0/\n"
        "Selected v8 samples, resampled/pitch-shifted/enveloped for a new original composition.\n",
        encoding="utf-8")

    frames = round(SR * bars * 4 * beat_seconds)
    mix = np.zeros((frames, 2), dtype=np.float32)
    cache = {}
    rng = np.random.default_rng(20261120)

    def play(midi, beat, gate, velocity):
        key = (midi, round(gate, 3))
        if key not in cache:
            nearest = min(bank, key=lambda n: abs(n - midi))
            sample = bank[nearest]
            ratio = 2 ** ((midi - nearest) / 12)
            count = round((gate * beat_seconds + .22) * SR)
            positions = np.arange(count, dtype=np.float64) * ratio
            axis = np.arange(len(sample))
            note = np.stack([np.interp(positions, axis, sample[:, c], right=0)
                             for c in range(2)], axis=1).astype(np.float32)
            # Natural hammer attack is retained; release models the damper.
            release = min(round(.2 * SR), count)
            note[-release:] *= np.linspace(1, 0, release, dtype=np.float32)[:, None] ** 2
            note[:44] *= np.linspace(0, 1, 44, dtype=np.float32)[:, None]
            cache[key] = note
        note = cache[key] * velocity
        start = round(beat * beat_seconds * SR) % frames
        end = min(frames, start + len(note))
        mix[start:end] += note[:end-start]
        if end-start < len(note):
            mix[:len(note)-(end-start)] += note[end-start:]

    # D-minor etude: clear melody, moving left-hand broken chords and cadences.
    chords = [
        (38, [62,65,69]), (45,[61,64,69]), (46,[62,65,70]), (41,[60,65,69]),
        (43,[62,67,70]), (38,[62,65,69]), (45,[61,64,67]), (45,[61,64,69]),
    ]
    theme = [
        [74,77,81,79,77,76,74,72], [73,76,81,79,76,73,69,73],
        [74,77,82,81,79,77,74,77], [72,76,81,79,77,76,72,69],
        [70,74,79,77,74,72,70,74], [69,74,77,81,79,77,76,74],
        [73,76,79,81,79,76,73,71], [69,73,76,79,81,79,76,73],
    ]
    middle = [
        [77,81,84,81,79,77,76,74], [76,79,82,79,77,76,74,72],
        [77,81,82,81,77,74,70,74], [76,79,81,79,76,72,69,72],
        [79,82,86,84,82,81,79,77], [77,81,86,84,81,77,74,72],
        [76,79,85,83,81,79,76,73], [76,73,69,73,76,79,81,85],
    ]
    note_events = []
    for bar in range(bars):
        root, triad = chords[bar % 8]
        if title:
            # Half-time prelude: open fifths underneath fragments of the ride theme.
            play(root + 12, bar * 4, 2.8, .43)
            play(triad[2] - 12, bar * 4 + 1.5, 1.8, .27)
            voice = theme[bar % 8]
            phrase = [(0, voice[0], 1.65), (2, voice[4], 1.3)]
            if bar % 4 == 3:
                phrase = [(0, voice[2], 2.75)]
            elif bar >= 8:
                phrase.append((3.5, voice[-1], .47))
            for onset, midi, duration in phrase:
                play(midi - 12, bar * 4 + onset, duration, .58)
            continue
        melody = (middle if 8 <= bar < 16 or 24 <= bar < 28 else theme)[bar % 8]
        if bar >= 28:
            melody = theme[bar % 8]
        for step, midi in enumerate(melody):
            accent = 1.0 if step in (0,4) else .87
            velocity = (.84 if bar < 16 else .9) * accent * rng.uniform(.94,1.02)
            # Slightly longer phrase endings, regular pulse suitable for a runner.
            play(midi, bar*4 + step*.5, .43 if step < 7 else .48, velocity)
            note_events.append([bar*4+step*.5,midi,.43,float(velocity)])
        pattern = [root,triad[2]-12,triad[0]-12,triad[1]-12,
                   root+12,triad[2]-12,triad[0]-12,triad[1]-12]
        for step, midi in enumerate(pattern):
            play(midi, bar*4 + step*.5, .44, .57 if step%4==0 else .38)
        for beat in (0,2):
            for midi in triad:
                play(midi, bar*4 + beat, .85, .22)
    # Small room reflections; circular convolution preserves the repeated tail.
    dry = mix.copy()
    for delay, amount in [(0.031,.095),(.053,.07),(.087,.055),(.137,.038),(.193,.027)]:
        mix += np.roll(dry[:, ::-1], round(delay*SR), axis=0) * amount
    mix -= np.mean(mix, axis=0)
    mix *= (.65 if title else .83) / max(float(np.max(np.abs(mix))), .001)
    # Join the final room tail to the initial sample over 6 ms, without a gap.
    bridge = round(.006 * SR)
    mix[-bridge:] -= np.linspace(0, 1, bridge, dtype=np.float32)[:, None] * (mix[-1] - mix[0])
    if title:
        sf.write(output_dir / "music_piano_title.wav", mix, SR, subtype="PCM_16")
        return
    sf.write(output_dir / "music_piano_classical.wav", mix, SR, subtype="PCM_16")

    # A short, bright metallic coin tick, distinct from the longer powerup chime.
    t = np.arange(round(SR*.14)) / SR
    coin = np.zeros_like(t)
    for at, freq, amp in [(0,1396.91,.8),(.038,2093.0,.55)]:
        u = np.maximum(t-at,0)
        env = (1-np.exp(-u/.0008))*np.exp(-u/.025)*(t>=at)
        coin += amp * env * (np.sin(2*np.pi*freq*u) + .22*np.sin(2*np.pi*freq*2.76*u))
    coin[-250:] *= np.linspace(1,0,250)
    coin *= .68 / np.max(np.abs(coin))
    stereo = np.column_stack([coin,coin])
    sf.write(output_dir / "sfx_coin.wav", stereo, SR, subtype="PCM_16")
    report = {}
    for name in ["music_piano_classical.wav","sfx_coin.wav"]:
        audio, sr = sf.read(output_dir/name, always_2d=True)
        report[name] = {"seconds":len(audio)/sr,"sample_rate":sr,"channels":audio.shape[1],
                        "rms":float(np.sqrt(np.mean(audio**2))),"peak":float(np.max(np.abs(audio))),
                        "sha256":hashlib.sha256((output_dir/name).read_bytes()).hexdigest()}
        assert np.sqrt(np.mean(audio**2)) > .01, name + " is silent"
        assert np.max(np.abs(audio)) < .99, name + " clips"
    report["music_piano_classical.wav"]["loop_boundary_delta"] = float(np.max(np.abs(mix[-1]-mix[0])))
    (output_dir/"audio-review.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
    (output_dir/"piano-score.json").write_text(json.dumps({"title":"JumpDash Snow Etude","bpm":BPM,"bars":BARS,"key":"D minor","melody":note_events},indent=2),encoding="utf-8")
    print(json.dumps(report,indent=2))


if __name__ == "__main__":
    p=argparse.ArgumentParser()
    p.add_argument("--samples",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    p.add_argument("--title", action="store_true", help="render only the quiet title prelude")
    a=p.parse_args()
    render(a.samples,a.output,a.title)
