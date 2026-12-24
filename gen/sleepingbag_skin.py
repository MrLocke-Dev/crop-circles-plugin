# The sleeping bag skin (images/sleepingbag_skin.png, 1024x1024 like Rust's), made the same way as the others: Rust's own
# texture (models/sleepingbag_leather_bc.png) with its brown leather, sewn-on patches and stitching recoloured the UI's
# purple (the only green outside is the leaves), and the fur lining (the inside) neon green too, wear and shading kept; the grey around the pieces stays Rust's. Weed leaves on the leather.
import os, numpy as np
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
rgb = np.asarray(Image.open(os.path.join(R, 'models', 'sleepingbag_leather_bc.png')).convert('RGB')).astype(np.float32) / 255
mx, mn = rgb.max(2), rgb.min(2); val = mx; sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
brown = ramp(sat, .16, .22) * (1 - ramp(val, .44, .52))                 # dark brown: leather and patches (not the fur, not the grey)
patch = brown * ramp(sat, .38, .46)                                     # the redder, more saturated patches and stitching
import cv2                                                              # dirt specks aren't patches: keep only big pieces
n, lab, st, _ = cv2.connectedComponentsWithStats((patch > .3).astype(np.uint8), 8)
big = np.isin(lab, [i for i in range(1, n) if st[i, cv2.CC_STAT_AREA] >= 120]).astype(np.float32)
patch *= cv2.dilate(big, np.ones((3, 3), np.uint8))
leather = brown * (1 - ramp(sat, .38, .46))
lum = rgb @ np.array([.299, .587, .114], np.float32)
fur = ramp(sat, .18, .26) * ramp(val, .46, .54) * (1 - brown)            # the tan fur lining (the inside)
fur[:170, 930:] = np.maximum(fur[:170, 930:], ramp(sat, .08, .18)[:170, 930:])   # and the fur fringe cards (top corner)
def paint(mask, hexcol):
    sel = lum[mask > .5]; ref = np.median(sel) if sel.size else .3; col = np.array(hexcol, np.float32) / 255
    return np.clip(col * (lum / ref)[..., None], 0, 1)
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
keep = np.clip(1 - brown - fur, 0, 1)[..., None]
out = rgb * keep + paint(leather, PURPLE) * leather[..., None] + paint(patch, PURPLE) * patch[..., None] + paint(fur, NEON) * fur[..., None]
img = Image.fromarray((out * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA'); OK = (leather + patch) > .5
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), OK * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(260, 160, 120, 0), (450, 260, 110, 25), (330, 300, 80, -20),           # the underside
                          (440, 510, 100, 15), (260, 690, 110, -10), (420, 880, 90, 20), (580, 600, 90, -25),
                          (110, 820, 70, 30), (590, 800, 80, 10), (220, 450, 70, -15)]:          # the top
    put(cx, cy, size, rot)
img.convert('RGB').save(os.path.join(D, 'sleepingbag_skin.png'))
print('ok')
