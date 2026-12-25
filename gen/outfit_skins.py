# The Crop Circles outfit (images/outfit_<piece>_skin.png), made the same way as the other skins: Rust's own texture
# (models/<piece>_bc.png) with its main colour recoloured the UI's purple and wear and shading kept. Rust, laces, soles,
# buckles and the grey around the pieces stay Rust's; the only green is the weed leaves.
# python3 gen/outfit_skins.py [piece ...]   (pieces: hoodie pants facemask chestplate boots kilt gloves)
import os, sys, numpy as np, cv2
from PIL import Image
G = os.path.dirname(os.path.abspath(__file__)); R = os.path.dirname(G); D = os.path.join(R, 'images'); M = os.path.join(R, 'models')
PURPLE, NEON = (0x2A, 0x24, 0x33), (0x9B, 0xE3, 0x3A)
def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
def band(x, a, b, c, d): return ramp(x, a, b) * (1 - ramp(x, c, d))
def load(name):
    rgb = np.asarray(Image.open(os.path.join(M, name + '_bc.png')).convert('RGB')).astype(np.float32) / 255
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)            # H 0..360, S 0..1, V 0..1
    lum = rgb @ np.array([.299, .587, .114], np.float32)
    return rgb, hsv[..., 0], hsv[..., 1], hsv[..., 2], lum
def clean(mask, area):                                      # drop specks smaller than `area` pixels
    n, lab, st, _ = cv2.connectedComponentsWithStats((mask > .5).astype(np.uint8), 8)
    keep = np.isin(lab, [i for i in range(1, n) if st[i, cv2.CC_STAT_AREA] >= area]).astype(np.float32)
    return mask * cv2.dilate(keep, np.ones((3, 3), np.uint8))
def paint(lum, mask, hexcol, gain=1.0):
    sel = lum[mask > .5]; ref = np.median(sel) if sel.size else .3
    return np.clip(np.array(hexcol, np.float32) / 255 * gain * (lum / ref)[..., None], 0, 1)
def compose(rgb, layers):                                   # layers: [(mask, colour image)]
    cover = np.clip(sum(m for m, _ in layers), 0, 1)
    out = rgb * (1 - cover)[..., None]
    for m, c in layers: out = out + c * m[..., None]
    return out
LEAF = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')
def leaves(out, ok, spots, alpha=.6):
    img = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).convert('RGBA')
    tint = Image.new('RGBA', LEAF.size, NEON + (255,)); tint.putalpha(LEAF.split()[3])
    for cx, cy, size, rot in spots:
        p = tint.resize((size, size), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True)
        p.putalpha(p.split()[3].point(lambda v: int(v * alpha)))
        layer = Image.new('RGBA', img.size, (0, 0, 0, 0)); layer.alpha_composite(p, (int(cx - p.size[0] / 2), int(cy - p.size[1] / 2)))
        a = np.minimum(np.asarray(layer.split()[3]), (ok > .5) * 255).astype(np.uint8); layer.putalpha(Image.fromarray(a)); img.alpha_composite(layer)
    return img.convert('RGB')

def hoodie():                                               # grey cotton -> purple; black hood, cuffs' shading kept
    rgb, h, s, v, lum = load('hoodie')
    cloth = (1 - ramp(s, .16, .26)) * ramp(v, .14, .22)
    logo = np.zeros_like(lum); logo[185:290, 785:905] = 1   # the white chest patch and its badge -> purple too, a leaf on it
    cloth = np.maximum(cloth, logo)
    out = compose(rgb, [(cloth, paint(lum, cloth * (1 - logo), PURPLE))])
    out[logo > .5] = np.array(PURPLE, np.float32) / 255 * 1.1
    return leaves(out, cloth, [(845, 238, 95, 0),                       # on the chest patch
                               (200, 330, 120, -10), (470, 300, 110, 15), (580, 380, 90, -20),  # body front and back
                               (390, 95, 80, 20), (760, 95, 80, -15), (130, 140, 60, 10)])      # sleeves and hood side
