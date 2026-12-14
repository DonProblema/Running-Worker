"""Generates the original HUD and sound assets in Assets/ (heart sprite, collect and extra-life sounds).

Usage: python3 tools/generate_assets.py Assets
Requires numpy and Pillow. Output is deterministic, so regenerating does not change the files.
"""
import sys, wave
import numpy as np
from PIL import Image

root = sys.argv[1]

# Heart: implicit curve (x^2 + y^2 - 1)^3 - x^2 y^3 <= 0, supersampled for smooth edges, white for tinting.
size, ss = 128, 4
n = size * ss
xs = (np.arange(n) + 0.5) / n * 2.6 - 1.3
ys = 1.25 - (np.arange(n) + 0.5) / n * 2.6
x, y = np.meshgrid(xs, ys)
inside = ((x**2 + y**2 - 1) ** 3 - x**2 * y**3) <= 0
alpha = inside.reshape(size, ss, size, ss).mean(axis=(1, 3))
img = np.zeros((size, size, 4), dtype=np.uint8)
img[..., :3] = 255
img[..., 3] = (alpha * 255).round().astype(np.uint8)
Image.fromarray(img, "RGBA").save(f"{root}/UI/Heart.png", optimize=True)

def write_wav(path, samples, rate=44100):
    data = (np.clip(samples, -1, 1) * 32767 * 0.9).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate); w.writeframes(data.tobytes())

def tone(freqs, durations, rate=44100, shape="square"):
    out = []
    phase = 0.0
    for f, d in zip(freqs, durations):
        t = np.arange(int(rate * d))
        inst = phase + 2 * np.pi * f * t / rate
        wave_ = np.sign(np.sin(inst)) * 0.35 + np.sin(inst) * 0.35 if shape == "square" else np.sin(inst)
        env = np.minimum(1, t / (rate * 0.004)) * np.exp(-t / (rate * d * 0.8))
        out.append(wave_ * env)
        phase = inst[-1] + 2 * np.pi * f / rate
    return np.concatenate(out)

# Collect: quick rising two-note blip. Extra life: major arpeggio.
write_wav(f"{root}/Audio/Collect.wav", tone([988, 1319], [0.05, 0.09]))
write_wav(f"{root}/Audio/ExtraLife.wav", tone([523, 659, 784, 1047], [0.07, 0.07, 0.07, 0.22]))
