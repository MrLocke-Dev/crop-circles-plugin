# The furnace skin (images/furnace_skin.png, 1024x1024 like Rust's), made the same way as the vending machine's and the
# boxes': Rust's own texture (models/furnace_v3_bc.png) with only its orange clay recoloured the UI's purple and its pale
# stones neon green (cracks, wear and shading kept); the soot, the burnt fire mouth, the dark mortar and the rest stay
# Rust's. Weed leaves on the clay.
import os, numpy as np
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
src = Image.open(os.path.join(R, 'models', 'furnace_v3_bc.png')).convert('RGB'); S = src.size[0]
rgb = np.asarray(src).astype(np.float32) / 255
mx, mn = rgb.max(2), rgb.min(2); val = mx; sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
r_, g_, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]; dl = np.maximum(mx - mn, 1e-6)
hue = np.where(mx == r_, ((g_ - b_) / dl) % 6, np.where(mx == g_, (b_ - r_) / dl + 2, (r_ - g_) / dl + 4)) * 60
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
clay = ramp(sat, .20, .32) * ramp(val, .24, .34) * (1 - ramp(hue, 32, 40))                   # the orange clay (and mortar)
stone = (1 - ramp(sat, .18, .28)) * ramp(val, .42, .55)                                       # the pale stones
walls = np.zeros((S, S), np.float32); walls[715:, :735] = 1; walls[250:, 715:] = 1            # where the stone walls are in the layout
stone *= walls; clay *= np.clip(1 - stone, 0, 1)                                                # (pale flecks in the clay stay clay)
lum = rgb @ np.array([.299, .587, .114], np.float32)
def paint(mask, hexcol):
    sel = lum[mask > .5]; ref = np.median(sel) if sel.size else .3; col = np.array(hexcol, np.float32) / 255
    return np.clip(col * (lum / ref)[..., None], 0, 1)
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
keep = np.clip(1 - clay - stone, 0, 1)[..., None]
out = rgb * keep + paint(clay, PURPLE) * clay[..., None] + paint(stone, NEON) * stone[..., None]
img = Image.fromarray((out * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA'); CLAY = clay > .5
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), CLAY * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(180, 170, 130, 0), (420, 260, 120, 20), (600, 420, 130, -15), (330, 480, 110, 10),
                          (150, 360, 90, -25), (560, 610, 100, 15), (370, 650, 80, -10), (640, 280, 80, 30)]:
    put(cx, cy, size, rot)
img.convert('RGB').save(os.path.join(D, 'furnace_skin.png'))
print('ok')
