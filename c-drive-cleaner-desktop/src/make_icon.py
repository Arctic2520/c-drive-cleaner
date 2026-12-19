"""Generate the CDriveCleaner app icon (no external assets needed)."""
from pathlib import Path
import math

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
ASSETS.mkdir(exist_ok=True)

S = 1024
RADIUS = 228


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


# Diagonal cyan -> azure gradient with a soft top-left glow.
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
t = np.clip((xx + yy) / (2.0 * (S - 1)), 0, 1)
c1 = np.array([61, 230, 255], dtype=np.float32)
c2 = np.array([72, 113, 255], dtype=np.float32)
rgb = c1[None, None, :] * (1 - t[..., None]) + c2[None, None, :] * t[..., None]
glow = np.clip(1.0 - np.sqrt((xx - 270) ** 2 + (yy - 240) ** 2) / 620.0, 0, 1) ** 1.8
rgb = rgb + (255.0 - rgb) * glow[..., None] * 0.26
rgb = np.clip(rgb, 0, 255).astype(np.uint8)

icon = Image.fromarray(np.dstack([rgb, np.full((S, S), 255, dtype=np.uint8)]), "RGBA")
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, S - 1, S - 1), radius=RADIUS, fill=255)
icon.putalpha(mask)

layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(layer)

# A subtle inner rim.
d.rounded_rectangle((22, 22, S - 23, S - 23), radius=RADIUS - 20, outline=(255, 255, 255, 46), width=10)

# Circular gauge with a gap on the right and rounded ends.
cx = cy = S // 2
radius = 278
thickness = 70
bbox = (cx - radius, cy - radius, cx + radius, cy + radius)
start, end = 38, 322
d.arc(bbox, start=start, end=end, fill=(255, 255, 255, 238), width=thickness)
for angle in (start, end):
    rad = math.radians(angle)
    px = cx + radius * math.cos(rad)
    py = cy + radius * math.sin(rad)
    r = thickness / 2
    d.ellipse((px - r, py - r, px + r, py + r), fill=(255, 255, 255, 238))

# A small four-point sparkle in the gauge opening.
sx, sy, sr = 807, 422, 74
sparkle = [
    (sx, sy - sr),
    (sx + sr * 0.22, sy - sr * 0.22),
    (sx + sr, sy),
    (sx + sr * 0.22, sy + sr * 0.22),
    (sx, sy + sr),
    (sx - sr * 0.22, sy + sr * 0.22),
    (sx - sr, sy),
    (sx - sr * 0.22, sy - sr * 0.22),
]
d.polygon(sparkle, fill=(255, 255, 255, 245))

# Inner tick mark: a minimal check stroke suggests "clean & verified".
check = [(407, 522), (481, 596), (622, 434)]
d.line(check, fill=(255, 255, 255, 248), width=62, joint="curve")
for px, py in check:
    r = 31
    d.ellipse((px - r, py - r, px + r, py + r), fill=(255, 255, 255, 248))

icon = Image.alpha_composite(icon, layer)

big = ASSETS / "app-icon-256.png"
icon.resize((256, 256), Image.LANCZOS).save(big)
icon.save(ROOT / "CDriveCleaner.ico", sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print("wrote", big)
print("wrote", ROOT / "CDriveCleaner.ico")
