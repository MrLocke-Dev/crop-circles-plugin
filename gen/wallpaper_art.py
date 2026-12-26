# The custom wallpaper for the cupboard's BASE SKINS panel: PANDA FILM, the glossy white side of black-and-white grow
# poly, with silver duct tape round every edge. 2048x2048 (tick High Quality in the uploader) and seamless: one picture
# per 3 m block face, so the tape runs along every block joint and meets up between walls, floors and ceilings.
#
# Everything is built from a height field first (the sheet's drape, its packing creases, small crinkles, the tape and its
# cloth weave), so the colours, the bump map, the shading and the gloss all agree with each other.
#
# Writes one folder per upload, with a file for each box in Spray/Wallpaper Creator:
#   images/wallpaper/pandafilm/          (Wall)      main.png, bump.png, occlusion.png, gloss.png
#   images/wallpaper/pandafilm_floor/    (Floor)     the same sheet
#   images/wallpaper/pandafilm_ceiling/  (Ceiling)   the same sheet
# and images/wp_pandafilm.png (128x128) for the panel's card, on the canvas and in game.
import os, shutil, numpy as np, cv2
from PIL import Image
D = os.path.join(os.path.dirname(__file__), '..', 'images'); W = os.path.join(D, 'wallpaper'); os.makedirs(W, exist_ok=True)
N = 2048
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
def col(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], np.float32) / 255
def noise(cells_x, cells_y, seed):
    # smooth noise that tiles: random values on a coarse grid, wrapped and scaled up with cubic smoothing
    r = np.random.default_rng(seed).random((cells_y, cells_x)).astype(np.float32)
    r = np.tile(r, (3, 3)); r = cv2.resize(r, (N * 3, N * 3), interpolation=cv2.INTER_CUBIC)[N:2 * N, N:2 * N]
    return (r - r.min()) / (r.max() - r.min()) * 2 - 1
def wrapblur(a, s):
    p = int(s * 4) + 2; return cv2.GaussianBlur(np.pad(a, p, mode='wrap'), (0, 0), s)[p:-p, p:-p]
def grad(h):
    hp = np.pad(h, 2, mode='wrap')
    return cv2.Sobel(hp, cv2.CV_32F, 1, 0, ksize=3)[2:-2, 2:-2] / 8, cv2.Sobel(hp, cv2.CV_32F, 0, 1, ksize=3)[2:-2, 2:-2] / 8

# ---- the sheet ----
# drape: long soft folds, mostly up and down (a sheet hangs), a few wider swells
drape = noise(5, 2, 31) * 1.0 + noise(9, 4, 32) * .45 + noise(3, 3, 37) * .5
drape = wrapblur(drape, 18) * 9.0
# packing creases: the roll was folded, so faint straight lines cross the sheet (each a sharp little ridge)
crease = np.zeros((N, N), np.float32)
rng = np.random.default_rng(40)
for k in range(2):   # across: soft ridges, fading in and out along their length
    y0 = rng.uniform(300, N - 300); wob = noise(4, 1, 50 + k) * 10; fade = np.clip(noise(5, 1, 70 + k) * 1.2 + .4, 0, 1)
    crease += np.exp(-((yy - y0 - wob) ** 2) / 60.0) * fade * rng.uniform(.5, .8)
for k in range(2):   # down
    x0 = rng.uniform(300, N - 300); wob = noise(1, 4, 60 + k) * 10; fade = np.clip(noise(1, 5, 80 + k) * 1.2 + .4, 0, 1)
    crease += np.exp(-((xx - x0 - wob) ** 2) / 60.0) * fade * rng.uniform(.5, .8)
# small crinkles where it's been handled: short, soft, here and there
crinkle = (noise(48, 48, 33) * .6 + noise(96, 96, 34) * .4) * np.clip(noise(6, 6, 35) * 1.4 + .3, 0, 1)
crinkle = wrapblur(crinkle, 1.6)
sheet_h = drape + crease * 1.6 + crinkle * 1.1

# ---- the duct tape, round all four edges (half of each strip on each side of the joint) ----
edge = np.minimum(np.minimum(xx, N - 1 - xx), np.minimum(yy, N - 1 - yy))
# Rust lays one picture per block face, upright, edges on the joints (checked with a test grid in game). A little of
# each edge is hidden (the floor covers about 3% at the bottom of a wall, and walls overlap at corners), so the tape is
# wide enough that plenty of it still shows: 120 px each side of the joint (about 18 cm, a 35 cm strip across it)
width = 120 + noise(24, 24, 41) * 6 + noise(256, 256, 44) * 1.2       # the edge wanders a little and has tiny fibres
tape = np.clip((width - edge) / 1.2, 0, 1)
# two layers where the strips cross at the corners
ex, ey = np.minimum(xx, N - 1 - xx), np.minimum(yy, N - 1 - yy)
both = np.clip((width - ex) / 1.2, 0, 1) * np.clip((width - ey) / 1.2, 0, 1)
# the cloth scrim in the tape: a fine square weave, a little uneven
wx, wy = xx + noise(64, 64, 45) * 1.5, yy + noise(64, 64, 46) * 1.5
weave = (np.sin(wx * 2 * np.pi / 7.0) ** 2 + np.sin(wy * 2 * np.pi / 7.0) ** 2) * .5
# wrinkles across the tape where it was pressed down by hand
along = np.where(ex < ey, yy, xx)                                      # the direction the strip runs
wrinkle = np.sin(along * 2 * np.pi / rng.uniform(90, 110) + noise(6, 6, 47) * 4) * np.clip(noise(10, 10, 48), 0, 1)
tape_h = 2.2 + both * .6 + weave * .18 + wrinkle * .55
height = sheet_h * (1 - tape) + (sheet_h * .25 + tape_h) * tape       # the tape follows the sheet's folds a little

