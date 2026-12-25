# The whole Crop Circles outfit on one figure (a quick check render, not Rust's lighting), front, side and back.
# Rust exports each piece in its own bone space, so each is lifted onto the player here.
# python3 gen/outfit_view.py OUT.png [--rust] [--two]   (--rust: Rust's original textures; --two: the second outfit)
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); sys.path.insert(0, G)
from obj_load import load
RUST = '--rust' in sys.argv; TWO = '--two' in sys.argv; OUT = [a for a in sys.argv[1:] if not a.startswith('--')][0]
#        piece        texture        lift (x, y, z)
PARTS = [('boots', 'boots', (0, 0, 0)), ('pants', 'pants', (0, 0, 0)), ('kilt', 'kilt', (0, .56, 0)),
         ('hoodie', 'hoodie', (0, .65, 0)), ('gloves', 'gloves', (0, .65, 0)), ('chestplate', 'platearmour', (0, .93, .0)),
         ('facemask', 'facemask', (0, .81, -.03))]
if TWO:                                                    # the second outfit: coffee can helmet and roadsign jacket in place of the mask and plate
    PARTS = PARTS[:5] + [('jacket', 'jacket', (0, .65, 0)), ('helmet', 'helmet', (0, 1.44, -.06))]
def img(p): return np.asarray(Image.open(p).convert('RGB')).astype(np.float32) / 255
mesh = []
for piece, tex, off in PARTS:
    V, T, F, O = load(os.path.join(R, 'models', piece + '.obj'))
    t = img(os.path.join(R, 'models', tex + '_bc.png') if RUST else os.path.join(R, 'images', f'outfit_{piece}_skin.png'))
    mesh.append((V + np.array(off), T, F, t, img(os.path.join(R, 'models', tex + '_nrm.png'))))
allv = np.vstack([m[0] for m in mesh]); lo, hi = allv.min(0), allv.max(0); C = (lo + hi) / 2; H0 = hi[1] - lo[1]
def view(yaw, W=600, H=1000):
    out = np.zeros((H, W, 3), np.float32) + [0.08, 0.08, 0.09]; zb = np.full((H, W), -1e9, np.float32)
    cy, sy = np.cos(np.radians(yaw)), np.sin(np.radians(yaw)); Rm = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    L = np.array([0.4, 0.6, 0.7]); L /= np.linalg.norm(L); k = H * .9 / H0
    for V, T, F, TEX, NRM in mesh:
        P = (V - C) @ Rm.T; X = P[:, 0] * k + W / 2; Y = H / 2 - P[:, 1] * k; Z = P[:, 2]
        TH, TW = TEX.shape[:2]; NH, NW = NRM.shape[:2]
        for vi, ti in F:
            i0, i1, i2 = vi; n = np.cross(P[i1] - P[i0], P[i2] - P[i0]); nl = np.linalg.norm(n)
            if nl < 1e-12: continue
            n /= nl; back = n[2] <= 0
            xs, ys = X[vi], Y[vi]; x0, x1 = int(max(0, xs.min())), int(min(W - 1, xs.max()) + 1); y0, y1 = int(max(0, ys.min())), int(min(H - 1, ys.max()) + 1)
            if x1 <= x0 or y1 <= y0: continue
            gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
            d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
            if abs(d) < 1e-9: continue
            w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
            w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d; w2 = 1 - w0 - w1
            m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
            if not m.any(): continue
            z = w0 * Z[i0] + w1 * Z[i1] + w2 * Z[i2]; sub = zb[y0:y1, x0:x1]; m &= z > sub
            if not m.any(): continue
            uv = T[ti]; u = (w0 * uv[0, 0] + w1 * uv[1, 0] + w2 * uv[2, 0]) % 1; v = (w0 * uv[0, 1] + w1 * uv[1, 1] + w2 * uv[2, 1]) % 1
            col = TEX[np.clip(((1 - v) * TH).astype(int), 0, TH - 1), np.clip((u * TW).astype(int), 0, TW - 1)]
            nn = -n if back else n
            e1, e2 = P[i1] - P[i0], P[i2] - P[i0]; du1, dv1 = uv[1] - uv[0]; du2, dv2 = uv[2] - uv[0]; r = du1 * dv2 - du2 * dv1
            shade = np.full(m.shape, 0.35 + 0.65 * max(0, nn @ L))
            if abs(r) > 1e-12 and not back:
                t = (e1 * dv2 - e2 * dv1) / r; bt = (e2 * du1 - e1 * du2) / r; t /= np.linalg.norm(t) + 1e-12; bt /= np.linalg.norm(bt) + 1e-12
                nm = NRM[np.clip(((1 - v) * NH).astype(int), 0, NH - 1), np.clip((u * NW).astype(int), 0, NW - 1)] * 2 - 1
                q = nm[..., :1] * t + nm[..., 1:2] * bt + nm[..., 2:3] * n; q /= np.linalg.norm(q, axis=-1, keepdims=True) + 1e-12
                shade = 0.35 + 0.65 * np.clip(q @ L, 0, 1)
            if back: shade = shade * .45                               # inside surfaces darker
            sub[m] = z[m]; out[y0:y1, x0:x1][m] = (col * shade[..., None])[m]
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8))
views = [view(y) for y in (0, 90, 180, 35)]
s = Image.new('RGB', (600 * len(views), 1000)); [s.paste(v, (600 * i, 0)) for i, v in enumerate(views)]; s.save(OUT); print('ok')
