# The garage door skin (images/garagedoor_skin.png, 2048x2048 like Rust's), made like the vending machine and the boxes:
# Rust's own texture (models/garage_door_block_bc.png) with everything but the rust and the green parts one flat purple, the
# double door's panel colour (slats, plank, rails, gaps, rope, hinges, graffiti), and its two riveted
# steel bands neon green (like the boxes' iron bands), wear, shading and the faded graffiti kept. Rust, rope, hinges and the
# black gaps between the slats stay Rust's. Weed leaves on the slats.
import os, numpy as np, cv2
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
def band(x, a, b, c, d): return ramp(x, a, b) * (1 - ramp(x, c, d))
rgb = np.asarray(Image.open(os.path.join(R, 'models', 'garage_door_block_bc.png')).convert('RGB')).astype(np.float32) / 255
hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV); h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
lum = rgb @ np.array([.299, .587, .114], np.float32)
rust = (1 - ramp(h, 28, 34)) * ramp(s, .42, .52) * ramp(v, .1, .16)        # orange rust (and the orange hub): kept
rope = band(h, 30, 34, 52, 58) * ramp(s, .36, .44) * ramp(v, .5, .6)       # the tan rope lashings: kept
rope[575:750, :540] = 0                                                   # the yellow sheet top left is paint, not rope
keep = np.clip(rust + rope, 0, 1)
gaps = 1 - ramp(v, .06, .12)                                               # the black gaps and the hinge shadows: kept
paint = (1 - keep) * (1 - gaps)
paint[:150, :1180] = 0                                                     # the empty strip above the slats
steel = np.zeros_like(lum); steel[400:522, :1782] = 1; steel[1800:1922, :1782] = 1      # the two riveted steel bands
steel *= paint * (1 - ramp(s, .2, .3)) * (1 - ramp(v, .5, .6))                         # their grey metal only
steel = cv2.GaussianBlur(steel, (0, 0), 1)
# the roller drum at the top (the maroon sheet on the right), its round end cap and the brackets holding it: neon, rust kept
yy, xx = np.mgrid[:lum.shape[0], :lum.shape[1]]
drust = band(h, 8, 12, 30, 34) * ramp(s, .45, .55)                         # rust on the drum (the drum itself is maroon, hue ~2)
drum = ((xx >= 1768) & (yy >= 410)).astype(np.float32) * (1 - drust) * ramp(v, .06, .12)
cap = (((xx - 1379) ** 2 + (yy - 82) ** 2) < 87 ** 2).astype(np.float32) * ramp(v, .12, .2) * ramp(s, .3, .4)
brk = (((xx >= 1385) & (yy < 165)) | ((xx >= 1760) & (yy < 410))).astype(np.float32) * (1 - cap)
brk *= (1 - drust) * (1 - (1 - ramp(s, .06, .12)) * ramp(v, .6, .68)) * ramp(v, .06, .12)   # not rust, not the white gap
roll = cv2.GaussianBlur(np.clip(drum + brk, 0, 1) * (1 - cap), (0, 0), 1)
cap = cv2.GaussianBlur(cap, (0, 0), 1)
paint = np.maximum(paint, np.maximum(roll, cap)); steel = steel * (1 - roll) * (1 - cap)
slat = paint * (1 - steel) * (1 - roll) * (1 - cap)
def col(mask, c, gain):
    ref = np.median(lum[mask > .5]); return np.clip(np.array(c, np.float32) / 255 * gain * (lum / ref)[..., None], 0, 1)
# everything that isn't green or rust is one flat purple, the double door's panel colour, with only a hint of Rust's shading
green = np.clip(steel + roll + cap, 0, 1)
rustk = rust * (1 - green)
flat = (1 - green) * (1 - rustk)
DOOR = np.array([49, 42, 58], np.float32) / 255                            # the double door skin's panel purple
shade = np.clip((lum / np.median(lum[flat > .5])) ** .25, .8, 1.15)
out = (rgb * rustk[..., None] + col(steel, NEON, 1.0) * steel[..., None] + col(roll, NEON, 1.0) * roll[..., None]
       + col(cap, NEON, 1.0) * cap[..., None] + DOOR * shade[..., None] * flat[..., None])
img = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
OK = flat > .5; OK[:, 1640:] = False; OK[:, 1782:] = False                                       # leaves on the slats, not the rails
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda a: int(a * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), OK * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(420, 350, 120, -10), (1180, 350, 120, 15),                    # top white slat
                          (800, 1100, 130, 10), (1450, 1100, 120, -15),                  # white slat under the beige rail
                          (300, 1400, 130, -12), (900, 1400, 130, 18),                   # middle white slat
                          (550, 1640, 130, 8), (1250, 1640, 120, -18),                   # lower white slat
                          (1050, 690, 110, -8), (330, 1035, 100, 12), (1300, 1035, 100, -10),   # cream / beige slats
                          (800, 2000, 110, 15)]:                                         # bottom panel
    put(cx, cy, size, rot)
img.convert('RGB').save(os.path.join(D, 'garagedoor_skin.png')); print('ok')