# ---- colours ----
nx, ny = grad(height); nz = np.ones_like(nx)
ln = np.sqrt(nx * nx + ny * ny + nz * nz); nx, ny, nz = nx / ln, ny / ln, nz / ln
L = np.array([-.45, -.55, .7]); L /= np.linalg.norm(L)              # a soft light from the top left, baked in lightly
lit = np.clip(nx * L[0] + ny * L[1] + nz * L[2], 0, 1)
shade = .86 + .14 * (lit - lit.mean()) / (lit.std() * 3 + 1e-6)
# the poly: a cool off-white, faintly milky where it's thin, a few greyish handling marks
poly = np.ones((N, N, 3), np.float32) * col(0xF1F2EF)
milky = np.clip(noise(7, 7, 51), 0, 1)[..., None] * .025
grime = np.clip(noise(12, 12, 52) - .55, 0, 1)[..., None] * .10 * np.clip(noise(3, 3, 53) + .2, 0, 1)[..., None]
poly = poly - milky - grime * np.array([1, 1, .9])
poly *= shade[..., None]
# the tape: silver grey, the weave showing, darker on the double layer, a light edge where it lifts
silver = np.ones((N, N, 3), np.float32) * col(0xA8A9AB)
silver *= (1 + (weave - .5) * .06 + wrinkle * .05 - both * .08)[..., None]
silver *= (.8 + .4 * shade)[..., None]
lip = np.clip(1 - np.abs(edge - width) / 2.0, 0, 1)
silver += (lip * .08)[..., None]
img = poly * (1 - tape[..., None]) + silver * tape[..., None]
# the thin black of the other side showing right at the joint, and a soft shadow on the poly beside the tape
gap = np.clip(1 - edge / 1.5, 0, 1); img = img * (1 - gap[..., None] * .5) + col(0x2A2A2C) * gap[..., None] * .5
shadow = np.clip(1 - (edge - width) / 6, 0, 1) * (1 - tape); img *= (1 - shadow * .10)[..., None]
img = np.clip(img, 0, 1)

# ---- the maps ----
def write(folder):
    d = os.path.join(W, folder); os.makedirs(d, exist_ok=True)
    Image.fromarray((img * 255 + .5).astype(np.uint8)).save(os.path.join(d, 'main.png'))
    # bump: a tangent-space normal map from the height field
    gx, gy = grad(height); s = 1.4
    n = np.dstack([-gx * s, -gy * s, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(os.path.join(d, 'bump.png'))
    # occlusion: deep spots a little darker (the troughs of the folds, under the tape's lip, the double layer's edges)
    wide = wrapblur(height, 10)
    ao = np.clip(1 - np.clip(wide - height, 0, None) * .22 - shadow * .15, .6, 1)
    Image.fromarray((ao * 255 + .5).astype(np.uint8), 'L').convert('RGB').save(os.path.join(d, 'occlusion.png'))
    # gloss: Rust reads this the way Unity's specular maps work: the colour (RGB) is how much the surface mirrors, like
    # metal when it's bright (a white gloss map made the first upload look like chrome), and alpha is the smoothness.
    # Plastic mirrors very little (about 4%) but is smooth, so: dark RGB, a high alpha for the poly, lower for the tape.
    smooth = .72 - grime[..., 0] * .6
    smooth = smooth * (1 - tape) + (.42 + (weave - .5) * .06) * tape
    spec = np.full((N, N), .045, np.float32) * (1 - tape) + .06 * tape
    g = np.dstack([spec, spec, spec, np.clip(smooth, 0, 1)])
    Image.fromarray((g * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(d, 'gloss.png'))
for f in ('pandafilm', 'pandafilm_floor', 'pandafilm_ceiling'): write(f)
Image.fromarray((img * 255 + .5).astype(np.uint8)).resize((128, 128), Image.LANCZOS).save(os.path.join(D, 'wp_pandafilm.png'))
for old in os.listdir(W):   # nothing else left behind
    if old.endswith('.png') and old != 'pandafilm_room.png': os.remove(os.path.join(W, old))
print('ok')