def pants():                                                # grey cloth -> purple, the belt a darker purple, buckle kept
    rgb, h, s, v, lum = load('pants')
    cloth = (1 - ramp(s, .16, .26)) * ramp(v, .18, .26)
    belt = cloth.copy(); belt[95:] = 0; cloth[:95] = 0
    out = compose(rgb, [(cloth, paint(lum, cloth, PURPLE)), (belt, paint(lum, belt, PURPLE, .7))])
    return leaves(out, cloth, [(150, 300, 130, -15), (420, 330, 120, 10), (690, 300, 120, -20), (880, 330, 120, 15),
                               (430, 700, 100, 20), (180, 760, 90, -10), (660, 800, 90, 25), (890, 760, 90, -20)])
def metal_and_cloth(name, metal_box, cloth_dark=.75):       # shared by the mask and the chest plate
    rgb, h, s, v, lum = load(name)
    rust = band(h, 0, 2, 38, 46) * ramp(s, .4, .52) * ramp(v, .04, .08)   # orange rust and its edges: kept
    bg = (1 - ramp(np.abs(rgb - .5).max(2), .015, .03))                    # Rust's flat grey around the pieces
    piece = (1 - bg) * (1 - rust)
    metal = np.zeros_like(lum); x0, y0, x1, y1 = metal_box; metal[y0:y1, x0:x1] = 1; metal *= piece
    cloth = piece * (1 - metal)
    out = compose(rgb, [(metal, paint(lum, metal, PURPLE, 1.0)), (cloth, paint(lum, cloth, PURPLE, cloth_dark))])
    return out, metal
def facemask():
    out, metal = metal_and_cloth('facemask', (0, 0, 512, 255))
    return leaves(out, metal, [(115, 185, 60, -10), (365, 185, 70, 10), (180, 60, 45, 20), (330, 70, 45, -15)])
def chestplate():
    out, metal = metal_and_cloth('platearmour', (0, 0, 530, 1024))
    return leaves(out, metal, [(270, 240, 220, -8), (150, 400, 90, 20), (400, 120, 80, -20),
                               (280, 760, 210, 10), (400, 600, 80, -15), (150, 900, 80, 25)])
def boots():                                                # tan leather -> purple; socks (top band) and soles a darker purple; laces kept
    rgb, h, s, v, lum = load('boots')
    leather = np.ones_like(lum); leather[:24] = 0; leather[226:] = 0; leather[172:, 108:] = 0     # the boot shell (not the top band, the welt strip, the grey heel panel)
    sole = band(h, 150, 170, 260, 280) * ramp(s, .08, .14); leather *= 1 - cv2.dilate(sole, np.ones((3, 3), np.uint8))   # the blue-grey sole
    lace = np.zeros_like(lum); lace[35:120, 100:160] = 1; lacekeep = lace * (1 - band(h, 10, 15, 45, 55) * ramp(s, .1, .16)); leather *= 1 - lacekeep   # the laces stay
    leather = cv2.GaussianBlur(leather, (0, 0), .8)
    dark = np.clip(1 - leather - lacekeep, 0, 1)                              # the socks, soles, welt and heel rubber
    out = compose(rgb, [(leather, paint(lum, leather, PURPLE, 1.1)), (dark, paint(lum, dark, PURPLE, .7))])
    return leaves(out, leather, [(60, 105, 34, -15), (195, 105, 34, 15), (128, 160, 30, 0)])
def signpaint(rgb, h, s, v):                                # painted sign colours (white, yellow, blue, green, red), not rust or leather
    white = (1 - ramp(s, .14, .22)) * ramp(v, .55, .65)
    coloured = (ramp(s, .18, .26) * ramp(v, .06, .12) * band(h, 39, 43, 70, 76) + ramp(s, .3, .4) * (ramp(v, .06, .12) * ( band(h, 90, 100, 250, 260)) + ramp(v, .3, .4) * ((1 - ramp(h, 4, 8)) + ramp(h, 340, 350))))
    return np.clip(white + coloured, 0, 1)
