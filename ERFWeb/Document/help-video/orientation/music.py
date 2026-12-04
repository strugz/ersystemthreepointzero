"""Writes an upbeat background track from synthesized tones and noise (no samples, so no licence to track).
python music.py <seconds> <out.wav>. make_video.py calls make() and adds room echo and level with ffmpeg.
112 bpm, D major I-V-vi-IV, one chord per bar: pad, 8th-note pluck arpeggio, pulsing bass, kick, clap and hats.
The first two bars are pad and pluck only, bass and hats join in bar 3, the full beat from bar 5."""
import sys, wave
import numpy as np

SR = 44100
BPM = 112
BEAT = 60 / BPM
BAR = 4 * BEAT
# D, A, Bm, G (MIDI): chord tones and bass root
CHORDS = [([62, 66, 69], 50), ([61, 64, 69], 45), ([62, 66, 71], 47), ([62, 67, 71], 43)]
ARP = [0, 1, 2, 1, 0, 2, 1, 2]
rng = np.random.default_rng(7)


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def add(out, start, sig, left=0.5):
    a = int(start * SR)
    if a >= out.shape[1]:
        return
    sig = sig[: out.shape[1] - a]
    out[0, a:a + len(sig)] += sig * (1 - left) * 2
    out[1, a:a + len(sig)] += sig * left * 2


def tone(m, length, decay, harm=(1, 0.5, 0.25)):
    t = np.arange(int(length * SR)) / SR
    s = sum(h * np.sin(2 * np.pi * hz(m) * (i + 1) * t) for i, h in enumerate(harm))
    return s * np.exp(-t * decay) * np.minimum(1, t / 0.004)


def make(seconds, path):
    n = int((seconds + 1) * SR)
    out = np.zeros((2, n))
    t_kick = np.arange(int(0.25 * SR)) / SR
    kick = np.sin(2 * np.pi * np.cumsum(45 + 90 * np.exp(-t_kick * 30)) / SR) * np.exp(-t_kick * 14)
    hat = np.diff(rng.standard_normal(int(0.06 * SR) + 1)) * np.exp(-np.arange(int(0.06 * SR)) / SR * 60)
    clap_noise = rng.standard_normal(int(0.2 * SR))
    clap = (clap_noise - np.convolve(clap_noise, np.ones(12) / 12, "same")) * np.exp(-np.arange(len(clap_noise)) / SR * 22)
    bar = 0
    while bar * BAR < seconds + 1:
        notes, root = CHORDS[bar % len(CHORDS)]
        t0 = bar * BAR
        pad = sum(tone(m, BAR + 0.3, 0.4, (1, 0.3, 0.15, 0.08)) for m in notes)
        add(out, t0, 0.10 * pad)
        for j in range(8):
            m = notes[ARP[j]] + 12
            add(out, t0 + j * BEAT / 2, 0.22 * tone(m, 0.5, 7), 0.3 if j % 2 else 0.7)
        if bar >= 2:
            for j in range(8):
                add(out, t0 + j * BEAT / 2, 0.30 * tone(root, 0.3, 9, (1, 0.6, 0.3)))
                if j % 2:
                    add(out, t0 + j * BEAT / 2, 0.10 * hat, 0.6)
        if bar >= 4:
            for b in range(4):
                add(out, t0 + b * BEAT, 0.55 * kick)
                if b % 2:
                    add(out, t0 + b * BEAT, 0.16 * clap, 0.45)
        bar += 1
    out /= np.abs(out).max() / 0.8
    pcm = (out.T * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


if __name__ == "__main__":
    make(float(sys.argv[1]), sys.argv[2])
