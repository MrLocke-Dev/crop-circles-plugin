# The armored door skin (images/door_skin.png, 1024x1024 like Rust's), made the same way as the others: Rust's own texture
# (models/metal_door_tier2_bc.png), made like the vending machine and the boxes: its riveted panels the UI's purple and its
# frame, edges, slot surrounds, hinge and lock plates neon green (like the boxes' iron bands), wear and shading kept. The
# rust streaks and rusty rivets stay Rust's. Weed leaves on the panels.
import os, numpy as np, cv2
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images')
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
rgb = np.asarray(Image.open(os.path.join(R, 'models', 'metal_door_tier2_bc.png')).convert('RGB')).astype(np.float32) / 255
hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV); h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
lum = rgb @ np.array([.299, .587, .114], np.float32)
rust = (1 - ramp(h, 40, 48)) * ramp(s, .36, .48) * ramp(v, .08, .14)     # orange rust and rusty rivets: kept
metal = 1 - rust
frame = np.zeros_like(lum); frame[:852] = 1                                # the two door faces' frames and the gap between them
frame[62:797, 66:447] = 0; frame[62:808, 566:950] = 0                       # ... but not the riveted panels
for x0, y0, x1, y1 in [(143, 176, 370, 304), (644, 176, 872, 304),        # the raised viewing-slot surrounds
                       (64, 188, 106, 332), (64, 536, 106, 676),           # hinge plates, outer face
                       (912, 186, 952, 332), (912, 534, 952, 680),         # hinge plates, inner face
                       (402, 344, 527, 522), (550, 344, 610, 522)]:        # lock plates
    frame[y0:y1, x0:x1] = 1
for x0, y0, x1, y1 in [(165, 198, 348, 282), (668, 198, 850, 282)]: frame[y0:y1, x0:x1] = 0   # the slot hatch itself stays purple
frame[855:947, 175:1024] = 1                                               # the long edge strips (the door's thickness)
frame = cv2.GaussianBlur(frame, (0, 0), 1.2) * metal
panel = metal * (1 - frame)
def paint(mask, col, gain):
    ref = np.median(lum[mask > .5]); return np.clip(np.array(col, np.float32) / 255 * gain * (lum / ref)[..., None], 0, 1)
out = rgb * rust[..., None] + paint(panel, PURPLE, 1.15) * panel[..., None] + paint(frame, NEON, 1.0) * frame[..., None]
img = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).convert('RGBA')
leaf = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
tint = Image.new('RGBA', leaf.size, NEON + (255,)); tint.putalpha(leaf.split()[3]); leaf = tint
panels = np.zeros_like(lum); panels[340:800, 60:450] = 1; panels[340:800, 560:950] = 1; panels[60:330, 60:450] = 1; panels[60:330, 560:950] = 1
panels[170:310, 140:370] = 0; panels[170:310, 640:875] = 0                  # not over the viewing slots
OK = (panels * panel) > .5
def put(cx, cy, size, rot=0, alpha=.6):
    p = leaf.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
    p.putalpha(p.split()[3].point(lambda a: int(a * alpha)))
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
    a = np.minimum(np.asarray(layer.split()[3]), OK * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
for cx, cy, size, rot in [(255, 660, 230, -8), (755, 660, 230, 8),        # big leaf on the lower panel, both faces
                          (240, 430, 110, 15), (770, 430, 110, -15),       # middle panels
                          (95, 120, 60, -20), (420, 120, 60, 20), (600, 120, 60, -20), (915, 120, 60, 20)]:   # top corners
    put(cx, cy, size, rot)
img = img.convert('RGB'); img.save(os.path.join(D, 'door_skin.png'))
# The armored double door's texture (models/dbl_metal_door_tier2_bc.png, 2048x1024) is this one with its mirror image beside
# it, pixel for pixel, so its skin (images/door_double_skin.png) is this skin and its mirror: both doors match exactly.
dbl = Image.new('RGB', (2048, 1024)); dbl.paste(img, (0, 0)); dbl.paste(img.transpose(Image.FLIP_LEFT_RIGHT), (1024, 0))
dbl.save(os.path.join(D, 'door_double_skin.png')); print('ok')
