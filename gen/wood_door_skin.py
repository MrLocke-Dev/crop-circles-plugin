# The wooden door skin (images/wood_door_skin.png, 2048x2048 like Rust's), laid out like the armored door and the sheet
# metal door. Rust's wooden door uses a shared sheet (models/logwood_window_doors_bc.png); gen/uv_bake.py tells which texel
# sits where on the door, so: a thick neon green frame round both faces of the door, its edges, the back's cross braces
# and the handle neon green; every other part of the door one flat purple, the double door's panel colour, with a hint of
# the wood grain; the armored door's leaves on both faces. Parts of the sheet the door doesn't use are left as Rust's.
import os, sys, numpy as np, cv2
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images'); sys.path.insert(0, G)
from uv_bake import bake
NEON = np.array([0x9B, 0xE3, 0x3A], np.float32) / 255
DOOR = np.array([49, 42, 58], np.float32) / 255                            # the double door skin's panel purple
rgb = np.asarray(Image.open(os.path.join(R, 'models', 'logwood_window_doors_bc.png')).convert('RGB')).astype(np.float32) / 255
H, W = rgb.shape[:2]
pos, nrm = bake(os.path.join(R, 'models', 'door_wood.obj'), W, H)
used = ~np.isnan(pos[..., 0]); used = cv2.dilate(used.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0   # a little bleed
p = np.nan_to_num(pos); x, y, z = p[..., 0], p[..., 1], p[..., 2]
X0, X1, Y0, Y1, B = -1.21, 0.0, 0.0, 2.11, 0.095                           # the door's outline and the frame's width (m)
frame = (x < X0 + B) | (x > X1 - B) | (y < Y0 + B) | (y > Y1 - B)
edge = np.abs(nrm[..., 2]) < .6                                            # the door's edges
brace = (nrm[..., 2] < -.6) & (z < -.04)                                   # the cross braces standing off the back
handle = (y > 1.0) & (y < 1.13) & (x < -1.0) & (x > -1.15) & ((z > .055) | (z < -.045))
g = (frame | edge | brace | handle) & used
fill = np.zeros((H, W), np.float32); fill[used] = 1
green = cv2.GaussianBlur(g.astype(np.float32), (0, 0), .8) * fill
lum = rgb @ np.array([.299, .587, .114], np.float32)
flat = fill * (1 - green)
shade = np.clip((lum / np.median(lum[flat > .5])) ** .25, .8, 1.15)
gshade = np.clip((lum / np.median(lum[green > .5])) ** .6, .55, 1.15)
out = rgb * (1 - fill)[..., None] + (NEON * gshade[..., None]) * green[..., None] + (DOOR * shade[..., None]) * flat[..., None]
# the armored door's leaves, drawn on the door's face plane (x across, y up) and looked up per texel on both faces
leaf = np.asarray(Image.open(os.path.join(D, 'leaf.png')).convert('RGBA'))[..., 3].astype(np.float32) / 255
def leafmask(cx, cy, size):                                                # leaf alpha at each texel, from its 3D x, y
    lh, lw = leaf.shape; u = ((x - cx) / size + .5) * lw; v = (.5 - (y - cy) / size) * lh
    ok = (u >= 0) & (u < lw) & (v >= 0) & (v < lh)
    a = np.zeros_like(x); a[ok] = leaf[v[ok].astype(int), u[ok].astype(int)]; return a
face = (np.abs(nrm[..., 2]) > .6) & (flat > .5)
a = np.zeros_like(x)
for cx, cy, size, al in [(-1.0, 1.88, .13, .6), (-.21, 1.88, .13, .6), (-.6, 1.16, .3, .75), (-.6, .55, .55, .75)]:
    a = np.maximum(a, leafmask(cx, cy, size) * al)
a *= face
out = out * (1 - a[..., None]) + NEON * a[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(D, 'wood_door_skin.png')); print('ok')
