# The custom wallpapers for the cupboard's WALLPAPER tab: two sets (Crop Circles, Grow Tent), each a wall, a floor and a
# ceiling, 1024x1024 and seamless (they tile). Full size in images/wallpaper/ (these are uploaded to the Workshop), and a
# 128x128 copy of each in images/ (wp_<set>_<surface>.png) for the cupboard's cards, on the canvas and in game.
import os, math, numpy as np, cv2
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images'); W = os.path.join(D, 'wallpaper'); os.makedirs(W, exist_ok=True)
N = 1024
leaf = np.array(Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')).astype(np.float32) / 255
def col(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], np.float32) / 255
def fill(h): return np.ones((N, N, 3), np.float32) * col(h)
def blend(img, mask, h, a=1.0):
    m = np.clip(mask * a, 0, 1)[..., None]; return img * (1 - m) + col(h) * m
def tile_stamp(mask, src, cx, cy, size, rot):
    # puts src's alpha on mask at (cx, cy), wrapping round the edges so the picture tiles
    s = cv2.resize(src, (size, size), interpolation=cv2.INTER_AREA)
    M = cv2.getRotationMatrix2D((size / 2, size / 2), rot, 1.0); s = cv2.warpAffine(s, M, (size, size))
    x0, y0 = int(cx - size / 2), int(cy - size / 2)
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            x, y = x0 + dx, y0 + dy
            xa, ya, xb, yb = max(x, 0), max(y, 0), min(x + size, N), min(y + size, N)
            if xa < xb and ya < yb: mask[ya:yb, xa:xb] = np.maximum(mask[ya:yb, xa:xb], s[ya - y:yb - y, xa - x:xb - x])
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
def noise(scale, seed):
    r = np.random.default_rng(seed).random((N // scale, N // scale)).astype(np.float32)
    r = np.tile(r, (3, 3)); r = cv2.resize(r, (N * 3, N * 3), interpolation=cv2.INTER_CUBIC)[N:2 * N, N:2 * N]
    return (r - r.min()) / (r.max() - r.min())

def save(img, name):
    out = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(out).save(os.path.join(W, name + '.png'))
    Image.fromarray(out).resize((128, 128), Image.LANCZOS).save(os.path.join(D, 'wp_' + name + '.png'))

# ---- Crop Circles: the UI's purple, neon leaves ----
# wall: a diamond lattice a shade lighter than the purple, a leaf in each diamond, every other one neon
img = fill(0x312A3A) * (0.94 + 0.06 * noise(64, 1))[..., None]
P = 256   # lattice step (4 across)
u, v = (xx + yy) % P, (xx - yy) % P
line = np.minimum(np.minimum(u, P - u), np.minimum(v, P - v))
img = blend(img, (line < 3).astype(np.float32), 0x3E3549)
m1, m2 = np.zeros((N, N), np.float32), np.zeros((N, N), np.float32)
for i in range(4):
    for j in range(4):
        cx, cy = i * P + P / 2, j * P   # diamond centres
        tile_stamp(m1 if (i + j) % 2 == 0 else m2, leaf[..., 3], cx, cy, 120, 0)
        tile_stamp(m2, leaf[..., 3], i * P, j * P + P / 2, 70, 0)
img = blend(img, m1, 0x9BE33A, .85); img = blend(img, m2, 0x4A5E2E, .9)
save(img, 'cropcircles_wall')
# floor: dark tiles, green-grey grout
img = fill(0x231E2A) * (0.9 + 0.1 * noise(32, 2))[..., None]
T = 128; alt = ((xx // T + yy // T) % 2)[..., None]
img = img * (1 - alt) + (img * 1.18) * alt
g = np.minimum(xx % T, yy % T); img = blend(img, (g < 4).astype(np.float32), 0x3B4A2A)
save(img, 'cropcircles_floor')
# ceiling: the purple with faint crop circles (rings), tiled
img = fill(0x2B2533) * (0.95 + 0.05 * noise(64, 3))[..., None]
ring = np.zeros((N, N), np.float32)
for cx, cy, rs in [(256, 256, [40, 90, 150, 190]), (768, 768, [30, 70, 120]), (768, 256, [20, 45]), (256, 768, [25, 55, 85])]:
    for ox in (-N, 0, N):
        for oy in (-N, 0, N):
            d = np.hypot(xx - cx - ox, yy - cy - oy)
            for r in rs: ring = np.maximum(ring, np.clip(1 - np.abs(d - r) / 3, 0, 1))
img = blend(img, ring, 0x9BE33A, .45)
save(img, 'cropcircles_ceiling')

# ---- Grow Tent: silver mylar walls and ceiling, black tarp floor ----
def mylar(seed):
    n = noise(16, seed) * .6 + noise(48, seed + 7) * .4
    gx, gy = cv2.Sobel(n, cv2.CV_32F, 1, 0, ksize=5), cv2.Sobel(n, cv2.CV_32F, 0, 1, ksize=5)
    g = gx * .9 + gy * .5; g = g / (g.std() + 1e-6)
    shade = np.clip(.8 + .09 * g, .55, 1.08)   # crinkles catch the light, softly
    base = col(0xC9CDD3)
    return np.clip(shade[..., None] * base, 0, 1)
img = mylar(11); P2 = 256   # the tent's seams
img = blend(img, ((xx % P2) < 3).astype(np.float32), 0x8D929A, .8)
save(img, 'growtent_wall')
img = fill(0x1B1B1D) * (0.85 + 0.15 * noise(24, 12))[..., None]
w = (np.sin(xx / N * 2 * math.pi * 16) * np.sin(yy / N * 2 * math.pi * 16))   # tarp weave
img = img * (1 + .06 * w)[..., None]
save(img, 'growtent_floor')
img = mylar(21)
save(img, 'growtent_ceiling')
print('ok')

# ---- Panda film: the white side of black-and-white grow poly, soft folds and a taped seam ----
def panda():
    n1, n2 = noise(256, 31), noise(128, 32)                   # big, smooth folds: the sheet hangs loose
    folds = cv2.GaussianBlur(n1 * .6 + n2 * .4, (0, 0), 12)
    gx = cv2.Sobel(folds, cv2.CV_32F, 1, 0, ksize=7); gx = gx / (gx.std() + 1e-6)
    shade = np.clip(.92 + .035 * gx, .82, 1.0)              # the light catching the folds
    sheen = np.clip(cv2.GaussianBlur(noise(4, 33), (0, 0), 30) - .5, 0, 1) * .12   # a faint plastic sheen
    img = np.clip(shade[..., None] * col(0xEDEEEB) + sheen[..., None], 0, 1)
    # silver duct tape round all four edges of the block (half of each strip on each side of the join), so the tape
    # runs along every joint and meets up between walls, floors and ceilings
    edge = np.minimum(np.minimum(xx, N - 1 - xx), np.minimum(yy, N - 1 - yy))
    ragged = 34 + 6 * (noise(64, 41) - .5) + .8 * (noise(2, 44) - .5)   # the tape's edge wanders a little, with tiny fibres
    tape = np.clip(ragged - edge, 0, 1)
    weave = (np.sin(xx * 1.6) * np.sin(yy * 1.6)) * .025 + (noise(4, 42) - .5) * .06   # the cloth weave showing through
    wrinkle = cv2.GaussianBlur(noise(16, 43), (0, 0), 3) - .5
    silver = np.clip(col(0xA3A6AB) * (1 + weave + wrinkle * .18)[..., None], 0, 1)
    img = img * (1 - tape[..., None]) + silver * tape[..., None]
    img = blend(img, np.clip(1.5 - np.abs(ragged - edge), 0, 1) * (edge < ragged + 2), 0x6E7176, .45)   # its edge, a shade darker
    TAPE['pandafilm'] = tape
    return img
TAPE = {}
save(panda(), 'pandafilm')
print('panda ok')

# ---- the uploader's maps: one folder per wallpaper, named for the boxes in Spray/Wallpaper Creator ----
#   main.png       Main Texture   (the colours)
#   bump.png       Bump Map       (a normal map: the folds, crinkles and grout catch the light)
#   occlusion.png  Occlusion Map  (creases a little darker)
#   gloss.png      Gloss Map      (white = shiny, black = matt)
#   emission.png   Emission Map   (only where something glows: the neon leaves and rings)
import shutil
SHINE = {   # name: (gloss 0-1, bump strength, glows)
    'cropcircles_wall': (.35, 1.0, True), 'cropcircles_floor': (.70, 2.0, False), 'cropcircles_ceiling': (.30, .6, True),
    'growtent_wall': (.85, 3.0, False), 'growtent_floor': (.25, 1.5, False), 'growtent_ceiling': (.85, 3.0, False),
    'pandafilm': (.88, 2.5, False)}   # panda film: glossy plastic, like the real sheet
def maps(name, gloss, bump, glows):
    d = os.path.join(W, name); os.makedirs(d, exist_ok=True)
    src = os.path.join(W, name + '.png'); shutil.move(src, os.path.join(d, 'main.png'))
    for old in ('_spec', '_normal'):
        if os.path.exists(os.path.join(W, name + old + '.png')): os.remove(os.path.join(W, name + old + '.png'))
    a = np.array(Image.open(os.path.join(d, 'main.png')).convert('RGB')).astype(np.float32) / 255
    h = cv2.GaussianBlur(a.mean(axis=2), (0, 0), 1.5)
    hp = np.pad(h, 16, mode='wrap')   # wrapped, so the maps tile like the texture
    gx = cv2.Sobel(hp, cv2.CV_32F, 1, 0, ksize=3)[16:-16, 16:-16] * bump; gy = cv2.Sobel(hp, cv2.CV_32F, 0, 1, ksize=3)[16:-16, 16:-16] * bump
    n = np.dstack([-gx, -gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(os.path.join(d, 'bump.png'))
    wide = cv2.GaussianBlur(hp, (0, 0), 8)[16:-16, 16:-16]
    ao = np.clip(1 - np.clip(wide - h, 0, 1) * 4 * bump, .6, 1)
    Image.fromarray((ao * 255).astype(np.uint8), 'L').convert('RGB').save(os.path.join(d, 'occlusion.png'))
    g = np.full((N, N), gloss, np.float32)
    if name in TAPE: g = g * (1 - TAPE[name]) + .5 * TAPE[name]   # duct tape: a duller shine than the poly
    Image.fromarray((g * 255).astype(np.uint8), 'L').convert('RGB').save(os.path.join(d, 'gloss.png'))
    if glows:   # the neon green bits glow, softly
        m = np.clip((a[..., 1] - np.maximum(a[..., 0], a[..., 2]) - .12) * 4, 0, 1)[..., None]
        Image.fromarray((np.clip(a * m * .7, 0, 1) * 255).astype(np.uint8)).save(os.path.join(d, 'emission.png'))
for k, (gl, bp, gw) in SHINE.items(): maps(k, gl, bp, gw)
# panda film is uploaded three times, once per wallpaper type (the Workshop keeps walls, floors and ceilings apart):
# the same sheet in pandafilm/ (Wall), pandafilm_floor/ (Floor) and pandafilm_ceiling/ (Ceiling)
for t in ('floor', 'ceiling'):
    d = os.path.join(W, 'pandafilm_' + t); shutil.rmtree(d, ignore_errors=True); shutil.copytree(os.path.join(W, 'pandafilm'), d)
print('maps ok')
