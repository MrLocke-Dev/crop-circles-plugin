# A quick 3D check view of a Rust model with a texture on it (for checking only, not Rust's lighting), from a few angles.
# python3 gen/skin_view.py MODEL.obj TEXTURE.png OUT.png [--nrm NORMAL.png] [--compare ORIGINAL.png] [--yaw 25,-35,150]
import os, sys, argparse, numpy as np
from PIL import Image, ImageDraw, ImageFont
G = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, G)
from obj_load import load
ap = argparse.ArgumentParser(); ap.add_argument('model'); ap.add_argument('tex'); ap.add_argument('out')
ap.add_argument('--nrm'); ap.add_argument('--compare'); ap.add_argument('--yaw', default='25,-35,150'); ap.add_argument('--pitch', type=float, default=-12); ap.add_argument('--half', action='store_true')  # one side only (x > 0), e.g. one glove
a = ap.parse_args()
V, T, F, O = load(a.model)
if a.half:
    keep = [i for i, (vi, _) in enumerate(F) if V[vi, 0].mean() > 0]; F = [F[i] for i in keep]; O = [O[i] for i in keep]
def tex(p): return np.asarray(Image.open(p).convert('RGB')).astype(np.float32) / 255
NRM = tex(a.nrm) if a.nrm else None
used = np.unique(np.array([vi for vi, _ in F]).ravel()); lo, hi = V[used].min(0), V[used].max(0); C = (lo + hi) / 2; R = np.linalg.norm(hi - lo) / 2
def view(TEX, yaw, W=700, H=700):
    TH, TW = TEX.shape[:2]
    cy, sy = np.cos(np.radians(yaw)), np.sin(np.radians(yaw)); Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    cx, sx = np.cos(np.radians(a.pitch)), np.sin(np.radians(a.pitch)); Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    P = (V - C) @ (Rx @ Ry).T; k = min(W, H) * 0.46 / R
    X = P[:, 0] * k + W / 2; Y = H / 2 - P[:, 1] * k; Z = P[:, 2]
    img = np.zeros((H, W, 3), np.float32) + [0.08, 0.08, 0.09]; zb = np.full((H, W), -1e9, np.float32)
    L = np.array([0.4, 0.6, 0.7]); L /= np.linalg.norm(L)
    for (vi, ti), o in zip(F, O):
        i0, i1, i2 = vi; n = np.cross(P[i1] - P[i0], P[i2] - P[i0]); nl = np.linalg.norm(n)
        if nl < 1e-12 or n[2] <= 0: continue
        n /= nl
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
        if 'screen' in (o or ''):
            col = np.broadcast_to(np.array([0.05, 0.12, 0.05], np.float32), m.shape + (3,)); shade = 0.35 + 0.65 * max(0, n @ L)
        else:
            uv = T[ti]; u = w0 * uv[0, 0] + w1 * uv[1, 0] + w2 * uv[2, 0]; v = w0 * uv[0, 1] + w1 * uv[1, 1] + w2 * uv[2, 1]
            u %= 1; v %= 1
            col = TEX[np.clip(((1 - v) * TH).astype(int), 0, TH - 1), np.clip((u * TW).astype(int), 0, TW - 1)]
            shade = 0.35 + 0.65 * max(0, n @ L)
            if NRM is not None:
                NH, NW = NRM.shape[:2]; e1, e2 = P[i1] - P[i0], P[i2] - P[i0]; du1, dv1 = uv[1] - uv[0]; du2, dv2 = uv[2] - uv[0]; r = du1 * dv2 - du2 * dv1
                if abs(r) > 1e-12:
                    t = (e1 * dv2 - e2 * dv1) / r; bt = (e2 * du1 - e1 * du2) / r; t /= np.linalg.norm(t) + 1e-12; bt /= np.linalg.norm(bt) + 1e-12
                    nm = NRM[np.clip(((1 - v) * NH).astype(int), 0, NH - 1), np.clip((u * NW).astype(int), 0, NW - 1)] * 2 - 1
                    nn = nm[..., :1] * t + nm[..., 1:2] * bt + nm[..., 2:3] * n; nn /= np.linalg.norm(nn, axis=-1, keepdims=True) + 1e-12
                    shade = (0.35 + 0.65 * np.clip(nn @ L, 0, 1))[..., None]
        sub[m] = z[m]; img[y0:y1, x0:x1][m] = (col * shade)[m]
    return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
def sheet(TEX):
    outs = [view(TEX, float(y)) for y in a.yaw.split(',')]
    s = Image.new('RGB', (sum(o.size[0] for o in outs), outs[0].size[1])); x = 0
    for o in outs: s.paste(o, (x, 0)); x += o.size[0]
    return s
ours = sheet(tex(a.tex))
if a.compare:
    rust = sheet(tex(a.compare))
    f = ImageFont.truetype('/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf', 34); f.set_variation_by_name('Condensed Bold')
    c = Image.new('RGB', (ours.size[0], ours.size[1] * 2 + 120), (20, 17, 24)); d = ImageDraw.Draw(c)
    d.text((30, 12), "RUST'S ORIGINAL", font=f, fill=(169, 159, 184)); c.paste(rust, (0, 60))
    d.text((30, 72 + ours.size[1]), 'CROP CIRCLES SKIN', font=f, fill=(155, 227, 58)); c.paste(ours, (0, 120 + ours.size[1]))
    c.save(a.out)
else: ours.save(a.out)
print('ok')
