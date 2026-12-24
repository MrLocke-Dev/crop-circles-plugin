# The large wooden box skin (images/box_skin.png, 2048x2048), made the same way as the vending machine's: Rust's own
# texture (models/large_wood_storage_bc.png) with only its wood recoloured the UI's purple and its black iron bands neon
# green; the rust spots, rope, nails and the rest stay Rust's, and each panel gets weed leaves (only on the wood).
# Texture islands: front (top left), back (middle left), lid + bottom (bottom left), the two ends (right).
import os, numpy as np
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
src = Image.open(os.path.join(R, 'models', 'large_wood_storage_bc.png')).convert('RGB'); S = src.size[0]
rgb = np.asarray(src).astype(np.float32) / 255
mx, mn = rgb.max(2), rgb.min(2); val = mx; sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
r_, g_, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]; dl = np.maximum(mx - mn, 1e-6)
hue = np.where(mx == r_, ((g_ - b_) / dl) % 6, np.where(mx == g_, (b_ - r_) / dl + 2, (r_ - g_) / dl + 4)) * 60
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
rust = ramp(sat, .42, .55) * (1 - ramp(hue, 24, 30)) * ramp(val, .12, .2)                 # orange-red rust: kept
iron = (1 - ramp(val, .20, .28)) * (1 - rust)                                            # the black iron bands
wood = ramp(val, .20, .28) * (1 - ramp(sat, .55, .65)) * (1 - rust)                      # the wood (and its pale edges)
wood[226:332, 642:1024] = 0; iron[226:332, 642:1024] = 0   # the rope handles' texture stays Rust's
lum = rgb @ np.array([.299, .587, .114], np.float32)
def paint(mask, hexcol):
    ref = np.median(lum[mask > .9]); col = np.array(hexcol, np.float32) / 255
    return np.clip(col * (lum / ref)[..., None], 0, 1)
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
keep = np.clip(1 - wood - iron, 0, 1)[..., None]
out = rgb * keep + paint(wood, PURPLE) * wood[..., None] + paint(iron, NEON) * iron[..., None]
img = Image.fromarray((out * 255).astype(np.uint8)).convert('RGBA')
# leaves, as on the vending machine: green, fairly strong, only on the wood
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA'); WOOD = wood > .5
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), WOOD * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(322, 200, 100, 0), (150, 200, 64, -20), (495, 200, 64, 20),          # front
                          (322, 540, 104, 0), (150, 540, 64, -20), (495, 540, 64, 20),          # back
                          (828, 525, 96, 0), (818, 872, 96, 0),                                 # the ends
                          (305, 855, 250, 0), (90, 770, 80, -30), (525, 960, 80, 150), (520, 745, 60, 30), (95, 975, 60, -150)]:  # lid
    put(cx, cy, size, rot)
img.convert('RGB').save(os.path.join(D, 'box_skin.png'))   # 1024, as Rust's own
print('ok')
