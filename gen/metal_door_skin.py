# The sheet metal door skin (images/metal_door_skin.png, 512x1024 like Rust's), the same look as the armored doors and the
# garage door, laid out like the armored door: Rust's own texture (models/metal_door_tier1_bc.png) with a thick neon frame
# round the whole door (the face's border and the edges), everything else one flat purple, the double door's panel colour,
# small rust spots kept, and the armored door's leaves: two small in the top corners, a medium one mid-door, a big one low.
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
yy, xx = np.mgrid[:lum.shape[0], :lum.shape[1]]
# a thick neon frame round the whole door, like the armored door: the face's border band plus the door's edge strips
g = (((xx < 46) | (xx > 469) | (yy < 165) | (yy > 971)) & (yy >= 116)).astype(np.float32)
g[512:714, 386:493] = 0                                                    # the lock box stays dark, like the armored door's
g *= ramp(v, .05, .1)                                                       # holes and cracks stay dark
green = cv2.GaussianBlur(g, (0, 0), .7)
# rust: only small spots of the strongest orange, like the armored door's thin rust, not Rust's all-over rust
r0 = (band(h, 8, 11, 22, 25) * ramp(s, .5, .56) * ramp(v, .2, .28) > .5).astype(np.uint8)
n, lab, st, _ = cv2.connectedComponentsWithStats(r0, 8)
small = np.isin(lab, np.where(st[:, cv2.CC_STAT_AREA] <= 60)[0]) & (lab > 0)
rust = cv2.GaussianBlur(small.astype(np.float32), (0, 0), .6) * (1 - green)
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
for cx, cy, size, rot, al in [(90, 210, 55, 0, .6), (425, 210, 55, 0, .6),           # small leaves in the top corners
                              (257, 590, 125, 0, .75), (257, 810, 230, 0, .75)]:      # a medium leaf mid-door, a big one low
    put(cx, cy, size, rot, al)
img.convert('RGB').save(os.path.join(D, 'metal_door_skin.png')); print('ok')
