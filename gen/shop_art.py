# The shop layer: drawn over Rust's own shop screen (vending machines and the Outpost / Bandit Camp shops), like the
# cupboard panel. Rust's panel is 570x709 at 1249,206 on its 1920x1080 inventory screen; its rows are 80 tall, every 83,
# from y 123 in the panel; each row's - / amount / + / BUY start at x 292. Our pieces (at 2x), 6 wider than Rust's panel
# all round, cover everything that isn't a button:
#   shop_ov_top.png   582x123  the header (Rust's title and column names), rounded top, leaves top-right
#   shop_ov_l / _r    12x8     the edges beside the rows (stretched)
#   shop_ov_fill.png  582x8    the empty space under the last row (stretched)
#   shop_ov_foot.png  582x24   the bottom, rounded, a leaf in each corner
#   shop_row.png and buttons   each row's card and our own - / amount / + / BUY (below)
import cairocffi as cairo, os, math
from PIL import Image, ImageDraw
import numpy as np
D = os.path.join(os.path.dirname(__file__), '..', 'images')
for old in ['shop_top.png', 'shop_mid.png', 'shop_foot.png', 'shop_offer.png', 'shop_slot.png']:
    if os.path.exists(os.path.join(D, old)): os.remove(os.path.join(D, old))
def rgb(c, h): c.set_source_rgb(((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255)
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2); c.close_path()
leaf_src = Image.open(os.path.join(D, 'leaf.png')).convert('RGBA')

# the whole background in the welcome panel's look (582 x 721 at 1x, 6 bigger than Rust's panel all round): dark with a
# purple glow from the top, a thin dark edge, a line under the header and soft leaves. Our rows and buttons go on it.
for old in ['shop_ov_top.png', 'shop_ov_l.png', 'shop_ov_r.png', 'shop_ov_fill.png', 'shop_ov_foot.png']:
    if os.path.exists(os.path.join(D, old)): os.remove(os.path.join(D, old))
W, H, R = 582 * 2, 721 * 2, 32
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
d = np.sqrt(((xx - W / 2) / (W * 0.75)) ** 2 + ((yy + H * 0.08) / (H * 0.62)) ** 2)   # glow from just above the top middle
t = np.clip(1 - d, 0, 1) ** 1.4
base, glow = np.array([18, 14, 24], np.float32), np.array([52, 35, 77], np.float32)
img = (base[None, None, :] * (1 - t[..., None]) + glow[None, None, :] * t[..., None]).astype(np.uint8)
bg = Image.fromarray(np.dstack([img, np.full((H, W), 255, np.uint8)]), 'RGBA')
lay = Image.new('RGBA', bg.size, (0, 0, 0, 0))
for x, y, sz, rot, a in [(-30, 640, 120, 15, .30), (20, 676, 80, -20, .22), (492, 640, 120, -15, .30), (470, 680, 70, 25, .20),
                         (470, -20, 96, 200, .18), (130, 380, 60, 35, .07), (430, 300, 54, -25, .06)]:
    m = leaf_src.split()[3].resize((sz * 2, sz * 2), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True).point(lambda v: int(v * a))
    tl = Image.new('RGBA', m.size, (110, 190, 50, 255)); tl.putalpha(m)
    lay.alpha_composite(tl, (x * 2 - (m.size[0] - sz * 2) // 2, y * 2 - (m.size[1] - sz * 2) // 2))
bg.alpha_composite(lay)
ImageDraw.Draw(bg).rectangle([16, 117 * 2, W - 17, 117 * 2 + 1], fill=(62, 52, 80, 255))   # the line under the header
# the dark edge and rounded corners (outside them clear)
mask = Image.new('L', bg.size, 0); ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, H - 1], radius=R, fill=255)
edge = Image.new('RGBA', bg.size, (0, 0, 0, 0)); ImageDraw.Draw(edge).rounded_rectangle([0, 0, W - 1, H - 1], radius=R, outline=(0x35, 0x30, 0x3D, 255), width=4)
bg.alpha_composite(edge); bg.putalpha(mask)
bg.save(os.path.join(D, 'shop_bg.png'))

# each row's card (558x80), and our own buttons in the places of Rust's (- , amount, +, BUY), which they cover:
#   shop_row.png 558x80   shop_sq.png 42x42 (- and +)   shop_qty.png 86x42 (the amount)   shop_buy.png / shop_buy_off.png 83x42
for old in ['shop_ov_row.png', 'shop_row_l.png', 'shop_row_t.png', 'shop_row_b.png', 'shop_row_g1.png', 'shop_row_g2.png', 'shop_row_r.png']:
    if os.path.exists(os.path.join(D, old)): os.remove(os.path.join(D, old))
def card(name, w, h, r, fill, edge=None):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w * 2, h * 2); c = cairo.Context(s)
    if edge is None: rr(c, 0, 0, w * 2, h * 2, r * 2); rgb(c, fill); c.fill()
    else: rr(c, 0, 0, w * 2, h * 2, r * 2); rgb(c, edge); c.fill(); rr(c, 2, 2, w * 2 - 4, h * 2 - 4, r * 2 - 2); rgb(c, fill); c.fill()
    s.write_to_png(os.path.join(D, name))
card('shop_row.png', 558, 80, 8, 0x201B29, 0x35303D)
card('shop_sq.png', 42, 42, 8, 0x2A2433, 0x35303D)
card('shop_qty.png', 86, 42, 8, 0x14111A, 0x35303D)
card('shop_buy.png', 83, 42, 8, 0x9BE33A)
card('shop_buy_off.png', 83, 42, 8, 0x2A2433, 0x35303D)
print('ok')