def kilt():                                                 # the parking-sign plates -> purple (lettering stays, darker); rusty straps kept
    rgb, h, s, v, lum = load('kilt')
    sign = clean(signpaint(rgb, h, s, v), 60)
    sign = cv2.morphologyEx(sign, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    out = compose(rgb, [(sign, paint(lum, sign, PURPLE, 1.4))])
    return leaves(out, sign, [(720, 95, 120, 10), (725, 300, 120, -10), (725, 920, 110, 15), (660, 640, 70, -20),
                              (700, 760, 70, 20), (60, 95, 60, 0), (260, 95, 60, -15), (760, 450, 50, 0)])
def gloves():                                               # brown leather and the sign plates -> purple; rust kept
    rgb, h, s, v, lum = load('gloves')
    sign = clean(signpaint(rgb, h, s, v), 200)
    plate = cv2.morphologyEx((sign > .5).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((31, 31), np.uint8)).astype(np.float32)
    rust = (1 - ramp(h, 24, 30)) * ramp(s, .62, .72)                       # orange rust and the bolts: kept
    sign = np.maximum(sign, plate * (1 - rust) * ramp(v, .05, .1))         # the darker lettering on the plates too
    olive = band(h, 30, 33, 58, 64) * ramp(s, .35, .45) * ramp(v, .1, .15)    # the shadowed yellow paint (arch, lettering)
    sign = np.maximum(sign, clean(olive, 150)); sign[:, :820] = 0
    leather = ramp(v, .03, .06) * (1 - rust * ramp(v, .25, .3)); leather[:, 820:1760] = 0   # the two glove shells (left) and the side bands (right edge)
    leather = clean(leather, 400)
    out = compose(rgb, [(sign, paint(lum, sign, PURPLE, .75)), (leather, paint(lum, leather, PURPLE, .7))])
    ok = np.clip(sign + leather, 0, 1)
    return leaves(out, ok, [(300, 560, 220, -15), (420, 1400, 220, 10), (1000, 390, 200, 0), (1000, 830, 200, 15),
                            (1580, 1150, 180, -10), (1500, 1500, 160, 20), (1300, 120, 110, 0)])
def jacket():                                               # the roadsign jacket: sign plates -> purple (lettering stays, darker); rusty straps kept
    rgb, h, s, v, lum = load('jacket')
    red = ((1 - ramp(h, 10, 14)) + ramp(h, 335, 345)) * ramp(s, .62, .72) * ramp(v, .18, .24)   # STOP red (hue 0-9); rust sits at ~22
    yellow = band(h, 29, 32, 50, 56) * ramp(s, .5, .6) * ramp(v, .42, .5)                       # yellow plates
    pale = (1 - ramp(s, .24, .3)) * ramp(v, .28, .34)                                             # white plates and grey cloth
    sign = clean(np.clip(signpaint(rgb, h, s, v) + red + yellow + pale, 0, 1), 60)
    sign = cv2.morphologyEx(sign, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    # the red (STOP) plates are dark paint: give them their own brightness reference so they match the kilt's purple
    redp = cv2.morphologyEx(clean(red, 60), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)) * sign
    rest = sign * (1 - redp)
    out = compose(rgb, [(redp, paint(lum, redp, PURPLE, 1.4)), (rest, paint(lum, rest, PURPLE, 1.1))])
    return leaves(out, sign, [(237, 720, 120, 0), (500, 890, 100, -10), (750, 930, 110, 10), (610, 110, 90, 0),
                              (948, 285, 70, 0), (948, 450, 60, -10), (925, 578, 50, 10), (650, 205, 50, -10),
                              (110, 720, 60, 10), (350, 720, 60, -10), (90, 920, 60, 0), (270, 940, 60, 0)])
def helmet():                                               # the coffee can helmet: red paint and the white lettering -> purple; rust kept
    rgb, h, s, v, lum = load('helmet')
    red = ((1 - ramp(h, 8, 12)) + ramp(h, 340, 350)) * ramp(s, .3, .38) * ramp(v, .2, .26)
    white = (1 - ramp(s, .22, .3)) * ramp(v, .4, .48) * (1 - band(h, 180, 190, 240, 250))   # not the blue-grey background
    sign = clean(np.clip(red + white, 0, 1), 30)
    sign = cv2.morphologyEx(sign, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    out = compose(rgb, [(sign, paint(lum, sign, PURPLE, .9))])
    return leaves(out, sign, [(165, 390, 70, 0), (60, 380, 45, -10), (270, 380, 45, 10), (165, 165, 60, 0)])
PIECES = dict(hoodie=hoodie, pants=pants, facemask=facemask, chestplate=chestplate, boots=boots, kilt=kilt, gloves=gloves, jacket=jacket, helmet=helmet)
for n in sys.argv[1:] or PIECES:
    PIECES[n]().save(os.path.join(D, f'outfit_{n}_skin.png')); print('ok', n)
