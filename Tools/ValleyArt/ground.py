# Builds the battlefield ground (Assets/Resources/Valley.png, 941 x 1672) procedurally:
# cartoon grass everywhere, a dirt road that follows the enemy route from the cave to the castle
# plaza, and the cave mound cut from the original painting (Art/Valley-painted.png).
# Usage: python Tools/ValleyArt/ground.py [seed]
import sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter

W, H = 941, 1672
UX, UZ = 78.4, 64.4
GATE = -5.2
rng = np.random.default_rng(int(sys.argv[1]) if len(sys.argv) > 1 else 7)

def noise(sigma, amp=1.0):
    n = gaussian_filter(rng.standard_normal((H, W)), sigma)
    return n / (n.std() + 1e-9) * amp

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
z = 9 - (yy - 236) / UZ          # field depth of each pixel row
fx = (xx - W / 2) / UX           # field x of each pixel column

# ---- grass ---------------------------------------------------------------------------------
light = np.array([0x8C, 0xC8, 0x4C]) / 255
dark = np.array([0x58, 0x9E, 0x38]) / 255
t = np.clip(.5 + noise(70, .22) + noise(18, .08) + noise(4, .035), 0, 1)
grass = dark + (light - dark) * t[..., None]
grass *= (1 + .05 * (1 - yy / H))[..., None]          # slightly brighter far away

# ---- road ----------------------------------------------------------------------------------
def road_half(zz):
    width = np.interp(np.clip((zz - 1.15) / 3.8, 0, 1), [0, 1], [.35, 2.97]) * \
            np.interp(np.clip((zz - 7) / 2, 0, 1), [0, 1], [1, .35])
    fan = np.clip((GATE + 3.4 - zz) / 2.2, 0, 1)        # crowd spreading round the castle
    return width + fan + .55

half = road_half(z) + noise(45, .07) + noise(10, .015)
edge = np.abs(fx) - half
inside = (z > GATE - .9) & (z < 9.6)                  # from the cave mouth to the castle
plaza = np.hypot(fx / 1.15, (z - GATE) / .9) < 1.9     # round yard in front of and under the castle
d = np.where(inside, edge, 9)
d = np.minimum(d, np.where(plaza, (np.hypot(fx / 1.15, (z - GATE) / .9) - 1.9) * UX / UX, 9))
d = gaussian_filter(np.clip(d, -2, 2), 9)
road = 1 - smooth(-.08, .08, d)
rim = smooth(-.32, -.06, d) * (1 - smooth(-.02, .12, d))

dirt_a = np.array([0xE2, 0xB0, 0x6E]) / 255
dirt_b = np.array([0xC8, 0x8E, 0x52]) / 255
td = np.clip(.5 + noise(30, .2) + noise(6, .1) + noise(1.5, .05), 0, 1)
dirt = dirt_b + (dirt_a - dirt_b) * td[..., None]
dirt *= (1 - .16 * rim)[..., None]

img = grass * (1 - road[..., None]) + dirt * road[..., None]
img = np.clip(img, 0, 1)
canvas = Image.fromarray((img * 255).astype(np.uint8))
draw = ImageDraw.Draw(canvas, "RGBA")

# Grass tufts and a few flowers on the grass, pebbles on the road.
grass_mask = road < .05
for _ in range(5200):
    x, y = int(rng.integers(0, W)), int(rng.integers(0, H))
    if not grass_mask[y, x]:
        continue
    shade = rng.uniform(-1, 1)
    base = (np.array(canvas.getpixel((x, y))) * (1 + .22 * shade)).clip(0, 255).astype(int)
    for k in range(3):
        a = math.radians(-90 + rng.uniform(-35, 35))
        L = rng.uniform(4, 9)
        draw.line([(x + k * 2 - 2, y), (x + k * 2 - 2 + math.cos(a) * L, y + math.sin(a) * L)],
                  fill=tuple(base) + (200,), width=2)
for _ in range(90):
    x, y = int(rng.integers(10, W - 10)), int(rng.integers(260, H - 10))
    if not grass_mask[y, x]:
        continue
    c = [(255, 255, 255), (255, 226, 92), (238, 160, 220)][int(rng.integers(0, 3))]
    for k in range(5):
        a = k * 2 * math.pi / 5
        draw.ellipse([x + math.cos(a) * 3 - 2, y + math.sin(a) * 3 - 2, x + math.cos(a) * 3 + 2, y + math.sin(a) * 3 + 2], fill=c + (235,))
    draw.ellipse([x - 1.5, y - 1.5, x + 1.5, y + 1.5], fill=(250, 200, 60, 255))
for _ in range(700):
    x, y = int(rng.integers(0, W)), int(rng.integers(0, H))
    if road[y, x] < .9:
        continue
    r = rng.uniform(1.5, 4)
    g = int(rng.uniform(120, 175))
    draw.ellipse([x - r, y - r * .7, x + r, y + r * .7], fill=(g, g - 8, g - 20, 220))
    draw.ellipse([x - r * .6, y - r * .6, x + r * .3, y], fill=(g + 40, g + 34, g + 22, 160))

# ---- cave mound from the painting -----------------------------------------------------------
src = np.asarray(Image.open("Art/Valley-painted.png").convert("RGB")).astype(np.float32) / 255
r, g, b = src[..., 0], src[..., 1], src[..., 2]
mound = np.hypot((xx - 486) / 205, (yy - 120) / 128) < 1
mound = gaussian_filter(mound.astype(np.float32), 6)
sky = smooth(.04, .12, b - r) * smooth(.45, .6, b)      # blue sky between the rocks
leafy = smooth(.03, .1, g - np.maximum(r, b)) * (yy < 205)  # pines around the arch
keep = np.clip(mound * (1 - sky) * (1 - .85 * leafy), 0, 1)
keep = gaussian_filter(keep, 1.2)[..., None]
out = np.asarray(canvas).astype(np.float32) / 255
out = out * (1 - keep) + src * keep

# Soft shade along the cave mouth and a gentle vignette at the field edges.
vign = 1 - .1 * smooth(.55, 1.0, np.abs(xx - W / 2) / (W / 2))
out *= vign[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save("Assets/Resources/Valley.png")
print("ok")
