"""Generates the Recycling minigame's self-made retro audio (RECYCLING_GAME_RULES.md §10).

Usage:  python generate_audio.py [output_dir]
Default output: ../Audio (next to this Tools~ folder). Standard library only; deterministic output.
Writes mono 22.05 kHz 16-bit WAV files.
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 22050
RNG = random.Random(1234)


# ---------------------------------------------------------------- primitives
def midi(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def osc(kind, phase):
    p = phase % 1.0
    if kind == "sine":
        return math.sin(2 * math.pi * p)
    if kind == "square":
        return 1.0 if p < 0.5 else -1.0
    if kind == "pulse":  # 25 % duty, thinner chiptune sound
        return 1.0 if p < 0.25 else -1.0
    if kind == "triangle":
        return 4 * abs(p - 0.5) - 1
    raise ValueError(kind)


def tone(freq, dur, kind="square", vol=0.5, attack=0.005, release=0.05, freq_end=None, vibrato=0.0):
    """One note with a linear attack/release envelope and an optional pitch slide."""
    n = int(dur * RATE)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / RATE
        f = freq if freq_end is None else freq + (freq_end - freq) * (i / max(1, n - 1))
        if vibrato:
            f *= 1 + vibrato * math.sin(2 * math.pi * 6 * t)
        phase += f / RATE
        env = min(1.0, t / attack) if attack > 0 else 1.0
        if t > dur - release:
            env *= max(0.0, (dur - t) / release)
        out.append(osc(kind, phase) * env * vol)
    return out


def noise(dur, vol=0.3, decay=30.0):
    n = int(dur * RATE)
    return [RNG.uniform(-1, 1) * vol * math.exp(-decay * i / RATE) for i in range(n)]


def silence(dur):
    return [0.0] * int(dur * RATE)


def concat(*parts):
    out = []
    for p in parts:
        out.extend(p)
    return out


def mix_into(buf, part, start_sample):
    for i, s in enumerate(part):
        j = start_sample + i
        if j >= len(buf):
            break
        buf[j] += s


def mix(*parts):
    out = [0.0] * max(len(p) for p in parts)
    for p in parts:
        mix_into(out, p, 0)
    return out


def decay(samples, rate):
    return [s * math.exp(-rate * i / RATE) for i, s in enumerate(samples)]


def normalize(samples, peak):
    m = max(1e-9, max(abs(s) for s in samples))
    return [s * peak / m for s in samples]


def write(path, samples):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s)) * 32767)) for s in samples))


# ---------------------------------------------------------------- sound effects
def sfx_correct():
    return concat(tone(midi(76), 0.07, "pulse", 0.5), tone(midi(81), 0.14, "pulse", 0.5, release=0.1))


def sfx_combo():
    return concat(tone(midi(84), 0.05, "square", 0.4), tone(midi(88), 0.05, "square", 0.4),
                  tone(midi(91), 0.16, "square", 0.4, release=0.12))


def sfx_wrong():
    buzz = tone(110, 0.32, "square", 0.5, release=0.08, freq_end=75)
    return mix(buzz, noise(0.32, 0.12, decay=8))


def sfx_pantti():
    click = noise(0.02, 0.4, decay=200)
    ka = tone(midi(83), 0.06, "square", 0.45)
    ching = decay(mix(tone(midi(88), 0.35, "sine", 0.6), tone(midi(100), 0.35, "pulse", 0.15)), 9)
    return concat(click, ka, ching)


def sfx_drop():
    return mix(decay(tone(160, 0.14, "sine", 0.9, freq_end=55, release=0.03), 25), noise(0.05, 0.2, decay=80))


def sfx_click():
    return decay(tone(1200, 0.03, "square", 0.35, release=0.01), 120)


def knock():
    return mix(decay(tone(190, 0.09, "sine", 0.9, freq_end=120, release=0.02), 40), noise(0.04, 0.5, decay=150))


def sfx_knock():
    return concat(knock(), silence(0.09), knock(), silence(0.05))


def jingle_win():
    notes = [72, 76, 79, 84]
    run = concat(*[tone(midi(n), 0.11, "pulse", 0.45, release=0.03) for n in notes])
    chord = mix(*[tone(midi(n), 0.42, "triangle", 0.35, release=0.3) for n in (72, 76, 79, 84)])
    return concat(run, chord)


def jingle_lose():
    notes = [67, 66, 65]
    steps = concat(*[tone(midi(n), 0.18, "square", 0.4, release=0.04) for n in notes])
    last = tone(midi(64), 0.42, "square", 0.4, release=0.3, vibrato=0.02)
    return concat(steps, last)


# ---------------------------------------------------------------- music
def music_loop():
    bpm = 120
    beat = 60 / bpm                     # 0.5 s
    bar = 4 * beat                      # 2 s
    bars = 8                            # 16 s loop
    total = int(bars * bar * RATE)
    buf = [0.0] * total

    chords = [60, 57, 53, 55] * 2       # C  Am  F  G  (roots, octave 4)
    melody = [
        [76, 79, 84, 79, 76, 79, 81, 79],
        [76, 81, 84, 81, 76, 81, 83, 81],
        [77, 81, 84, 81, 77, 81, 79, 77],
        [74, 79, 83, 79, 74, 79, 81, 83],
        [84, 83, 79, 76, 79, 81, 79, 76],
        [81, 79, 76, 72, 76, 77, 76, 72],
        [77, 76, 77, 81, 84, 81, 79, 77],
        [83, 81, 79, 77, 76, 74, 72, 74],
    ]

    for b in range(bars):
        bar_start = b * bar
        root = chords[b]
        # bass: root / octave, quarter notes
        for q in range(4):
            note = root - 12 if q % 2 == 0 else root
            mix_into(buf, tone(midi(note), beat * 0.9, "square", 0.16, release=0.05),
                     int((bar_start + q * beat) * RATE))
        # lead: eighth notes
        for e, note in enumerate(melody[b]):
            mix_into(buf, tone(midi(note), beat / 2 * 0.85, "pulse", 0.12, release=0.04),
                     int((bar_start + e * beat / 2) * RATE))
        # drums: kick on 1 and 3, hat on every eighth
        for q in (0, 2):
            kick = decay(tone(110, 0.15, "sine", 0.6, freq_end=45, release=0.02), 18)
            mix_into(buf, kick, int((bar_start + q * beat) * RATE))
        for e in range(8):
            mix_into(buf, noise(0.03, 0.08 if e % 2 else 0.05, decay=160),
                     int((bar_start + e * beat / 2) * RATE))
    return buf


# ---------------------------------------------------------------- main
def main():
    here = os.path.dirname(os.path.abspath(__file__))
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, "..", "Audio")
    os.makedirs(out_dir, exist_ok=True)

    clips = {
        "sfx_correct": (sfx_correct, 0.8),
        "sfx_combo": (sfx_combo, 0.8),
        "sfx_wrong": (sfx_wrong, 0.7),
        "sfx_pantti": (sfx_pantti, 0.85),
        "sfx_drop": (sfx_drop, 0.7),
        "sfx_click": (sfx_click, 0.5),
        "sfx_knock": (sfx_knock, 0.9),
        "jingle_win": (jingle_win, 0.8),
        "jingle_lose": (jingle_lose, 0.7),
        "music_loop": (music_loop, 0.6),
    }
    for name, (make, peak) in clips.items():
        samples = normalize(make(), peak)
        path = os.path.join(out_dir, name + ".wav")
        write(path, samples)
        print(f"{name}.wav  {len(samples) / RATE:.2f} s")


if __name__ == "__main__":
    main()
