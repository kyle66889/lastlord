"""Build the level-2 background (Maple.png) from the level-1 painting: mirror and autumn recolor.
Vegetation hue is mapped by brightness: shaded foliage turns crimson, mid tones orange,
sunlit grass golden. Dirt, stone, water, sky and the blue castle trim are left untouched."""
import sys, numpy as np
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB').transpose(Image.FLIP_LEFT_RIGHT)
hsv = np.array(im.convert('HSV')).astype(np.float32)
h, s, v = hsv[..., 0] * 360 / 255, hsv[..., 1] / 255, hsv[..., 2] / 255
def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
green = smooth(44, 56, h) * (1 - smooth(150, 175, h)) * smooth(.22, .4, s)
# Low-frequency noise so neighbouring trees get different reds.
rng = np.random.default_rng(7)
n = Image.fromarray((rng.random((42, 24)) * 255).astype(np.uint8)).resize(im.size, Image.BICUBIC)
noise = np.array(n).astype(np.float32) / 255
shade = smooth(.38, .66, v) * (1 - smooth(95, 120, h))       # 0 = deep foliage, 1 = sunlit grass
foliage_h = -4 + 22 * noise                                   # crimson .. orange-red
grass_h = 47 + 6 * noise                                      # golden
new_h = (foliage_h * (1 - shade) + grass_h * shade) % 360
new_s = np.clip(s * (1.0 + .16 * (1 - shade)), 0, 1)
new_v = np.clip(v * (1.0 + .02 * shade), 0, 1)
# Blend hue along the shorter way round the colour wheel.
d = ((new_h - h + 180) % 360) - 180
H = (h + d * green) % 360
S = s + (new_s - s) * green
V = v + (new_v - v) * green
out = np.stack([H / 360 * 255, S * 255, V * 255], -1).clip(0, 255).astype(np.uint8)
res = np.array(Image.fromarray(out, 'HSV').convert('RGB')).astype(np.float32)
res *= np.array([1.03, .99, .93])                             # warm late-afternoon grade
Image.fromarray(res.clip(0, 255).astype(np.uint8)).save(dst)
