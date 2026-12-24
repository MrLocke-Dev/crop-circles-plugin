# The sheet metal door skin (images/metal_door_skin.png, 512x1024 like Rust's), the same look as the armored doors and the
# garage door: Rust's own texture (models/metal_door_tier1_bc.png) with its riveted straps and frame bars, the lock box and
# the handle and lock parts neon green; its strongest orange rust patches kept; everything else one flat purple, the double
# door's panel colour. Weed leaves on the plates.
import os, numpy as np, cv2
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
NEON = (0x9B, 0xE3, 0x3A)
DOOR = np.array([49, 42, 58], np.float32) / 255                            # the double door skin's panel purple
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
def band(x, a, b, c, d): return ramp(x, a, b) * (1 - ramp(x, c, d))
rgb = np.asarray(Image.open(os.path.join(R, 'models', 'metal_door_tier1_bc.png')).convert('RGB')).astype(np.float32) / 255
hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV); h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
lum = rgb @ np.array([.299, .587, .114], np.float32)
g = np.zeros_like(lum)
for x0, y0, x1, y1 in [(28, 522, 392, 551), (28, 672, 392, 701),            # the two riveted horizontal straps
                       (22, 215, 51, 905), (385, 215, 416, 905), (464, 215, 494, 905),   # the three vertical bars
                       (388, 512, 497, 712),                                 # the lock box and its plate
                       (4, 4, 132, 126), (98, 42, 162, 118), (160, 4, 316, 112), (318, 66, 498, 108)]:  # handle and lock parts
    g[y0:y1, x0:x1] = 1
g *= ramp(v, .05, .1)                                                       # holes and cracks stay dark
green = cv2.GaussianBlur(g, (0, 0), .7)
rust = band(h, 8, 11, 22, 25) * ramp(s, .4, .48) * ramp(v, .18, .26) * (1 - green)   # the strongest orange rust: kept
flat = (1 - green) * (1 - rust)
def col(mask, c, gain):
    ref = np.median(lum[mask > .5]); return np.clip(np.array(c, np.float32) / 255 * gain * (lum / ref)[..., None], 0, 1)
shade = np.clip((lum / np.median(lum[flat > .5])) ** .25, .8, 1.15)
out = rgb * rust[..., None] + np.clip(np.array(NEON, np.float32) / 255 * np.clip((lum / np.median(lum[green > .5])) ** .6, .55, 1.15)[..., None], 0, 1) * green[..., None] + DOOR * shade[..., None] * flat[..., None]
img = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
OK = flat > .5
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda a: int(a * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), OK * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(160, 190, 70, -10), (420, 180, 60, 15), (100, 420, 60, 8), (260, 610, 80, -12),
                          (120, 780, 70, 14), (300, 800, 70, -8), (440, 800, 50, 10), (200, 950, 70, 12)]:
    put(cx, cy, size, rot)
img.convert('RGB').save(os.path.join(D, 'metal_door_skin.png')); print('ok')
