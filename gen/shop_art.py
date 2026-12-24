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

# the whole background, made exactly like the Auto Upgrade panel's frame (gen/cupboard_art.py): solid #14111A, a 2-wide
# #35303D edge, 16 corners, and the same four faint leaves (top right, one by the title, both bottom corners), plus the
# same kind of line under the header. 582 x 721 at 1x: 6 bigger than Rust's panel all round. Our rows and buttons go on it.
for old in ['shop_ov_top.png', 'shop_ov_l.png', 'shop_ov_r.png', 'shop_ov_fill.png', 'shop_ov_foot.png']:
    if os.path.exists(os.path.join(D, old)): os.remove(os.path.join(D, old))
W, H = 582 * 2, 721 * 2
s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(s)
rr(c, 0, 0, W, H, 32); rgb(c, 0x35303D); c.fill(); rr(c, 4, 4, W - 8, H - 8, 28); rgb(c, 0x14111A); c.fill()
s.write_to_png('/tmp/shop_bg.png'); bg = Image.open('/tmp/shop_bg.png').convert('RGBA')
LEAVES = [(518, -18, 92, 200, .20), (296, 6, 60, 20, .08), (-18, 645, 96, 15, .22), (506, 645, 96, -15, .22)]   # as on the cupboard
glow = Image.new('RGBA', bg.size, (0, 0, 0, 0))
for x, y, sz, rot, a in LEAVES:
    m = leaf_src.split()[3].resize((sz * 2, sz * 2), Image.LANCZOS).rotate(rot, resample=Image.BICUBIC, expand=True).point(lambda v: int(v * a))
    t = Image.new('RGBA', m.size, (155, 227, 58, 255)); t.putalpha(m)
    glow.alpha_composite(t, (x * 2 - (m.size[0] - sz * 2) // 2, y * 2 - (m.size[1] - sz * 2) // 2))
inner = Image.new('L', bg.size, 0); ImageDraw.Draw(inner).rounded_rectangle([4, 4, W - 5, H - 5], radius=28, fill=255)
glow.putalpha(Image.fromarray(np.minimum(np.array(glow.split()[3]), np.array(inner)))); bg.alpha_composite(glow)
ImageDraw.Draw(bg).rectangle([4, 117 * 2, W - 5, 117 * 2 + 1], fill=(0x35, 0x30, 0x3D, 255))   # the line under the header (as the cupboard's)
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
