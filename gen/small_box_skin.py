# The wooden box skin (images/small_box_skin.png, 1024x1024 like Rust's), made the same way as the vending machine's and
# the large box's: Rust's own texture (models/wooden_box_bc.png) with its wood recoloured the UI's purple (grain and wear
# kept). This box has no iron, so the green goes on each plank's bevelled edges (found from Rust's own normal map,
# models/wooden_box_nrm.png), like the neon outlines on the vending machine; the grey gaps stay Rust's. Weed leaves on the planks.
import os, numpy as np
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
src = Image.open(os.path.join(R, 'models', 'wooden_box_bc.png')).convert('RGB'); S = src.size[0]
rgb = np.asarray(src).astype(np.float32) / 255
nrm = np.asarray(Image.open(os.path.join(R, 'models', 'wooden_box_nrm.png')).convert('RGB').resize((S, S), Image.BILINEAR)).astype(np.float32) / 255
mx, mn = rgb.max(2), rgb.min(2); sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
gap = (1 - ramp(sat, .03, .07)) * (1 - ramp(np.abs(mx - .30), .03, .06))                # the flat grey gaps: kept
wood = np.clip(1 - gap, 0, 1)
nx, ny = nrm[..., 0] * 2 - 1, nrm[..., 1] * 2 - 1; tilt = np.sqrt(nx * nx + ny * ny)   # (its blue is always full: Unity style)
bevel = ramp(tilt, .62, .74) * wood                                                     # the steepest bends: the plank edges
wood_only = np.clip(wood - bevel, 0, 1)
lum = rgb @ np.array([.299, .587, .114], np.float32)
def paint(mask, hexcol):
    sel = lum[mask > .5]; ref = np.median(sel) if sel.size else .3; col = np.array(hexcol, np.float32) / 255
    return np.clip(col * (lum / ref)[..., None], 0, 1)
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
keep = np.clip(1 - wood_only - bevel, 0, 1)[..., None]
out = rgb * keep + paint(wood_only, PURPLE) * wood_only[..., None] + paint(np.maximum(bevel, wood_only * 0), NEON) * bevel[..., None]
img = Image.fromarray((out * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA'); FLAT = wood_only > .5
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), FLAT * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
LEAVES = [(255, 112, 60, 0), (130, 266, 54, -20), (390, 418, 56, 20), (255, 576, 60, 0), (130, 730, 54, 15), (380, 888, 56, -15),
          (760, 90, 110, 0), (620, 270, 54, -20), (890, 418, 56, 20), (760, 592, 58, 0), (620, 760, 54, 15), (890, 940, 56, -15)]
for cx, cy, size, rot in LEAVES: put(cx, cy, int(size * 1.5), rot)
img.convert('RGB').save(os.path.join(D, 'small_box_skin.png'))
print('ok')
