# A quick 3D view of the vending machine with images/vending_skin.png on it (for checking only), from a few angles.
import os, sys, numpy as np
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); sys.path.insert(0, G)
from obj_load import load
V, T, F, O = load(os.path.join(R, 'models', 'vending_machine.obj'))
tex = np.asarray(Image.open(os.path.join(R, 'images', 'vending_skin.png')).convert('RGB')).astype(np.float32) / 255; TS = tex.shape[0]
def view(yaw, out, W=700, H=900):
    cy, sy = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
    Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); cx, sx = np.cos(np.radians(-12)), np.sin(np.radians(-12))
    Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); M = Rx @ Ry
    P = (V - [0, 1.08, 0]) @ M.T; k = 380
    X = P[:, 0] * k + W / 2; Y = H / 2 - P[:, 1] * k; Z = P[:, 2]
    img = np.zeros((H, W, 3), np.float32) + [0.08, 0.08, 0.09]; zb = np.full((H, W), -1e9, np.float32)
    L = np.array([0.4, 0.6, 0.7]); L /= np.linalg.norm(L)
    for (vi, ti), o in zip(F, O):
        a, b, c = vi; n = np.cross(P[b] - P[a], P[c] - P[a]); nl = np.linalg.norm(n)
        if nl < 1e-12 or n[2] <= 0: continue
        n /= nl; shade = 0.35 + 0.65 * max(0, n @ L)
        xs, ys = X[vi], Y[vi]; x0, x1 = int(max(0, xs.min())), int(min(W - 1, xs.max()) + 1); y0, y1 = int(max(0, ys.min())), int(min(H - 1, ys.max()) + 1)
        if x1 <= x0 or y1 <= y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
        d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(d) < 1e-9: continue
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d; w2 = 1 - w0 - w1
        m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        if not m.any(): continue
        z = w0 * Z[a] + w1 * Z[b] + w2 * Z[c]; sub = zb[y0:y1, x0:x1]; m &= z > sub
        if o == 'vendingmachine_LOD0':
            uv = T[ti]; u = w0 * uv[0, 0] + w1 * uv[1, 0] + w2 * uv[2, 0]; v = w0 * uv[0, 1] + w1 * uv[1, 1] + w2 * uv[2, 1]
            col = tex[np.clip(((1 - v) * TS).astype(int), 0, TS - 1), np.clip((u * TS).astype(int), 0, TS - 1)]
        else: col = np.broadcast_to(np.array([0.05, 0.12, 0.05], np.float32), m.shape + (3,))   # the screen (its own texture)
        sub[m] = z[m]; img[y0:y1, x0:x1][m] = (col * shade)[m]
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(out)
outs = []
for yaw in (25, -35, 150):
    p = f'/tmp/vending_view_{yaw}.png'; view(yaw, p); outs.append(Image.open(p))
sheet = Image.new('RGB', (sum(o.size[0] for o in outs), outs[0].size[1])); x = 0
for o in outs: sheet.paste(o, (x, 0)); x += o.size[0]
sheet.save(os.path.join(R, 'images', 'vending_preview.png')); print('ok')
