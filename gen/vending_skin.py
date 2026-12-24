# The vending machine skin (images/vending_skin.png, 2048x2048), painted on the model's own texture layout
# (models/vending_machine.obj): Rust's own texture with its blue paint turned the UI's purple and its white paint neon
# green, everything else (rust, scratches, red parts) left as it is, and faint leaves on the paint. Load it in Rust's Workshop editor as the diffuse texture.
import os, sys, numpy as np, cairocffi as cairo
from PIL import Image, ImageDraw, ImageFont
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images'); sys.path.insert(0, G)
from obj_load import load
V, T, F, O = load(os.path.join(R, 'models', 'vending_machine.obj'))
S = 2048
BODY, EDGE, NEON, DEEP = (0x1E, 0x1A, 0x26), (0x35, 0x30, 0x3D), (0x9B, 0xE3, 0x3A), (0x14, 0x11, 0x1A)

# 1. Rust's own texture (models/vendingmachine_bc.png), with only its blue paint and its white paint recoloured; the rust,
#    scratches, grime, red parts, rubber and everything else stay as they are. Each colour keeps its light and dark
#    (the paint's wear) by scaling the new colour by how light each pixel is next to that paint's usual lightness.
src = Image.open(os.path.join(R, 'models', 'vendingmachine_bc.png')).convert('RGB'); S = src.size[0]
rgb = np.asarray(src).astype(np.float32) / 255
mx, mn = rgb.max(2), rgb.min(2); val = mx; sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
r_, g_, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]; dl = np.maximum(mx - mn, 1e-6)
hue = np.where(mx == r_, ((g_ - b_) / dl) % 6, np.where(mx == g_, (b_ - r_) / dl + 2, (r_ - g_) / dl + 4)) * 60
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
blue = ramp(sat, .18, .32) * ramp(hue, 170, 182) * (1 - ramp(hue, 218, 230))               # the blue paint
white = (1 - ramp(sat, .14, .24)) * ramp(val, .50, .62)                                      # the white paint
lum = rgb @ np.array([.299, .587, .114], np.float32)
def paint(mask, hexcol):
    ref = np.median(lum[mask > .9]); col = np.array(hexcol, np.float32) / 255
    return np.clip(col * (lum / ref)[..., None], 0, 1)
PAINT_BLUE, PAINT_WHITE = (0x2A, 0x24, 0x33), NEON          # blue -> the UI's panel purple, white -> neon green
out = rgb * (1 - blue[..., None] - white[..., None]).clip(0, 1) + paint(blue, PAINT_BLUE) * blue[..., None] + paint(white, PAINT_WHITE) * white[..., None]
img = Image.fromarray((out * 255).astype(np.uint8)).convert('RGBA')
BODYMASK = blue > .5   # leaves only go on the (once blue) paint

# 2. decals, placed in metres on each side and mapped into the texture (u = a*x + b, v = c*y + d, from the model)
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
font = ImageFont.truetype('/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf', 10)
SIDES = {   # (u per metre, u at 0, v per metre, v at 0, the panel's range across, the panel's range up)
    'front': (0.2555, 0.4106, 0.2406, 0.0134, (-0.58, 0.58), (0.06, 2.10)),
    'right': (-0.2361, 0.6955, 0.2338, 0.0073, (0.43, -0.35), (0.03, 2.13)),   # +x side: across runs front to back
    'left':  (0.2330, 0.1226, 0.2307, 0.0057, (-0.35, 0.43), (0.03, 2.13)),
    'top':   (0.2110, 0.1403, -0.2135, 0.8883, (-0.61, 0.61), (-0.35, 0.43)),
}
def px(side, a, b):   # metres on that side -> texture pixels
    ua, u0, va, v0, _, _ = SIDES[side]; return ((ua * a + u0) * S, (1 - (va * b + v0)) * S)
def clip_mask(side):
    _, _, _, _, (a0, a1), (b0, b1) = SIDES[side]; (x0, y0), (x1, y1) = px(side, a0, b0), px(side, a1, b1)
    m = Image.new('L', img.size, 0); ImageDraw.Draw(m).rectangle([min(x0, x1) + 3, min(y0, y1) + 3, max(x0, x1) - 3, max(y0, y1) - 3], fill=255); return m
