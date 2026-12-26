# The custom wallpapers for the cupboard's BASE SKINS panel: panda film, 1024x1024 and seamless (it tiles). Full size in images/wallpaper/ (these are uploaded to the Workshop), and a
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
