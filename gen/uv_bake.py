# Bakes each texel's 3D position and face normal from an .obj into its texture layout, so a skin can be laid out by where
# a texel sits on the model (a frame round a door's outline, a leaf centred on its face). bake(obj, W, H) -> pos (H,W,3)
# with NaN where no face, nrm (H,W,3).
import numpy as np
from obj_load import load
def bake(path, W, H):
    V, T, F, O = load(path); V = np.array(V, np.float64); T = np.array(T, np.float64)
    pos = np.full((H, W, 3), np.nan); nrm = np.zeros((H, W, 3))
    for vi, ti in F:
        vi, ti = list(vi), list(ti)
        for k in range(1, len(vi) - 1):
            P = V[[vi[0], vi[k], vi[k + 1]]]; uv = T[[ti[0], ti[k], ti[k + 1]]] % 1
            q = np.stack([uv[:, 0] * W, (1 - uv[:, 1]) * H], 1)
            n = np.cross(P[1] - P[0], P[2] - P[0]); n = n / (np.linalg.norm(n) + 1e-12)
            x0, y0 = np.floor(q.min(0)).astype(int); x1, y1 = np.ceil(q.max(0)).astype(int)
            x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, W - 1), min(y1, H - 1)
            if x1 < x0 or y1 < y0: continue
            d = (q[1, 1] - q[2, 1]) * (q[0, 0] - q[2, 0]) + (q[2, 0] - q[1, 0]) * (q[0, 1] - q[2, 1])
            if abs(d) < 1e-9: continue
            xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
            l0 = ((q[1, 1] - q[2, 1]) * (xs - q[2, 0]) + (q[2, 0] - q[1, 0]) * (ys - q[2, 1])) / d
            l1 = ((q[2, 1] - q[0, 1]) * (xs - q[2, 0]) + (q[0, 0] - q[2, 0]) * (ys - q[2, 1])) / d
            l2 = 1 - l0 - l1; m = (l0 >= -.01) & (l1 >= -.01) & (l2 >= -.01)
            p3 = l0[..., None] * P[0] + l1[..., None] * P[1] + l2[..., None] * P[2]
            pos[y0:y1 + 1, x0:x1 + 1][m] = p3[m]; nrm[y0:y1 + 1, x0:x1 + 1][m] = n
    return pos, nrm