def put(side, pic, a, b, size, alpha=1.0, rot=0, only_body=True):
    # centre (a, b) in metres, size in metres (width); drawn upright on that side, kept inside the panel
    w = int(abs(SIDES[side][0]) * size * S); h = int(w * pic.size[1] / pic.size[0])
    p = pic.resize((w, h), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    if alpha < 1: p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
    x, y = px(side, a, b); layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(x - p.size[0] / 2), int(y - p.size[1] / 2)))
    m = clip_mask(side)
    mine = (np.array(own[SIDEK[side]]) > 0) & ~others[SIDEK[side]]
    m = Image.fromarray(np.minimum(np.array(m), mine * 255).astype(np.uint8))
    if only_body:   # only on the painted panels, not the rust, rubber or trim
        m = Image.fromarray(np.minimum(np.array(m), BODYMASK * 255).astype(np.uint8))
    layer.putalpha(Image.fromarray(np.minimum(np.array(layer.split()[3]), np.array(m)).astype(np.uint8))); img.alpha_composite(layer)
def tinted(pic, rgb):
    t = Image.new('RGBA', pic.size, rgb + (255,)); t.putalpha(pic.split()[3]); return t
def text(side, s_, a, b, height, rgb):
    f = font.font_variant(size=int(abs(SIDES[side][2]) * height * S * 1.35)); f.set_variation_by_name('Condensed Bold')
    box = f.getbbox(s_); t = Image.new('RGBA', (box[2] - box[0] + 8, box[3] - box[1] + 8), (0, 0, 0, 0))
    ImageDraw.Draw(t).text((4 - box[0], 4 - box[1]), s_, font=f, fill=rgb + (255,))
    put(side, t, a, b, t.size[0] / (abs(SIDES[side][0]) * S))
base = img.copy()
# which side owns each texel: decals only go where one side's panel alone uses the texture
def side_of(n, cu):
    if n[2] > 0.9 and .25 < cu[0] < .575 and cu[1] < .525: return 1
    if n[0] < -0.9 and cu[0] < .25 and cu[1] < .525: return 2
    if n[0] > 0.9 and .58 < cu[0] < .82 and cu[1] < .525: return 3
    if n[1] > 0.9 and cu[0] < .28 and cu[1] > .78: return 4
    return 0
own = {}
for (vi, ti), o in zip(F, O):
    if o != 'vendingmachine_LOD0': continue
    p = V[vi]; n = np.cross(p[1] - p[0], p[2] - p[0]); n /= np.linalg.norm(n) + 1e-12; k = side_of(n, T[ti].mean(0))
    if k == 1 and abs(p[:, 2].mean() - 0.371) > 0.01: k = 0     # only the front panel's own plane
    m = own.setdefault(k, Image.new('L', (S, S), 0)); d = ImageDraw.Draw(m)
    d.polygon([(u * S, (1 - v) * S) for u, v in T[ti]], fill=255)
others = {k: np.zeros((S, S), bool) for k in own}
for k in own:
    for j in own:
        if j != k: others[k] |= np.array(own[j]) > 0
SIDEK = {'front': 1, 'left': 2, 'right': 3, 'top': 4}
LEAF = tinted(leaf, NEON)
# faint leaves, as on the UI panels (corners, one small by the top)
for side, a, b, size, rot, al in [('front', 0.50, 2.02, 0.30, 200, .22),
                                  ('left', 0.36, 2.05, 0.32, 200, .22), ('left', -0.28, 0.12, 0.30, 15, .22),
                                  ('right', -0.28, 2.05, 0.32, 160, .22), ('right', 0.36, 0.12, 0.30, -15, .22),
                                  ('top', 0.50, 0.30, 0.30, 200, .20), ('top', -0.50, -0.25, 0.28, 15, .20)]:
    put(side, LEAF, a, b, size, al, rot)
# more leaves: a big one in the middle of each side, more scattered round them, one under the screen and more on the top
for side, a, b, size, rot, al in [('left', 0.04, 1.25, 0.62, 8, .16), ('right', 0.04, 1.25, 0.62, -8, .16),
                                  ('left', 0.30, 0.55, 0.22, 35, .20), ('left', -0.24, 1.85, 0.20, -25, .20), ('left', -0.22, 0.70, 0.16, 60, .18),
                                  ('right', -0.22, 0.55, 0.22, -35, .20), ('right', 0.32, 1.85, 0.20, 25, .20), ('right', 0.30, 0.70, 0.16, -60, .18),
                                  ('front', 0.24, 1.03, 0.42, 0, .20), ('front', 0.06, 0.82, 0.14, -30, .18), ('front', 0.50, 1.28, 0.13, 30, .18),
                                  ('top', 0.00, 0.04, 0.36, 90, .18), ('top', -0.40, 0.28, 0.16, 140, .18), ('top', 0.38, -0.22, 0.16, -40, .18)]:
    put(side, LEAF, a, b, size, al, rot)
img.convert('RGB').resize((2048, 2048), Image.LANCZOS).save(os.path.join(D, 'vending_skin.png'))
print('ok')
