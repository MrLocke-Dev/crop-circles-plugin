# A Rust-sized room (3x3 blocks, 9 m x 9 m, one 3 m storey) papered with panda film on the walls, floor and ceiling,
# lit by a lamp near the ceiling, using the texture's own bump, and occlusion maps (no gloss map: Rust's plain plastic look).
import numpy as np, cv2
from PIL import Image
D = '/home/claude/crop-circles-plugin/images/wallpaper/'
def load(f, rgb=True):
    a = np.array(Image.open(f).convert('RGBA')).astype(np.float32) / 255
    return a
TEX = {k: {m: load(f'{D}{k}/{m}.png') for m in ('main', 'bump', 'occlusion')} for k in ('pandafilm', 'pandafilm_floor', 'pandafilm_ceiling')}
for k in TEX: TEX[k]['bump'] = cv2.GaussianBlur(TEX[k]['bump'], (0, 0), 2.0)   # smooths the 8-bit steps in the bump map
W, H = 1600, 900
cam = np.array([6.2, 1.55, 8.4]); look = np.array([2.6, 1.25, 0.0])
f = look - cam; f /= np.linalg.norm(f); r = np.cross(f, [0, 1, 0]); r /= np.linalg.norm(r); u = np.cross(r, f)
fov = np.tan(np.radians(68) / 2)
px, py = np.meshgrid((np.arange(W) + .5) / W * 2 - 1, 1 - (np.arange(H) + .5) / H * 2)
d = f[None, None] + px[..., None] * fov * r + py[..., None] * fov * (H / W) * u
d /= np.linalg.norm(d, axis=2, keepdims=True)
# planes: (axis, value, normal sign, texture, tangent axis for u, axis for v)
planes = [(2, 0.0, 1, 'pandafilm', 0, 1), (0, 0.0, 1, 'pandafilm', 2, 1), (0, 9.0, -1, 'pandafilm', 2, 1), (2, 9.0, -1, 'pandafilm', 0, 1),
          (1, 0.0, 1, 'pandafilm_floor', 0, 2), (1, 3.0, -1, 'pandafilm_ceiling', 0, 2)]
best = np.full((H, W), np.inf); out = np.zeros((H, W, 3), np.float32)
light = np.array([4.5, 2.6, 4.2]); light2 = np.array([7.5, 2.4, 7.5])
for ax, val, sg, tex, ua, va in planes:
    t = (val - cam[ax]) / np.where(np.abs(d[..., ax]) < 1e-6, 1e-6, d[..., ax])
    p = cam[None, None] + d * t[..., None]
    ok = (t > 0) & (t < best) & np.all((p >= -1e-3) & (p <= np.array([9, 3, 9]) + 1e-3), axis=2)
    if not ok.any(): continue
    best = np.where(ok, t, best)
    T = TEX[tex]; N = T['main'].shape[0]
    uu = (p[..., ua] / 3.0) % 1; vv = 1 - (p[..., va] / 3.0) % 1   # one picture per 3 m block
    mx = (uu * N).astype(np.float32); my = (vv * N).astype(np.float32)
    def samp(img): return cv2.remap(img, mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)
    alb, bump, occ = samp(T['main']), samp(T['bump']) * 2 - 1, samp(T['occlusion'])[..., 0]
    gl, sp = np.full(occ.shape, .5, np.float32), np.full(occ.shape, .04, np.float32)   # plain plastic, no gloss map
    n0 = np.zeros(3); n0[ax] = sg; tu = np.zeros(3); tu[ua] = 1; tv = np.zeros(3); tv[va] = -1
    n = bump[..., 0:1] * tu + bump[..., 1:2] * tv + bump[..., 2:3] * n0
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    view = -d
    col = alb[..., :3] * (.28 + .08 * max(sg * (ax == 1), 0))  # ambient bounce off the white film, a little more on the floor
    for L, power in ((light, 1.0), (light2, .45)):
        lv = L - p; dist = np.linalg.norm(lv, axis=2, keepdims=True); lv /= dist
        att = power * 11 / (dist[..., 0] ** 2 + 3)
        ndl = np.clip((n * lv).sum(2), 0, 1)
        hv = lv + view; hv /= np.linalg.norm(hv, axis=2, keepdims=True)
        ndh = np.clip((n * hv).sum(2), 0, 1)
        exp = 2 ** (gl * 9 + 1)
        spec = (sp + (1 - sp) * (1 - np.clip((hv * view).sum(2), 0, 1)) ** 5) * ndh ** exp * (exp + 8) / 8   # Fresnel: plastic shines most at a glancing angle
        col = col + alb[..., :3] * (ndl * att)[..., None] + (spec * att)[..., None] * .55
    # the room's corners a little darker
    edge = np.minimum.reduce([p[..., 0], 9 - p[..., 0], p[..., 1], 3 - p[..., 1], p[..., 2], 9 - p[..., 2]])
    other = [i for i in range(3) if i != ax]
    cdist = np.minimum.reduce([np.minimum(p[..., i] - 0, (9 if i != 1 else 3) - p[..., i]) for i in other])
    col *= (occ * (.6 + .4 * np.clip(cdist / .6, 0, 1)))[..., None]
    out = np.where(ok[..., None], col, out)
img = np.clip(1 - np.exp(-out * 1.55), 0, 1) ** (1 / 1.0)
Image.fromarray((img * 255).astype(np.uint8)).save('/home/claude/crop-circles-plugin/images/wallpaper/pandafilm_room.png')
# the BASE SKINS card picture: a square from the room's left corner, so it reads as a papered base, not a grey square
Image.fromarray((img * 255).astype(np.uint8)).crop((250, 110, 830, 690)).resize((256, 256), Image.LANCZOS).save(
    '/home/claude/crop-circles-plugin/images/wp_pandafilm.png')
print('ok')
