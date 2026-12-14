"""Generates the original assets in Assets/: heart sprite, sounds, skins and parallax background layers.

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


# --- Character skins derived from Kenney's CC0 "Animated Characters Protagonists" skins ------------------------
# All skins share one UV layout: shirt bottom left, trousers bottom right, shoes top right, hair at the top.
SKINS_IN = f"{root}/ThirdParty/Kenney/Characters/Skins"
SKINS_OUT = f"{root}/Skins/Textures"
SHIRT = (slice(488, 1024), slice(0, 640))  # minus the trousers corner, see shirt_mask()
TROUSERS = (slice(765, 1024), slice(612, 1024))
SHOES = (slice(130, 525), slice(640, 825))


def load_rgb(name):
    return np.array(Image.open(f"{SKINS_IN}/{name}.png").convert("RGB")).astype(np.float32)


def near(pixels, color, tolerance):
    return np.linalg.norm(pixels - np.array(color, dtype=np.float32), axis=-1) < tolerance


def luminance(pixels):
    return (pixels @ np.array([0.299, 0.587, 0.114], dtype=np.float32)) / 255.0


def ramp(lum, dark, light):
    dark, light = np.array(dark, np.float32), np.array(light, np.float32)
    return dark + (light - dark) * lum[..., None]


def paint(region_pixels, mask, colors):
    region_pixels[mask] = colors[mask] if colors.ndim == 3 else colors


def save_skin(pixels, name):
    import os
    os.makedirs(SKINS_OUT, exist_ok=True)
    Image.fromarray(np.clip(pixels, 0, 255).round().astype(np.uint8), "RGB").save(f"{SKINS_OUT}/{name}.png", optimize=True)


def shirt_mask(shirt, skin_tone):
    """Cloth pixels of the shirt area: not the trousers corner, and not the bare neck at the collar."""
    rows = np.arange(shirt.shape[0])[:, None] + SHIRT[0].start
    cols = np.arange(shirt.shape[1])[None, :]
    trousers_corner = (rows >= 765) & (cols >= 612)
    neck = near(shirt, skin_tone, 40) & (rows < 560)
    return ~(trousers_corner | neck)


def worker_skin():
    img = load_rgb("skater-masculine")
    skin_tone = img[350, 320]
    shirt = img[SHIRT]
    cloth = shirt_mask(shirt, skin_tone)
    rows = np.arange(shirt.shape[0])[:, None] + SHIRT[0].start
    cols = np.arange(shirt.shape[1])[None, :]
    vest = np.zeros_like(shirt)
    vest[:] = (255, 111, 26)
    vest *= (1.0 - 0.12 * (rows - 488) / 536.0)[..., None]  # slightly darker towards the hem
    bands = ((rows >= 690) & (rows < 722)) | ((rows >= 800) & (rows < 832))
    braces = ((cols >= 170) & (cols < 202) | (cols >= 410) & (cols < 442)) & (rows < 690)
    reflective = np.broadcast_to(bands | braces, vest.shape[:2])
    vest[reflective] = (222, 228, 233)
    edges = np.broadcast_to(
        np.isin(rows, [690, 691, 720, 721, 800, 801, 830, 831]) | (braces & np.isin(cols, [170, 171, 200, 201, 410, 411, 440, 441])),
        vest.shape[:2])
    vest[edges] = (150, 160, 168)
    paint(shirt, cloth, vest)

    shoes = img[SHOES]
    boot = ~near(shoes, (204, 221, 231), 18)
    paint(shoes, boot, ramp(luminance(shoes), (58, 36, 20), (196, 142, 78)))

    trousers = img[TROUSERS]
    denim = ~near(trousers, skin_tone, 40)
    paint(trousers, denim, ramp(luminance(trousers) * 2.2, (34, 44, 58), (92, 104, 120)))
    save_skin(img, "worker")


def neon_runner_skin():
    img = load_rgb("skater-masculine")
    skin_tone = img[350, 320]
    hair = near(img, img[10, 10], 45)
    hair[180:300, 255:385] = False  # keep eyes, brows and mouth dark
    img[hair] = ramp(luminance(img)[hair] * 3.0, (70, 20, 150), (150, 80, 255))

    shirt = img[SHIRT]
    cloth = shirt_mask(shirt, skin_tone)
    rows = np.arange(shirt.shape[0])[:, None] + SHIRT[0].start
    suit = np.zeros_like(shirt)
    suit[:] = (20, 20, 30)
    cyan = (rows >= 690) & (rows < 706)
    magenta = (rows >= 716) & (rows < 732)
    suit[np.broadcast_to(cyan, suit.shape[:2])] = (34, 242, 255)
    suit[np.broadcast_to(magenta, suit.shape[:2])] = (255, 43, 214)
    paint(shirt, cloth, suit)

    shoes = img[SHOES]
    shoe = ~near(shoes, (204, 221, 231), 18)
    paint(shoes, shoe, ramp(luminance(shoes), (120, 0, 95), (255, 120, 235)))

    trousers = img[TROUSERS]
    fabric = ~near(trousers, skin_tone, 40)
    paint(trousers, fabric, ramp(luminance(trousers) * 2.0, (14, 14, 22), (40, 40, 56)))
    stripe = np.zeros(trousers.shape[:2], bool)
    stripe[:, 180:190] = True
    paint(trousers, stripe & fabric, np.broadcast_to(np.array((34, 242, 255), np.float32), trousers.shape).copy())
    save_skin(img, "neon-runner")


worker_skin()
neon_runner_skin()


# --- Parallax layers split from Kenney's CC0 "Background Elements Remastered" color backgrounds ------------------
# Each background has pale, sky-colored scenery at the back and a colored foreground. The foreground becomes the
# near layer; in the far layer it is painted over with the surrounding pale scenery, so the two
# layers can scroll at different speeds without the foreground showing twice.
BACKGROUNDS_IN = f"{root}/ThirdParty/Kenney/Backgrounds"
BACKGROUNDS_OUT = f"{root}/Environment/Backgrounds"
THEMES = {"grass": "ColorGrass", "forest": "ColorForest", "fall": "ColorFall", "desert": "ColorDesert"}


def split_background(theme, source):
    rgb = np.array(Image.open(f"{BACKGROUNDS_IN}/background{source}.png").convert("RGB"))
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    pale = (b >= 240) & (b >= r)

    near = np.zeros(rgb.shape[:2] + (4,), np.uint8)
    near[..., :3] = rgb
    near[..., 3] = np.where(pale, 0, 255)

    # Fill the foreground in each row from the nearest pale pixel in that row (the image tiles horizontally);
    # rows with no pale pixel at all take the filled row above.
    far = rgb.copy()
    width = far.shape[1]
    for row in range(far.shape[0]):
        keep = np.flatnonzero(pale[row])
        if keep.size == 0:
            far[row] = far[row - 1]
            continue
        columns = np.arange(width)
        extended = np.concatenate([keep - width, keep, keep + width])
        nearest = extended[np.abs(columns[:, None] - extended[None, :]).argmin(axis=1)] % width
        far[row] = rgb[row, nearest]

    Image.fromarray(near, "RGBA").save(f"{BACKGROUNDS_OUT}/{theme}-near.png", optimize=True)
    Image.fromarray(far, "RGB").save(f"{BACKGROUNDS_OUT}/{theme}-far.png", optimize=True)
    ground = rgb[-1].reshape(-1, 3).mean(axis=0)
    print(f"{theme}: ground color {tuple(int(c) for c in ground)}")


import os
os.makedirs(BACKGROUNDS_OUT, exist_ok=True)
for theme_name, source_name in THEMES.items():
    split_background(theme_name, source_name)
